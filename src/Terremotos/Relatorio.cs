using System.Globalization;
using System.Text;
using Terremotos.Dados;
using static Terremotos.Formatacao.NumeroBr;

namespace Terremotos;

/// <summary>Os resultados da análise em texto, na ordem e com os números do README.</summary>
public static class Relatorio
{
    public static void Escrever(Analise a, TextWriter saida)
    {
        Secao(saida, "1. Os dados");
        if (a.BaixadoEm is { } data)
        {
            saida.WriteLine($"Catálogo baixado do USGS em {data:dd/MM/yyyy}");
        }

        saida.WriteLine($"{Br(a.Catalogo.Count)} eventos no catálogo, dos quais {Br(a.Terremotos.Count)} são terremotos");
        saida.WriteLine("Outros eventos: " + string.Join(", ", a.OutrosTipos.Select(t => $"{t.Tipo} ({t.Quantos})")));

        Secao(saida, "2. Onde a Terra treme");
        Tabela(saida, ["profundidade", "terremotos"],
            Analise.Profundidades.Select((f, i) => new[] { f.Nome, Br(a.ContagemPorProfundidade[i]) }), [false, true]);

        Secao(saida, "3. Lei de Gutenberg-Richter");
        saida.WriteLine($"b = {Br(a.GR.B, 2)} ± {Br(a.GR.ErroB, 2)}  →  cada ponto de magnitude a mais: " +
                        $"{Br(Math.Pow(10, a.GR.B), 1)} vezes menos terremotos");
        Tabela(saida, ["magnitude", "por ano no catálogo", "previsto pela lei"],
            Enumerable.Range(5, 5).Select(m => new[]
            {
                $"{m} ou mais", Br(a.PorAnoAcima(m), 2), Br(a.GR.PorAno(m), 2),
            }), [false, true, true]);

        Secao(saida, "4. Quem libera a energia?");
        saida.WriteLine($"O maior terremoto sozinho:       {Br(100 * a.Fatia(1))}% da energia");
        saida.WriteLine($"Os dois maiores:                 {Br(100 * a.Fatia(2))}%");
        saida.WriteLine($"Os dez maiores:                  {Br(100 * a.Fatia(10))}%");
        saida.WriteLine($"Os abaixo de 7 ({Br(a.PercentualEventosAbaixoDe7, 1)}% dos eventos): " +
                        $"{Br(a.PercentualEnergiaAbaixoDe7)}% da energia");
        TabelaDeEventos(saida, a.MaisEnergeticos.Take(10));

        Secao(saida, "5. Réplicas: a lei de Omori");
        saida.WriteLine($"Terremoto principal: magnitude {Br(a.Principal.Magnitude, 1)}, {a.Principal.Local}");
        foreach (var (nome, limite) in new[]
                 {
                     ("no primeiro dia", 1), ("na primeira semana", 7), ("no primeiro mês", 30), ("no primeiro ano", 365),
                 })
        {
            saida.WriteLine($"Réplicas de magnitude 4,5+ {nome}: {Br(a.ReplicasAte(limite))}");
        }

        saida.WriteLine($"Expoente de Omori: p = {Br(a.Omori.P, 2)} ± {Br(a.Omori.ErroP, 2)}");

        Secao(saida, "6. Embaixo dos Andes");
        saida.WriteLine($"{Br(a.FaixaAndes.Count)} terremotos entre 18° e 26° sul");
        saida.WriteLine($"{a.SobOBrasil.Count} terremotos a mais de 500 km de profundidade na região do Acre e arredores");
        TabelaDeEventos(saida, a.SobOBrasil.OrderByDescending(e => e.Magnitude).ThenBy(e => e.Tempo).Take(5));
    }

    public static string Texto(Analise a)
    {
        var saida = new StringWriter(CultureInfo.InvariantCulture);
        Escrever(a, saida);
        return saida.ToString();
    }

    private static void Secao(TextWriter saida, string titulo)
    {
        saida.WriteLine();
        saida.WriteLine(titulo);
        saida.WriteLine(new string('─', titulo.Length));
    }

    private static void TabelaDeEventos(TextWriter saida, IEnumerable<Evento> eventos) =>
        Tabela(saida, ["data", "magnitude", "profundidade (km)", "local (como no catálogo)"],
            eventos.Select(e => new[]
            {
                e.Tempo.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), Br(e.Magnitude, 1),
                Br(e.Profundidade), e.Local,
            }), [false, true, true, false]);

    private static void Tabela(TextWriter saida, string[] cabecalho, IEnumerable<string[]> linhas, bool[] aDireita)
    {
        var todas = new List<string[]> { cabecalho };
        todas.AddRange(linhas);
        var larguras = Enumerable.Range(0, cabecalho.Length).Select(c => todas.Max(l => l[c].Length)).ToArray();
        foreach (var linha in todas)
        {
            var texto = new StringBuilder();
            for (var c = 0; c < linha.Length; c++)
            {
                if (c > 0)
                {
                    texto.Append("   ");
                }

                texto.Append(aDireita[c] ? linha[c].PadLeft(larguras[c]) : linha[c].PadRight(larguras[c]));
            }

            saida.WriteLine(texto.ToString().TrimEnd());
        }
    }
}
