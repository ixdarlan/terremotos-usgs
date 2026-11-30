namespace Terremotos.Mapa;

/// <summary>
/// Mapa centrado no oceano Pacífico. O mapa começa em 30° oeste (<see cref="Corte"/>), para o
/// Pacífico ficar inteiro no meio: as longitudes passam para [corte, corte + 360), e as linhas de
/// costa são quebradas onde cruzam a borda.
/// </summary>
public static class Pacifico
{
    public const double Corte = -30;

    /// <summary>Leva uma longitude em graus para o intervalo [corte, corte + 360).</summary>
    public static double LongitudeNoMapa(double longitude, double corte = Corte)
    {
        var resto = (longitude - corte) % 360;
        if (resto < 0)
        {
            resto += 360;
        }

        return resto + corte;
    }

    /// <summary>Percorre as linhas de costa e devolve pedaços (x, y) já no sistema do mapa.</summary>
    public static IEnumerable<(double[] X, double[] Y)> LinhasDasCostas(
        IEnumerable<(double Lon, double Lat)[]> costas, double corte = Corte)
    {
        foreach (var linha in costas)
        {
            var inicio = 0;
            for (var i = 1; i <= linha.Length; i++)
            {
                // quebra onde a linha cruza a borda do mapa (salto de mais de 180° em x)
                var quebra = i == linha.Length ||
                             Math.Abs(LongitudeNoMapa(linha[i].Lon, corte) - LongitudeNoMapa(linha[i - 1].Lon, corte)) > 180;
                if (!quebra)
                {
                    continue;
                }

                var pedaco = linha[inicio..i];
                yield return (pedaco.Select(p => LongitudeNoMapa(p.Lon, corte)).ToArray(),
                    pedaco.Select(p => p.Lat).ToArray());
                inicio = i;
            }
        }
    }
}
