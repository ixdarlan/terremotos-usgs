namespace Terremotos.Sismologia;

/// <summary>Ajuste da lei de Omori às taxas de réplicas agrupadas em intervalos de tempo.</summary>
/// <param name="LogK">log10 de K.</param>
/// <param name="C">Parâmetro c, em dias.</param>
/// <param name="P">Expoente p.</param>
/// <param name="ErroP">Erro padrão de p (covariância do ajuste, como no curve_fit do SciPy).</param>
/// <param name="Centros">Centro geométrico de cada intervalo, em dias.</param>
/// <param name="Taxa">Réplicas por dia em cada intervalo.</param>
/// <param name="TemDado">Se o intervalo tem pelo menos uma réplica (só esses entram no ajuste).</param>
public sealed record AjusteOmori(
    double LogK,
    double C,
    double P,
    double ErroP,
    double[] Centros,
    double[] Taxa,
    bool[] TemDado)
{
    public double TaxaPrevista(double t) => Math.Pow(10, Omori.LogTaxa(t, LogK, C, P));
}

/// <summary>Lei de Omori modificada: n(t) = K / (t + c)^p (Omori, 1894; Utsu, 1961).</summary>
public static class Omori
{
    /// <summary>log10 da taxa de réplicas.</summary>
    public static double LogTaxa(double t, double logK, double c, double p) => logK - (p * Math.Log10(t + c));

    /// <summary>Números igualmente espaçados em escala log, como o numpy.logspace.</summary>
    public static double[] Logspace(double log10Inicio, double log10Fim, int quantos)
    {
        var passo = (log10Fim - log10Inicio) / (quantos - 1);
        return Enumerable.Range(0, quantos)
            .Select(i => Math.Pow(10, i == quantos - 1 ? log10Fim : log10Inicio + (i * passo)))
            .ToArray();
    }

    /// <summary>
    /// Réplicas por dia em cada intervalo. Como no numpy.histogram, cada intervalo inclui a borda
    /// esquerda, e o último inclui também a direita.
    /// </summary>
    public static (double[] Centros, double[] Taxa, int[] Contagem) TaxaDeReplicas(
        IEnumerable<double> dias, IReadOnlyList<double> bordas)
    {
        var n = bordas.Count - 1;
        var contagem = new int[n];
        foreach (var d in dias)
        {
            if (d < bordas[0] || d > bordas[n] || double.IsNaN(d))
            {
                continue;
            }

            var i = d == bordas[n] ? n - 1 : UltimaBordaAteh(bordas, d);
            contagem[i]++;
        }

        var taxa = new double[n];
        var centros = new double[n];
        for (var i = 0; i < n; i++)
        {
            taxa[i] = contagem[i] / (bordas[i + 1] - bordas[i]);
            centros[i] = Math.Sqrt(bordas[i] * bordas[i + 1]);
        }

        return (centros, taxa, contagem);
    }

    private static int UltimaBordaAteh(IReadOnlyList<double> bordas, double valor)
    {
        int baixo = 0, alto = bordas.Count - 1;
        while (alto - baixo > 1)
        {
            var meio = (baixo + alto) / 2;
            if (bordas[meio] <= valor)
            {
                baixo = meio;
            }
            else
            {
                alto = meio;
            }
        }

        return baixo;
    }

    /// <summary>
    /// Ajusta a lei de Omori por mínimos quadrados no log das taxas agrupadas.
    /// </summary>
    /// <remarks>
    /// Os intervalos sem réplica ficam de fora (o log de zero não existe). É o método mais simples; a
    /// máxima verossimilhança sobre os tempos de cada réplica (Ogata, 1983) é mais rigorosa.
    /// </remarks>
    public static AjusteOmori AjustarAgrupado(IEnumerable<double> dias, IReadOnlyList<double> bordas,
        (double LogK, double C, double P)? chute = null)
    {
        var (centros, taxa, contagem) = TaxaDeReplicas(dias, bordas);
        var temDado = contagem.Select(n => n > 0).ToArray();
        var t = centros.Where((_, i) => temDado[i]).ToArray();
        var y = taxa.Where((_, i) => temDado[i]).Select(Math.Log10).ToArray();

        var inicio = chute ?? (2.7, 0.1, 1.0);
        var ajuste = MinimosQuadrados.Ajustar(
            t, y,
            (ti, x) => LogTaxa(ti, x[0], x[1], x[2]),
            (ti, x) => [1.0, -x[2] / ((ti + x[1]) * Math.Log(10)), -Math.Log10(ti + x[1])],
            [inicio.LogK, inicio.C, inicio.P],
            inferior: [0, 1e-4, 0.3],
            superior: [6, 5, 2.5]);

        return new AjusteOmori(ajuste.Parametros[0], ajuste.Parametros[1], ajuste.Parametros[2],
            Math.Sqrt(ajuste.Covariancia[2, 2]), centros, taxa, temDado);
    }
}
