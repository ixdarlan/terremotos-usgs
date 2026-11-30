namespace Terremotos.Sismologia;

/// <summary>Resultado de um ajuste por mínimos quadrados não lineares.</summary>
public sealed record AjusteNaoLinear(double[] Parametros, double[,] Covariancia, double SomaDosQuadrados, int Iteracoes);

/// <summary>
/// Mínimos quadrados não lineares por Levenberg-Marquardt, com limites simples nos parâmetros.
/// </summary>
/// <remarks>
/// A covariância é s²·(JᵀJ)⁻¹, com s² = soma dos quadrados dos resíduos / (m − n): é o que o
/// <c>scipy.optimize.curve_fit</c> devolve com <c>absolute_sigma=False</c>, o padrão. Assim os
/// erros saem comparáveis aos da versão em Python.
/// </remarks>
public static class MinimosQuadrados
{
    public static AjusteNaoLinear Ajustar(
        IReadOnlyList<double> x,
        IReadOnlyList<double> y,
        Func<double, double[], double> modelo,
        Func<double, double[], double[]> gradiente,
        double[] chute,
        double[]? inferior = null,
        double[]? superior = null,
        int maximoIteracoes = 500)
    {
        var m = x.Count;
        var n = chute.Length;
        if (m <= n)
        {
            throw new ArgumentException("São precisos mais pontos do que parâmetros.", nameof(x));
        }

        var parametros = Limitar((double[])chute.Clone(), inferior, superior);
        var custo = Custo(parametros);
        var lambda = 1e-3;
        var iteracoes = 0;

        for (; iteracoes < maximoIteracoes; iteracoes++)
        {
            var (jtj, jtr) = Normais(parametros);
            var sistema = new double[n, n];
            for (var i = 0; i < n; i++)
            {
                for (var j = 0; j < n; j++)
                {
                    sistema[i, j] = jtj[i, j];
                }

                sistema[i, i] += lambda * Math.Max(jtj[i, i], 1e-300);
            }

            var passo = Resolver(sistema, jtr);
            var candidato = Limitar(parametros.Zip(passo, (p, d) => p + d).ToArray(), inferior, superior);
            var custoNovo = Custo(candidato);

            if (custoNovo < custo)
            {
                var melhora = custo - custoNovo;
                var mudanca = candidato.Zip(parametros, (a, b) => Math.Abs(a - b) / (Math.Abs(b) + 1e-12)).Max();
                parametros = candidato;
                custo = custoNovo;
                lambda = Math.Max(lambda / 10, 1e-15);
                if (melhora <= 1e-15 * custo || mudanca < 1e-12)
                {
                    break;
                }
            }
            else
            {
                lambda *= 10;
                if (lambda > 1e15)
                {
                    break;
                }
            }
        }

        var (jtjFinal, _) = Normais(parametros);
        var inversa = Inverter(jtjFinal);
        var s2 = custo / (m - n);
        var covariancia = new double[n, n];
        for (var i = 0; i < n; i++)
        {
            for (var j = 0; j < n; j++)
            {
                covariancia[i, j] = inversa[i, j] * s2;
            }
        }

        return new AjusteNaoLinear(parametros, covariancia, custo, iteracoes);

        double Custo(double[] p)
        {
            var soma = 0.0;
            for (var i = 0; i < m; i++)
            {
                var r = y[i] - modelo(x[i], p);
                soma += r * r;
            }

            return soma;
        }

        (double[,] JtJ, double[] JtR) Normais(double[] p)
        {
            var jtj = new double[n, n];
            var jtr = new double[n];
            for (var i = 0; i < m; i++)
            {
                var g = gradiente(x[i], p);
                var r = y[i] - modelo(x[i], p);
                for (var a = 0; a < n; a++)
                {
                    jtr[a] += g[a] * r;
                    for (var b = 0; b < n; b++)
                    {
                        jtj[a, b] += g[a] * g[b];
                    }
                }
            }

            return (jtj, jtr);
        }
    }

    private static double[] Limitar(double[] p, double[]? inferior, double[]? superior)
    {
        for (var i = 0; i < p.Length; i++)
        {
            if (inferior is not null)
            {
                p[i] = Math.Max(p[i], inferior[i]);
            }

            if (superior is not null)
            {
                p[i] = Math.Min(p[i], superior[i]);
            }
        }

        return p;
    }

    /// <summary>Resolve A·x = b por eliminação de Gauss com pivoteamento parcial.</summary>
    internal static double[] Resolver(double[,] a, double[] b)
    {
        var n = b.Length;
        var m = (double[,])a.Clone();
        var x = (double[])b.Clone();
        for (var col = 0; col < n; col++)
        {
            var pivo = col;
            for (var lin = col + 1; lin < n; lin++)
            {
                if (Math.Abs(m[lin, col]) > Math.Abs(m[pivo, col]))
                {
                    pivo = lin;
                }
            }

            if (pivo != col)
            {
                for (var k = 0; k < n; k++)
                {
                    (m[col, k], m[pivo, k]) = (m[pivo, k], m[col, k]);
                }

                (x[col], x[pivo]) = (x[pivo], x[col]);
            }

            for (var lin = col + 1; lin < n; lin++)
            {
                var fator = m[lin, col] / m[col, col];
                for (var k = col; k < n; k++)
                {
                    m[lin, k] -= fator * m[col, k];
                }

                x[lin] -= fator * x[col];
            }
        }

        for (var lin = n - 1; lin >= 0; lin--)
        {
            var soma = x[lin];
            for (var k = lin + 1; k < n; k++)
            {
                soma -= m[lin, k] * x[k];
            }

            x[lin] = soma / m[lin, lin];
        }

        return x;
    }

    internal static double[,] Inverter(double[,] a)
    {
        var n = a.GetLength(0);
        var inversa = new double[n, n];
        for (var col = 0; col < n; col++)
        {
            var unitario = new double[n];
            unitario[col] = 1;
            var coluna = Resolver(a, unitario);
            for (var lin = 0; lin < n; lin++)
            {
                inversa[lin, col] = coluna[lin];
            }
        }

        return inversa;
    }
}
