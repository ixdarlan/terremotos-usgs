using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace Terremotos.Dados;

/// <summary>Lê o CSV do USGS (com campos entre aspas, como o local) e devolve os eventos.</summary>
public static class LeitorCsv
{
    private static readonly string[] Colunas =
        ["time", "latitude", "longitude", "depth", "mag", "magType", "id", "place", "type"];

    /// <summary>Lê um arquivo .csv ou .csv.gz.</summary>
    public static IReadOnlyList<Evento> LerArquivo(string caminho)
    {
        using var arquivo = File.OpenRead(caminho);
        using Stream fluxo = caminho.EndsWith(".gz", StringComparison.OrdinalIgnoreCase)
            ? new GZipStream(arquivo, CompressionMode.Decompress)
            : arquivo;
        using var leitor = new StreamReader(fluxo, Encoding.UTF8);
        return Ler(leitor.ReadToEnd());
    }

    /// <summary>Converte o texto de um CSV do USGS em eventos.</summary>
    public static IReadOnlyList<Evento> Ler(string texto)
    {
        var linhas = Linhas(texto).GetEnumerator();
        if (!linhas.MoveNext())
        {
            return [];
        }

        var cabecalho = linhas.Current;
        var indice = new Dictionary<string, int>();
        for (var i = 0; i < cabecalho.Count; i++)
        {
            indice[cabecalho[i]] = i;
        }

        foreach (var coluna in Colunas)
        {
            if (!indice.ContainsKey(coluna))
            {
                throw new FormatException($"O CSV não tem a coluna '{coluna}'.");
            }
        }

        var eventos = new List<Evento>();
        while (linhas.MoveNext())
        {
            var c = linhas.Current;
            eventos.Add(new Evento(
                Tempo: DateTimeOffset.Parse(c[indice["time"]], CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal),
                Latitude: Numero(c[indice["latitude"]]),
                Longitude: Numero(c[indice["longitude"]]),
                Profundidade: Numero(c[indice["depth"]]),
                Magnitude: Numero(c[indice["mag"]]),
                TipoMagnitude: c[indice["magType"]],
                Id: c[indice["id"]],
                Local: c[indice["place"]],
                Tipo: c[indice["type"]]));
        }

        return eventos;
    }

    private static double Numero(string campo) =>
        string.IsNullOrEmpty(campo) ? double.NaN : double.Parse(campo, CultureInfo.InvariantCulture);

    /// <summary>Separa o texto em linhas e campos, respeitando aspas (RFC 4180). Ignora linhas vazias.</summary>
    internal static IEnumerable<List<string>> Linhas(string texto)
    {
        var campos = new List<string>();
        var campo = new StringBuilder();
        var entreAspas = false;

        for (var i = 0; i < texto.Length; i++)
        {
            var ch = texto[i];
            if (entreAspas)
            {
                if (ch == '"' && i + 1 < texto.Length && texto[i + 1] == '"')
                {
                    campo.Append('"');
                    i++;
                }
                else if (ch == '"')
                {
                    entreAspas = false;
                }
                else
                {
                    campo.Append(ch);
                }

                continue;
            }

            switch (ch)
            {
                case '"':
                    entreAspas = true;
                    break;
                case ',':
                    campos.Add(campo.ToString());
                    campo.Clear();
                    break;
                case '\r':
                    break;
                case '\n':
                    campos.Add(campo.ToString());
                    campo.Clear();
                    if (campos.Count > 1 || campos[0].Length > 0)
                    {
                        yield return campos;
                    }

                    campos = [];
                    break;
                default:
                    campo.Append(ch);
                    break;
            }
        }

        if (campo.Length > 0 || campos.Count > 0)
        {
            campos.Add(campo.ToString());
            yield return campos;
        }
    }
}
