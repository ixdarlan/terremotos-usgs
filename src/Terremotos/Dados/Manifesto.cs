using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Terremotos.Dados;

/// <summary>
/// dados/manifesto.json: para cada arquivo congelado, de onde veio, quando foi baixado e o SHA-256.
/// Nos .gz o hash é o do conteúdo descomprimido, que não depende do compressor.
/// </summary>
public static class Manifesto
{
    private static readonly JsonSerializerOptions Opcoes = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // mantém os acentos legíveis
    };

    public static string Sha256(ReadOnlySpan<byte> conteudo) => Convert.ToHexStringLower(SHA256.HashData(conteudo));

    public static string HashDoArquivo(string caminho)
    {
        var bytes = File.ReadAllBytes(caminho);
        if (caminho.EndsWith(".gz", StringComparison.OrdinalIgnoreCase))
        {
            bytes = Descomprimir(bytes);
        }

        return Sha256(bytes);
    }

    public static byte[] Descomprimir(byte[] gz)
    {
        using var entrada = new GZipStream(new MemoryStream(gz), CompressionMode.Decompress);
        using var saida = new MemoryStream();
        entrada.CopyTo(saida);
        return saida.ToArray();
    }

    public static byte[] Comprimir(byte[] conteudo)
    {
        using var saida = new MemoryStream();
        using (var gz = new GZipStream(saida, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            gz.Write(conteudo);
        }

        return saida.ToArray();
    }

    /// <summary>O manifesto inteiro, ou um objeto com "arquivos" vazio se ele não existir.</summary>
    public static JsonObject Ler(string? caminho = null)
    {
        caminho ??= Caminhos.Manifesto;
        if (!File.Exists(caminho))
        {
            return new JsonObject { ["arquivos"] = new JsonObject() };
        }

        return JsonNode.Parse(File.ReadAllText(caminho))!.AsObject();
    }

    public static JsonObject Arquivos(JsonObject manifesto) => manifesto["arquivos"]!.AsObject();

    public static void Gravar(JsonObject manifesto, string? caminho = null)
    {
        caminho ??= Caminhos.Manifesto;
        File.WriteAllText(caminho, manifesto.ToJsonString(Opcoes) + "\n");
    }

    /// <summary>Confere os arquivos de dados/ com o manifesto. Devolve os problemas (vazio se tudo bate).</summary>
    public static IReadOnlyList<string> Verificar(string? pastaDados = null)
    {
        pastaDados ??= Caminhos.Dados;
        var arquivos = Arquivos(Ler(Path.Combine(pastaDados, "manifesto.json")));
        if (arquivos.Count == 0)
        {
            return ["dados/manifesto.json não existe ou está vazio"];
        }

        var problemas = new List<string>();
        foreach (var (nome, info) in arquivos)
        {
            var caminho = Path.Combine(pastaDados, nome);
            if (!File.Exists(caminho))
            {
                problemas.Add($"{nome}: arquivo não encontrado");
            }
            else if (HashDoArquivo(caminho) != info!["sha256"]!.GetValue<string>())
            {
                problemas.Add($"{nome}: o conteúdo não bate com o hash do manifesto");
            }
        }

        return problemas;
    }

    /// <summary>Data do download de um arquivo, como está no manifesto.</summary>
    public static DateTimeOffset BaixadoEm(string nome) =>
        DateTimeOffset.Parse(Arquivos(Ler())[nome]!["baixado_em"]!.GetValue<string>(),
            System.Globalization.CultureInfo.InvariantCulture);
}
