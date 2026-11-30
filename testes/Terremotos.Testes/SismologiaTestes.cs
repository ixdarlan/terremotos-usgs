using Terremotos.Sismologia;

namespace Terremotos.Testes;

/// <summary>
/// Os estimadores são testados com dados sintéticos de resposta conhecida: gera-se um catálogo com
/// um b (ou um p) escolhido e confere-se que o estimador o recupera.
/// </summary>
public class SismologiaTestes
{
    private static readonly double[] Bordas = Omori.Logspace(Math.Log10(0.01), Math.Log10(365), 30);

    /// <summary>Magnitudes da lei de Gutenberg-Richter com expoente b, arredondadas em 0,1 como no catálogo.</summary>
    internal static double[] MagnitudesGR(double b, double mc, int n, int semente, double passo = 0.1)
    {
        var sorteio = new Random(semente);
        var escala = GutenbergRichter.Log10E / b;
        return Enumerable.Range(0, n)
            .Select(_ => mc - (passo / 2) - (escala * Math.Log(1 - sorteio.NextDouble())))
            .Select(m => Math.Round(m / passo, MidpointRounding.ToEven) * passo)
            .Where(m => m >= mc - 1e-9)
            .ToArray();
    }

    /// <summary>Tempos (em dias) de réplicas que seguem n(t) ∝ (t + c)^−p entre 0 e tMax, pela inversa da acumulada.</summary>
    internal static double[] TemposOmori(double p, double c, double tMax, int n, int semente)
    {
        var sorteio = new Random(semente);
        return Enumerable.Range(0, n).Select(_ =>
        {
            var u = sorteio.NextDouble();
            if (Math.Abs(p - 1) < 1e-12)
            {
                return (c * Math.Pow((tMax + c) / c, u)) - c;
            }

            var q = 1 - p;
            return Math.Pow(Math.Pow(c, q) + (u * (Math.Pow(tMax + c, q) - Math.Pow(c, q))), 1 / q) - c;
        }).ToArray();
    }

    [Theory]
    [InlineData(0.8)]
    [InlineData(1.0)]
    [InlineData(1.5)]
    public void BAkiRecuperaOBDeUmCatalogoSintetico(double bReal)
    {
        var m = MagnitudesGR(bReal, 5.0, 50_000, semente: (int)(bReal * 10));
        var (b, erro, n) = GutenbergRichter.BAki(m, 5.0);
        Assert.Equal(m.Length, n);
        Assert.Equal(b / Math.Sqrt(n), erro, 12);
        Assert.True(Math.Abs(b - bReal) < (4 * erro) + 0.01, $"b = {b}, esperado {bReal} ± {4 * erro + 0.01}");
    }

    [Fact]
    public void BAkiIgnoraMagnitudesAbaixoDeMc()
    {
        var m = MagnitudesGR(1.0, 4.0, 20_000, semente: 3);
        var soAcima = m.Where(v => v >= 5.0).ToArray();
        Assert.Equal(GutenbergRichter.BAki(soAcima, 5.0), GutenbergRichter.BAki(m, 5.0));
    }

    [Fact]
    public void BAkiExigeDados() =>
        Assert.Throws<ArgumentException>(() => GutenbergRichter.BAki([4.0, 4.1], 5.0));

    [Fact]
    public void GutenbergRichterReproduzATaxaEmMc()
    {
        var m = MagnitudesGR(1.0, 5.0, 10_000, semente: 1);
        var ajuste = GutenbergRichter.Ajustar(m, 5.0, anos: 25);
        Assert.Equal(m.Length / 25.0, ajuste.PorAno(5.0), 9);
        // cada ponto de magnitude divide a taxa por 10^b
        Assert.Equal(Math.Pow(10, ajuste.B), ajuste.PorAno(5.0) / ajuste.PorAno(6.0), 9);
    }

    [Fact]
    public void PorAnoAcimaContaComIgualdade()
    {
        double[] m = [4.5, 5.0, 5.0, 6.2, 7.0];
        Assert.Equal(2.0, GutenbergRichter.PorAnoAcima(m, 5.0, 2));
        Assert.Equal(0.5, GutenbergRichter.PorAnoAcima(m, 7.0, 2));
        Assert.Equal(0.0, GutenbergRichter.PorAnoAcima(m, 7.1, 2));
    }

    [Fact]
    public void EnergiaCresceCercaDe32VezesPorPontoDeMagnitude()
    {
        Assert.Equal(Math.Pow(10, 1.5), Energia.Joules(6.0) / Energia.Joules(5.0), 9);
        Assert.Equal(Math.Pow(10, 4.8), Energia.Joules(0.0), 6);
    }

    [Fact]
    public void LogspaceIgualAoDoNumpy()
    {
        var bordas = Omori.Logspace(-2, 2, 5);
        Assert.Equal([0.01, 0.1, 1, 10, 100], bordas.Select(v => Math.Round(v, 12)));
    }

    [Fact]
    public void TaxaDeReplicasDivideAPelaLarguraDoIntervalo()
    {
        var (centros, taxa, contagem) = Omori.TaxaDeReplicas([0.5, 1.5, 1.6, 3.0, 3.5], [0, 1, 3]);
        Assert.Equal([1, 3], contagem); // o último intervalo inclui a borda direita (3,0); 3,5 fica de fora
        Assert.Equal([1.0, 1.5], taxa);
        Assert.Equal(Math.Sqrt(3), centros[1], 12);
    }

    [Theory]
    [InlineData(1.0, 0.05)]
    [InlineData(1.1, 0.05)]
    [InlineData(1.3, 0.2)]
    public void OmoriAgrupadoRecuperaOPDeReplicasSinteticas(double pReal, double cReal)
    {
        var dias = TemposOmori(pReal, cReal, 365, 5_000, semente: 7);
        var ajuste = Omori.AjustarAgrupado(dias, Bordas);
        Assert.InRange(ajuste.P, pReal - 0.05, pReal + 0.05);
        Assert.True(ajuste.ErroP > 0);

        // a curva ajustada passa perto das taxas observadas
        var residuos = Enumerable.Range(0, ajuste.Centros.Length).Where(i => ajuste.TemDado[i])
            .Select(i => Math.Abs(Math.Log10(ajuste.Taxa[i]) - Omori.LogTaxa(ajuste.Centros[i], ajuste.LogK, ajuste.C, ajuste.P)));
        Assert.True(residuos.Average() < 0.2);
    }

    [Fact]
    public void MinimosQuadradosRecuperaUmModeloConhecido()
    {
        // y = 2 − 3·log10(x + 0,5), sem ruído: o ajuste tem de voltar aos parâmetros exatos
        var x = Enumerable.Range(1, 40).Select(i => i * 0.25).ToArray();
        var y = x.Select(v => Omori.LogTaxa(v, 2, 0.5, 3)).ToArray();
        var ajuste = MinimosQuadrados.Ajustar(x, y,
            (t, p) => Omori.LogTaxa(t, p[0], p[1], p[2]),
            (t, p) => [1.0, -p[2] / ((t + p[1]) * Math.Log(10)), -Math.Log10(t + p[1])],
            [1, 0.1, 1]);
        Assert.Equal(2, ajuste.Parametros[0], 6);
        Assert.Equal(0.5, ajuste.Parametros[1], 6);
        Assert.Equal(3, ajuste.Parametros[2], 6);
    }
}
