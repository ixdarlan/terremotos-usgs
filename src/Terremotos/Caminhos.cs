namespace Terremotos;

/// <summary>
/// Pastas do repositório. A raiz é a pasta que contém <c>Terremotos.slnx</c>, procurada a partir da
/// pasta atual e, se não achar, a partir da pasta do executável.
/// </summary>
public static class Caminhos
{
    private const string Marcador = "Terremotos.slnx";
    private static string? _raiz;

    /// <summary>Raiz do repositório. Pode ser trocada (por exemplo, nos testes).</summary>
    public static string Raiz
    {
        get => _raiz ??= Encontrar();
        set => _raiz = value;
    }

    public static string Dados => Path.Combine(Raiz, "dados");
    public static string Bruto => Path.Combine(Dados, "bruto");
    public static string Manifesto => Path.Combine(Dados, "manifesto.json");
    public static string Figuras => Path.Combine(Raiz, "figuras");
    public static string Fontes => Path.Combine(Raiz, "fontes");

    private static string Encontrar()
    {
        foreach (var inicio in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            for (var pasta = new DirectoryInfo(inicio); pasta is not null; pasta = pasta.Parent)
            {
                if (File.Exists(Path.Combine(pasta.FullName, Marcador)))
                {
                    return pasta.FullName;
                }
            }
        }

        throw new DirectoryNotFoundException(
            $"Não achei a raiz do repositório (a pasta com {Marcador}). Rode o comando de dentro do repositório.");
    }
}
