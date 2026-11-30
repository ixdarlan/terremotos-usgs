using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Terremotos.Dados;

/// <summary>Uma consulta à API FDSN do USGS: os filtros, na ordem em que vão para a URL.</summary>
public sealed record Consulta(IReadOnlyList<KeyValuePair<string, string>> Filtros)
{
    public string Inicio => Filtros.First(f => f.Key == "starttime").Value;
}

/// <summary>
/// Dados da análise: catálogo ComCat do USGS e contornos do Natural Earth.
/// </summary>
/// <remarks>
/// A análise lê a cópia congelada em dados/, que está no Git, e cada leitura confere o hash do
/// manifesto. Assim os números saem iguais em qualquer máquina, mesmo depois que o USGS revisar o
/// catálogo. <see cref="AtualizarAsync"/> baixa tudo de novo e regrava a cópia e o manifesto.
/// </remarks>
public static class Catalogo
{
    public const string ApiUsgs = "https://earthquake.usgs.gov/fdsnws/event/1/query";
    public const string Agente = "terremotos-usgs/0.3 (.NET HttpClient)";

    /// <summary>Natural Earth com a versão fixa (tag), para o contorno não mudar sem aviso.</summary>
    public const string VersaoNaturalEarth = "v5.1.2";

    public const string UrlCostas =
        "https://raw.githubusercontent.com/nvkelso/natural-earth-vector/" + VersaoNaturalEarth +
        "/geojson/ne_110m_coastline.geojson";

    public const string ArquivoCatalogo = "catalogo_m45_2000-2024.csv.gz";
    public const string ArquivoTohoku = "tohoku_2011.csv.gz";
    public const string ArquivoCostas = "costas_ne_110m.geojson";

    public static readonly IReadOnlyList<int> Anos = Enumerable.Range(2000, 25).ToArray();

    /// <summary>
    /// As consultas de cada arquivo. A API devolve no máximo 20 mil eventos por consulta, por isso o
    /// catálogo é baixado ano a ano.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, IReadOnlyList<Consulta>> Consultas =
        new Dictionary<string, IReadOnlyList<Consulta>>
        {
            [ArquivoCatalogo] = Anos.Select(ano => new Consulta(
            [
                new("starttime", $"{ano}-01-01"),
                new("endtime", $"{ano + 1}-01-01"),
                new("minmagnitude", "4.5"),
            ])).ToArray(),
            [ArquivoTohoku] =
            [
                new Consulta(
                [
                    new("starttime", "2011-03-11T05:46:00"),
                    new("endtime", "2012-03-11"),
                    new("minmagnitude", "4.5"),
                    new("latitude", "38.297"),
                    new("longitude", "142.373"),
                    new("maxradiuskm", "600"),
                ]),
            ],
        };

    // ---------- Leitura ----------

    /// <summary>Todos os eventos de magnitude 4,5 ou mais, 2000 a 2024, como estão na cópia congelada.</summary>
    public static IReadOnlyList<Evento> CarregarCatalogo() => LerCsv(ArquivoCatalogo);

    /// <summary>Eventos num raio de 600 km do epicentro de Tōhoku, de 11/03/2011 a 11/03/2012.</summary>
    public static IReadOnlyList<Evento> CarregarTohoku() => LerCsv(ArquivoTohoku);

    /// <summary>Contornos dos continentes (Natural Earth 1:110m): uma lista de linhas, cada uma com pontos (lon, lat).</summary>
    public static IReadOnlyList<(double Lon, double Lat)[]> CarregarCostas()
    {
        var caminho = Conferir(ArquivoCostas);
        using var documento = JsonDocument.Parse(File.ReadAllBytes(caminho));
        var linhas = new List<(double, double)[]>();
        foreach (var feicao in documento.RootElement.GetProperty("features").EnumerateArray())
        {
            var geometria = feicao.GetProperty("geometry");
            var coordenadas = geometria.GetProperty("coordinates");
            var partes = geometria.GetProperty("type").GetString() == "MultiLineString"
                ? coordenadas.EnumerateArray().ToList()
                : [coordenadas];
            foreach (var parte in partes)
            {
                linhas.Add(parte.EnumerateArray()
                    .Select(p => (p[0].GetDouble(), p[1].GetDouble()))
                    .ToArray());
            }
        }

        return linhas;
    }

    private static IReadOnlyList<Evento> LerCsv(string nome) => LeitorCsv.LerArquivo(Conferir(nome));

    private static string Conferir(string nome)
    {
        var caminho = Path.Combine(Caminhos.Dados, nome);
        if (!File.Exists(caminho))
        {
            throw new FileNotFoundException(
                $"{caminho} não existe. Rode `dotnet run --project src/Terremotos.Cli -- atualizar` para baixar os dados do USGS.");
        }

        var info = Manifesto.Arquivos(Manifesto.Ler())[nome];
        if (info is null)
        {
            Avisos.Emitir($"{nome} não está no manifesto; não dá para garantir que é a cópia original.");
        }
        else if (Manifesto.HashDoArquivo(caminho) != info["sha256"]!.GetValue<string>())
        {
            Avisos.Emitir($"{nome} mudou desde o manifesto: os números podem não bater com o README.");
        }

        return caminho;
    }

    // ---------- Download ----------

    public static string UrlUsgs(Consulta consulta)
    {
        var parametros = new List<KeyValuePair<string, string>> { new("format", "csv"), new("orderby", "time-asc") };
        parametros.AddRange(consulta.Filtros);
        return ApiUsgs + "?" + string.Join("&",
            parametros.Select(p => $"{Uri.EscapeDataString(p.Key)}={Uri.EscapeDataString(p.Value)}"));
    }

    public static HttpClient NovoCliente()
    {
        var cliente = new HttpClient { Timeout = TimeSpan.FromSeconds(180) };
        cliente.DefaultRequestHeaders.UserAgent.ParseAdd(Agente);
        return cliente;
    }

    /// <summary>Baixa uma URL, tentando de novo com espera crescente (5, 10, 20 s) se o servidor falhar.</summary>
    /// <remarks>Erros 4xx (consulta errada) não melhoram tentando de novo, exceto o 429 (muitas consultas).</remarks>
    public static async Task<byte[]> BaixarAsync(HttpClient cliente, string url, int tentativas = 4,
        TimeSpan? espera = null, CancellationToken cancelar = default)
    {
        var intervalo = espera ?? TimeSpan.FromSeconds(5);
        for (var tentativa = 1; ; tentativa++)
        {
            try
            {
                using var resposta = await cliente.GetAsync(url, cancelar);
                var codigo = (int)resposta.StatusCode;
                if (codigo is >= 400 and < 500 && resposta.StatusCode != HttpStatusCode.TooManyRequests)
                {
                    throw new InvalidOperationException($"O servidor recusou a consulta ({codigo}): {url}");
                }

                resposta.EnsureSuccessStatusCode();
                return await resposta.Content.ReadAsByteArrayAsync(cancelar);
            }
            catch (Exception erro) when (erro is HttpRequestException or TaskCanceledException &&
                                         !cancelar.IsCancellationRequested)
            {
                if (tentativa >= tentativas)
                {
                    throw new InvalidOperationException(
                        $"Não foi possível baixar depois de {tentativas} tentativas: {url}", erro);
                }

                await Task.Delay(intervalo * Math.Pow(2, tentativa - 1), cancelar);
            }
        }
    }

    /// <summary>Junta vários CSV com o mesmo cabeçalho num só, mantendo o cabeçalho uma vez.</summary>
    public static byte[] JuntarCsv(IReadOnlyList<byte[]> partes)
    {
        if (partes.Count == 0)
        {
            return [];
        }

        static (string Primeira, string Resto) Separar(byte[] parte)
        {
            var texto = Encoding.UTF8.GetString(parte);
            var quebra = texto.IndexOf('\n');
            return quebra < 0 ? (texto, "") : (texto[..quebra], texto[(quebra + 1)..]);
        }

        var cabecalho = Separar(partes[0]).Primeira;
        var linhas = new List<string> { cabecalho };
        foreach (var parte in partes)
        {
            var (primeira, resto) = Separar(parte);
            if (primeira.Trim() != cabecalho.Trim())
            {
                throw new FormatException("Os CSV têm cabeçalhos diferentes");
            }

            linhas.AddRange(resto.Split('\n').Where(l => l.Trim().Length > 0));
        }

        return Encoding.UTF8.GetBytes(string.Join("\n", linhas) + "\n");
    }

    internal static int ContarLinhas(byte[] csv) =>
        Math.Max(0, Encoding.UTF8.GetString(csv).Split('\n').Count(l => l.Trim().Length > 0) - 1);

    /// <summary>Baixa tudo de novo (USGS e Natural Earth), regrava dados/ e o manifesto e devolve o manifesto novo.</summary>
    public static async Task<JsonObject> AtualizarAsync(TextWriter? saida = null, int paralelo = 4,
        CancellationToken cancelar = default)
    {
        var anteriores = Manifesto.Arquivos(Manifesto.Ler());
        Directory.CreateDirectory(Caminhos.Bruto);
        var agora = DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        var arquivos = new JsonObject();
        using var cliente = NovoCliente();

        foreach (var (nome, consultas) in Consultas)
        {
            var urls = consultas.Select(UrlUsgs).ToArray();
            var respostas = new byte[urls.Length][];
            await Parallel.ForEachAsync(Enumerable.Range(0, urls.Length),
                new ParallelOptions { MaxDegreeOfParallelism = paralelo, CancellationToken = cancelar },
                async (i, ct) => respostas[i] = await BaixarAsync(cliente, urls[i], cancelar: ct));

            var registros = new JsonArray();
            for (var i = 0; i < urls.Length; i++)
            {
                var bruto = Path.Combine(Caminhos.Bruto,
                    $"{nome.Replace(".csv.gz", "")}_{consultas[i].Inicio[..4]}.csv");
                await File.WriteAllBytesAsync(bruto, respostas[i], cancelar);
                registros.Add(new JsonObject
                {
                    ["url"] = urls[i],
                    ["linhas"] = ContarLinhas(respostas[i]),
                    ["sha256"] = Manifesto.Sha256(respostas[i]),
                });
            }

            var conteudo = JuntarCsv(respostas);
            await File.WriteAllBytesAsync(Path.Combine(Caminhos.Dados, nome), Manifesto.Comprimir(conteudo), cancelar);
            arquivos[nome] = new JsonObject
            {
                ["fonte"] = "U.S. Geological Survey, catálogo ANSS ComCat (doi:10.5066/F7MS3QZH), domínio público",
                ["baixado_em"] = agora,
                ["linhas"] = ContarLinhas(conteudo),
                ["sha256"] = Manifesto.Sha256(conteudo),
                ["consultas"] = registros,
            };
            saida?.WriteLine($"{nome}: {ContarLinhas(conteudo)} eventos em {urls.Length} consulta(s)");
        }

        var costas = await BaixarAsync(cliente, UrlCostas, cancelar: cancelar);
        await File.WriteAllBytesAsync(Path.Combine(Caminhos.Dados, ArquivoCostas), costas, cancelar);
        arquivos[ArquivoCostas] = new JsonObject
        {
            ["fonte"] = $"Natural Earth, Coastline 1:110m ({VersaoNaturalEarth}), domínio público",
            ["baixado_em"] = agora,
            ["url"] = UrlCostas,
            ["sha256"] = Manifesto.Sha256(costas),
        };

        var manifesto = new JsonObject
        {
            ["descricao"] =
                "Cópia congelada dos dados usados na análise. O SHA-256 dos .gz é o do conteúdo descomprimido.",
            ["arquivos"] = arquivos,
        };
        Manifesto.Gravar(manifesto);

        foreach (var (nome, info) in arquivos)
        {
            var antes = anteriores[nome];
            if (antes is not null && antes["sha256"]!.GetValue<string>() != info!["sha256"]!.GetValue<string>())
            {
                var diferenca = (info["linhas"]?.GetValue<int>() ?? 0) - (antes["linhas"]?.GetValue<int>() ?? 0);
                saida?.WriteLine($"Atenção: {nome} mudou desde a última cópia ({diferenca:+#;-#;0} linhas).");
            }
        }

        return manifesto;
    }
}

/// <summary>Avisos de integridade dos dados. Por padrão vão para a saída de erro.</summary>
public static class Avisos
{
    public static Action<string> Emitir { get; set; } = mensagem => Console.Error.WriteLine($"Aviso: {mensagem}");
}
