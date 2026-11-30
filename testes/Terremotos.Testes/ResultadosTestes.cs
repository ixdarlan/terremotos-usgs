using SkiaSharp;
using Terremotos.Graficos;

namespace Terremotos.Testes;

/// <summary>Carrega a cópia congelada uma vez para todos os testes de resultados.</summary>
public sealed class AnaliseCompartilhada
{
    public Analise Analise { get; } = Analise.Carregar();
}

/// <summary>
/// Os números que o README afirma, recalculados a partir da cópia congelada dos dados. Se uma mudança
/// no código alterar um resultado publicado, estes testes falham e mostram qual.
/// </summary>
public class ResultadosTestes(AnaliseCompartilhada compartilhada) : IClassFixture<AnaliseCompartilhada>
{
    private readonly Analise _a = compartilhada.Analise;

    [Fact]
    public void QuantidadeDeEventos()
    {
        Assert.Equal(173_122, _a.Catalogo.Count);
        Assert.Equal(173_042, _a.Terremotos.Count);
        Assert.Equal(("volcanic eruption", 71), _a.OutrosTipos[0]);
        Assert.Contains(("nuclear explosion", 5), _a.OutrosTipos);
    }

    [Fact]
    public void Profundidades() => Assert.Equal([136_642, 28_285, 8_115], _a.ContagemPorProfundidade);

    [Fact]
    public void GutenbergRichterB109()
    {
        Assert.Equal(1.09, Math.Round(_a.GR.B, 2));
        Assert.Equal(0.01, Math.Round(_a.GR.ErroB, 2));
        Assert.Equal(12, Math.Round(Math.Pow(10, _a.GR.B)));
        Assert.Equal(1775.60, Math.Round(_a.PorAnoAcima(5), 2));
        Assert.Equal(14.84, Math.Round(_a.PorAnoAcima(7), 2));
        Assert.Equal(11.58, Math.Round(_a.GR.PorAno(7), 2));
    }

    [Fact]
    public void EnergiaDosGigantes()
    {
        Assert.Equal(19, Math.Round(100 * _a.Fatia(1)));
        Assert.Equal(38, Math.Round(100 * _a.Fatia(2)));
        Assert.Equal(59, Math.Round(100 * _a.Fatia(10)));
        Assert.Equal(99.8, Math.Round(_a.PercentualEventosAbaixoDe7, 1));
        Assert.Equal(8, Math.Round(_a.PercentualEnergiaAbaixoDe7));
        // empate de magnitude 9,1: o mais antigo primeiro
        Assert.StartsWith("2004 Sumatra", _a.MaisEnergeticos[0].Local);
        Assert.StartsWith("2011 Great Tohoku", _a.MaisEnergeticos[1].Local);
    }

    [Fact]
    public void ReplicasDeTohokuSeguemOmoriComP1()
    {
        Assert.Equal(9.1, _a.Principal.Magnitude);
        Assert.Equal([527, 1398, 2050, 3394], new[] { 1, 7, 30, 365 }.Select(d => _a.ReplicasAte(d)));
        Assert.Equal(1.00, Math.Round(_a.Omori.P, 2));
        Assert.Equal(0.03, Math.Round(_a.Omori.ErroP, 2));
    }

    [Fact]
    public void AndesEAcre()
    {
        Assert.Equal(3_245, _a.FaixaAndes.Count);
        Assert.Equal(48, _a.SobOBrasil.Count);
        Assert.True(_a.SobOBrasil.Max(e => e.Profundidade) > 600);
    }

    [Fact]
    public void RelatorioTrazOsNumerosDoReadme()
    {
        var texto = Relatorio.Texto(_a);
        Assert.Contains("173.122 eventos no catálogo, dos quais 173.042 são terremotos", texto);
        Assert.Contains("b = 1,09 ± 0,01", texto);
        Assert.Contains("Expoente de Omori: p = 1,00 ± 0,03", texto);
    }

    [Fact]
    public void FigurasSaemNosDoisTemas()
    {
        var pasta = Directory.CreateTempSubdirectory("figuras-").FullName;
        var salvas = Figuras.DesenharTodas(_a, pasta);
        Assert.Equal(10, salvas.Count);
        foreach (var nome in new[] { "mapa", "gutenberg-richter", "energia", "omori", "andes" })
        {
            foreach (var tema in new[] { "claro", "escuro" })
            {
                var caminho = Path.Combine(pasta, $"{nome}-{tema}.png");
                using var imagem = SKBitmap.Decode(caminho);
                Assert.NotNull(imagem);
                Assert.True(imagem.Width > 1000, $"{nome}-{tema}: {imagem.Width} px de largura");
            }
        }
    }
}
