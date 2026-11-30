using System.Net;
using System.Text;
using Terremotos.Dados;

namespace Terremotos.Testes;

public class DadosTestes
{
    [Fact]
    public void JuntarCsvMantemUmCabecalho()
    {
        var a = Encoding.UTF8.GetBytes("time,mag\n2000-01-01,4.5\n2000-02-01,5.0\n");
        var b = Encoding.UTF8.GetBytes("time,mag\n2001-01-01,6.1\n");
        Assert.Equal("time,mag\n2000-01-01,4.5\n2000-02-01,5.0\n2001-01-01,6.1\n",
            Encoding.UTF8.GetString(Catalogo.JuntarCsv([a, b])));
    }

    [Fact]
    public void JuntarCsvRecusaCabecalhosDiferentes() =>
        Assert.Throws<FormatException>(() => Catalogo.JuntarCsv(
            [Encoding.UTF8.GetBytes("time,mag\n1,2\n"), Encoding.UTF8.GetBytes("time,depth\n3,4\n")]));

    [Fact]
    public void LeitorRespeitaCamposEntreAspas()
    {
        const string csv = """
            time,latitude,longitude,depth,mag,magType,id,place,type
            2004-12-26T00:58:53.450Z,3.295,95.982,30,9.1,mww,usp0006,"2004 Sumatra, ""Andaman"" Islands",earthquake

            """;
        var evento = Assert.Single(LeitorCsv.Ler(csv));
        Assert.Equal("2004 Sumatra, \"Andaman\" Islands", evento.Local);
        Assert.Equal(9.1, evento.Magnitude);
        Assert.Equal(new DateTimeOffset(2004, 12, 26, 0, 58, 53, 450, TimeSpan.Zero), evento.Tempo);
        Assert.True(evento.EhTerremoto);
    }

    [Fact]
    public void HashDeGzNaoDependeDaCompressao()
    {
        var conteudo = Encoding.UTF8.GetBytes("time,mag\n" + string.Concat(Enumerable.Repeat("2000-01-01,4.5\n", 1000)));
        var pasta = Directory.CreateTempSubdirectory().FullName;
        var forte = Path.Combine(pasta, "a.csv.gz");
        var fraco = Path.Combine(pasta, "b.csv.gz");
        File.WriteAllBytes(forte, Manifesto.Comprimir(conteudo));
        using (var arquivo = File.Create(fraco))
        using (var gz = new System.IO.Compression.GZipStream(arquivo, System.IO.Compression.CompressionLevel.Fastest))
        {
            gz.Write(conteudo);
        }

        Assert.Equal(Manifesto.Sha256(conteudo), Manifesto.HashDoArquivo(forte));
        Assert.Equal(Manifesto.Sha256(conteudo), Manifesto.HashDoArquivo(fraco));
    }

    [Fact]
    public void CatalogoBaixadoAnoAAno()
    {
        var consultas = Catalogo.Consultas[Catalogo.ArquivoCatalogo];
        Assert.Equal(25, consultas.Count);
        Assert.Equal("2000-01-01", consultas[0].Inicio);
        Assert.Contains(consultas[^1].Filtros, f => f is { Key: "endtime", Value: "2025-01-01" });
    }

    [Fact]
    public void UrlsSaoAsMesmasDoManifesto()
    {
        // As consultas do C# têm de ser idênticas às que geraram a cópia congelada.
        var arquivos = Manifesto.Arquivos(Manifesto.Ler());
        foreach (var (nome, consultas) in Catalogo.Consultas)
        {
            var gravadas = arquivos[nome]!["consultas"]!.AsArray().Select(c => c!["url"]!.GetValue<string>());
            Assert.Equal(gravadas, consultas.Select(Catalogo.UrlUsgs));
        }

        Assert.Equal(Catalogo.UrlCostas, arquivos[Catalogo.ArquivoCostas]!["url"]!.GetValue<string>());
    }

    [Fact]
    public async Task BaixarTentaDeNovoQuandoOServidorFalha()
    {
        var agentes = new List<string>();
        var servidor = new ServidorFalso(n =>
        {
            if (n < 3)
            {
                throw new HttpRequestException("fora do ar");
            }

            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent("ok"u8.ToArray()) };
        }, agentes);
        using var cliente = new HttpClient(servidor);
        cliente.DefaultRequestHeaders.UserAgent.ParseAdd(Catalogo.Agente);

        var resposta = await Catalogo.BaixarAsync(cliente, "https://exemplo.invalid", espera: TimeSpan.Zero);
        Assert.Equal("ok"u8.ToArray(), resposta);
        Assert.Equal(3, servidor.Chamadas);
        Assert.Equal(Catalogo.Agente, agentes[0]);
    }

    [Fact]
    public async Task BaixarNaoInsisteEmConsultaRecusada()
    {
        var servidor = new ServidorFalso(_ => new HttpResponseMessage(HttpStatusCode.BadRequest));
        using var cliente = new HttpClient(servidor);
        var erro = await Assert.ThrowsAsync<InvalidOperationException>(
            () => Catalogo.BaixarAsync(cliente, "https://exemplo.invalid", espera: TimeSpan.Zero));
        Assert.Contains("recusou", erro.Message);
        Assert.Equal(1, servidor.Chamadas);
    }

    [Fact]
    public void ArquivosDeDadosBatemComOManifesto() => Assert.Empty(Manifesto.Verificar());

    [Fact]
    public async Task ComandoVerificar()
    {
        var saida = new StringWriter();
        Assert.Equal(0, await Comandos.Executar(["verificar"], saida));
        Assert.Contains("conferidos", saida.ToString());
    }

    [Fact]
    public async Task ComandoDesconhecidoMostraAAjuda()
    {
        var saida = new StringWriter();
        Assert.Equal(2, await Comandos.Executar(["xyz"], saida));
        Assert.Contains("Uso: terremotos", saida.ToString());
    }

    private sealed class ServidorFalso(Func<int, HttpResponseMessage> responder, List<string>? agentes = null)
        : HttpMessageHandler
    {
        public int Chamadas { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage pedido, CancellationToken cancelar)
        {
            agentes?.Add(pedido.Headers.UserAgent.ToString());
            return Task.FromResult(responder(++Chamadas));
        }
    }
}
