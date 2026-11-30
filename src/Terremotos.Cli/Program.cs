using System.Text;
using Terremotos;
using Terremotos.Dados;

Console.OutputEncoding = Encoding.UTF8;
return await Comandos.Executar(args, Console.Out);

/// <summary>Comandos do projeto. Rode da raiz do repositório: <c>dotnet run --project src/Terremotos.Cli -- &lt;comando&gt;</c>.</summary>
public static class Comandos
{
    public const string Ajuda = """
        Uso: terremotos <comando>

          verificar   confere os arquivos de dados/ com o manifesto
          analisar    mostra todos os resultados (os números do README)
          figuras     desenha as figuras em figuras/, nos temas claro e escuro
          tudo        analisar + figuras
          atualizar   baixa tudo de novo do USGS e regrava dados/ e o manifesto

        Pela raiz do repositório: dotnet run --project src/Terremotos.Cli -- <comando>
        """;

    public static async Task<int> Executar(string[] args, TextWriter saida)
    {
        var comando = args.FirstOrDefault()?.ToLowerInvariant();
        switch (comando)
        {
            case "verificar":
                var problemas = Manifesto.Verificar();
                foreach (var problema in problemas)
                {
                    saida.WriteLine($"✗ {problema}");
                }

                if (problemas.Count == 0)
                {
                    var quantos = Manifesto.Arquivos(Manifesto.Ler()).Count;
                    saida.WriteLine($"✓ {quantos} arquivos de dados conferidos com o manifesto");
                }

                return problemas.Count == 0 ? 0 : 1;

            case "analisar":
                Relatorio.Escrever(Analise.Carregar(), saida);
                return 0;

            case "figuras":
                Desenhar(Analise.Carregar(), saida);
                return 0;

            case "tudo":
                var analise = Analise.Carregar();
                Relatorio.Escrever(analise, saida);
                saida.WriteLine();
                Desenhar(analise, saida);
                return 0;

            case "atualizar":
                await Catalogo.AtualizarAsync(saida);
                return 0;

            default:
                saida.WriteLine(Ajuda);
                return comando is null or "ajuda" or "--help" or "-h" ? 0 : 2;
        }
    }

    private static void Desenhar(Analise analise, TextWriter saida)
    {
        foreach (var arquivo in Terremotos.Graficos.Figuras.DesenharTodas(analise))
        {
            saida.WriteLine($"figura salva: {Path.GetRelativePath(Caminhos.Raiz, arquivo)}");
        }
    }
}
