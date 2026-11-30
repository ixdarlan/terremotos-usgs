namespace Terremotos.Sismologia;

/// <summary>Resultado do ajuste da lei de Gutenberg-Richter, com N contado por ano.</summary>
/// <param name="A">Intercepto: log10 do número de terremotos por ano com magnitude ≥ 0 (extrapolado).</param>
/// <param name="B">Expoente b.</param>
/// <param name="ErroB">Erro de b pela fórmula de Aki, b/√N.</param>
/// <param name="N">Quantidade de terremotos com magnitude ≥ <paramref name="Mc"/>.</param>
/// <param name="Mc">Magnitude de completude usada no ajuste.</param>
public sealed record AjusteGR(double A, double B, double ErroB, int N, double Mc)
{
    /// <summary>Número previsto de terremotos por ano com magnitude igual ou maior que <paramref name="magnitude"/>.</summary>
    public double PorAno(double magnitude) => Math.Pow(10, A - (B * magnitude));
}

/// <summary>
/// Lei de Gutenberg-Richter: log10 N(≥M) = a − b·M, com b por máxima verossimilhança (Aki, 1965)
/// e a correção de meio intervalo para magnitudes arredondadas (Utsu, 1965).
/// </summary>
public static class GutenbergRichter
{
    public static readonly double Log10E = Math.Log10(Math.E);

    /// <summary>Expoente b por máxima verossimilhança para as magnitudes ≥ <paramref name="mc"/>.</summary>
    /// <remarks>
    /// As magnitudes do catálogo vêm arredondadas em <paramref name="passo"/>; por isso a média é
    /// comparada com mc − passo/2. O erro é o de Aki, b/√N.
    /// </remarks>
    public static (double B, double Erro, int N) BAki(IEnumerable<double> magnitudes, double mc, double passo = 0.1)
    {
        var acima = magnitudes.Where(m => m >= mc).ToArray();
        if (acima.Length < 2)
        {
            throw new ArgumentException("São precisos pelo menos dois terremotos acima de mc.", nameof(magnitudes));
        }

        var b = Log10E / (acima.Average() - (mc - (passo / 2)));
        return (b, b / Math.Sqrt(acima.Length), acima.Length);
    }

    /// <summary>Ajusta log10 N(≥M) = a − b·M, com N em terremotos por ano.</summary>
    public static AjusteGR Ajustar(IEnumerable<double> magnitudes, double mc, double anos, double passo = 0.1)
    {
        var (b, erro, n) = BAki(magnitudes, mc, passo);
        var a = Math.Log10(n / anos) + (b * mc);
        return new AjusteGR(a, b, erro, n, mc);
    }

    /// <summary>Quantos terremotos por ano têm magnitude igual ou maior que <paramref name="limiar"/>.</summary>
    public static double PorAnoAcima(IReadOnlyCollection<double> magnitudes, double limiar, double anos) =>
        magnitudes.Count(m => m >= limiar) / anos;
}

/// <summary>Energia sísmica estimada pela magnitude (Gutenberg &amp; Richter, 1956).</summary>
public static class Energia
{
    /// <summary>log10 E = 1,5·M + 4,8, com E em joules.</summary>
    public static double Joules(double magnitude) => Math.Pow(10, (1.5 * magnitude) + 4.8);
}
