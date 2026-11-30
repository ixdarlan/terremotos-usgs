using Terremotos.Dados;
using Terremotos.Sismologia;

namespace Terremotos;

/// <summary>Faixa de profundidade do foco, como no mapa.</summary>
/// <param name="Nome">Rótulo da legenda.</param>
/// <param name="Limite">Profundidade máxima da faixa, em km (inclusive).</param>
public sealed record FaixaDeProfundidade(string Nome, double Limite);

/// <summary>
/// A análise inteira, na ordem do texto: dados, onde a Terra treme, Gutenberg-Richter, energia,
/// réplicas de Tōhoku e o mergulho da placa de Nazca. Carrega a cópia congelada uma vez e calcula
/// tudo o que a linha de comando, as figuras e os testes usam.
/// </summary>
public sealed class Analise
{
    public const double Mc = 5.0;
    public const double Passo = 0.1;

    public static readonly IReadOnlyList<FaixaDeProfundidade> Profundidades =
    [
        new("rasos (até 70 km)", 70),
        new("intermediários (70 a 300 km)", 300),
        new("profundos (mais de 300 km)", double.PositiveInfinity),
    ];

    /// <summary>Limites (em dias) dos intervalos de tempo das réplicas: 30 bordas de 15 minutos a 1 ano, em escala log.</summary>
    public static readonly double[] BordasReplicas = Sismologia.Omori.Logspace(Math.Log10(0.01), Math.Log10(365), 30);

    private Analise(IReadOnlyList<Evento> catalogo, IReadOnlyList<Evento> regiaoTohoku)
    {
        Catalogo = catalogo;
        BaixadoEm = LerDataDoDownload();

        // Daqui em diante, só terremotos, com a magnitude arredondada em 0,1 (como no catálogo publicado).
        Terremotos = catalogo.Where(e => e.EhTerremoto)
            .Select(e => e with { Magnitude = Math.Round(e.Magnitude * 10, MidpointRounding.ToEven) / 10 })
            .ToArray();
        Magnitudes = Terremotos.Select(e => e.Magnitude).ToArray();

        OutrosTipos = catalogo.Where(e => !e.EhTerremoto)
            .GroupBy(e => e.Tipo)
            .Select(g => (g.Key, g.Count()))
            .OrderByDescending(g => g.Item2)
            .ToArray();

        ContagemPorProfundidade = Profundidades
            .Select((f, i) => Terremotos.Count(e => FaixaDe(e.Profundidade) == i))
            .ToArray();

        // Gutenberg-Richter
        GR = GutenbergRichter.Ajustar(Magnitudes, Mc, NAnos, Passo);
        MagnitudesGrade = Enumerable.Range(45, 47).Select(i => i / 10.0).ToArray(); // 4,5 a 9,1
        PorAnoGrade = MagnitudesGrade.Select(m => GutenbergRichter.PorAnoAcima(Magnitudes, m, NAnos)).ToArray();

        // Energia: em empate de magnitude (Sumatra e Tōhoku, ambos 9,1), o mais antigo vem primeiro.
        var energias = Terremotos.Select(e => Energia.Joules(e.Magnitude)).ToArray();
        EnergiaTotal = energias.Sum();
        MaisEnergeticos = Terremotos.Zip(energias)
            .OrderByDescending(par => par.Second)
            .ThenBy(par => par.First.Tempo)
            .Select(par => par.First)
            .ToArray();
        _energiaAcumulada = MaisEnergeticos.Select(e => Energia.Joules(e.Magnitude)).ToArray();
        PercentualEventosAbaixoDe7 = 100.0 * Magnitudes.Count(m => m < 7) / Magnitudes.Length;
        PercentualEnergiaAbaixoDe7 = 100.0 * Terremotos.Where(e => e.Magnitude < 7)
            .Sum(e => Energia.Joules(e.Magnitude)) / EnergiaTotal;

        // Réplicas de Tōhoku (magnitude como no catálogo, sem arredondar)
        RegiaoTohoku = regiaoTohoku;
        Principal = regiaoTohoku.Aggregate((maior, e) => e.Magnitude > maior.Magnitude ? e : maior);
        DiasDasReplicas = regiaoTohoku
            .Select(e => (e.Tempo - Principal.Tempo).TotalSeconds / 86400)
            .Where(d => d > 0)
            .ToArray();
        Omori = Sismologia.Omori.AjustarAgrupado(DiasDasReplicas, BordasReplicas);

        // Andes e Acre
        FaixaAndes = Terremotos
            .Where(e => e.Latitude is >= -26 and <= -18 && e.Longitude is >= -76 and <= -60)
            .ToArray();
        SobOBrasil = Terremotos
            .Where(e => e.Longitude is >= -74 and <= -66 && e.Latitude is >= -12 and <= -5 && e.Profundidade > 500)
            .ToArray();
    }

    public static Analise Carregar() => new(Dados.Catalogo.CarregarCatalogo(), Dados.Catalogo.CarregarTohoku());

    private static DateTimeOffset? LerDataDoDownload()
    {
        try
        {
            return Manifesto.BaixadoEm(Dados.Catalogo.ArquivoCatalogo);
        }
        catch (Exception erro) when (erro is KeyNotFoundException or NullReferenceException or FormatException
                                         or InvalidOperationException)
        {
            return null;
        }
    }

    private readonly double[] _energiaAcumulada;

    public static int NAnos => Dados.Catalogo.Anos.Count;

    /// <summary>Índice da faixa de profundidade (0 rasos, 1 intermediários, 2 profundos).</summary>
    public static int FaixaDe(double profundidade)
    {
        for (var i = 0; i < Profundidades.Count; i++)
        {
            if (profundidade <= Profundidades[i].Limite)
            {
                return i;
            }
        }

        return Profundidades.Count - 1;
    }

    // ---------- 1. Dados ----------
    public IReadOnlyList<Evento> Catalogo { get; }
    public DateTimeOffset? BaixadoEm { get; }
    public IReadOnlyList<Evento> Terremotos { get; }
    public double[] Magnitudes { get; }
    public IReadOnlyList<(string Tipo, int Quantos)> OutrosTipos { get; }

    // ---------- 2. Onde a Terra treme ----------
    public int[] ContagemPorProfundidade { get; }

    // ---------- 3. Gutenberg-Richter ----------
    public AjusteGR GR { get; }
    public double[] MagnitudesGrade { get; }
    public double[] PorAnoGrade { get; }

    public double PorAnoAcima(double magnitude) => GutenbergRichter.PorAnoAcima(Magnitudes, magnitude, NAnos);

    // ---------- 4. Energia ----------
    public double EnergiaTotal { get; }
    public IReadOnlyList<Evento> MaisEnergeticos { get; }
    public double PercentualEventosAbaixoDe7 { get; }
    public double PercentualEnergiaAbaixoDe7 { get; }

    /// <summary>Fração da energia total liberada pelos <paramref name="quantos"/> terremotos mais energéticos.</summary>
    public double Fatia(int quantos) => _energiaAcumulada.Take(quantos).Sum() / EnergiaTotal;

    // ---------- 5. Réplicas ----------
    public IReadOnlyList<Evento> RegiaoTohoku { get; }
    public Evento Principal { get; }
    public double[] DiasDasReplicas { get; }
    public AjusteOmori Omori { get; }

    public int ReplicasAte(double dias) => DiasDasReplicas.Count(d => d <= dias);

    // ---------- 6. Andes ----------
    public IReadOnlyList<Evento> FaixaAndes { get; }
    public IReadOnlyList<Evento> SobOBrasil { get; }
}
