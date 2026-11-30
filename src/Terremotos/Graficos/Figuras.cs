using SkiaSharp;
using Terremotos.Dados;
using Terremotos.Mapa;
using Terremotos.Sismologia;
using static Terremotos.Formatacao.NumeroBr;

namespace Terremotos.Graficos;

/// <summary>
/// As cinco figuras da análise. Cada uma é desenhada nos dois temas e salva em
/// figuras/&lt;nome&gt;-claro.png e figuras/&lt;nome&gt;-escuro.png. As medidas (em pixels, a 160 dpi)
/// reproduzem as figuras originais, feitas em Matplotlib.
/// </summary>
public static class Figuras
{
    private const string FonteUsgs = "Dados: USGS, catálogo ComCat (domínio público)";

    public static IReadOnlyList<string> DesenharTodas(Analise a, string? pasta = null)
    {
        pasta ??= Caminhos.Figuras;
        var costas = Catalogo.CarregarCostas();
        var salvas = new List<string>();
        foreach (var tema in Tema.Todos)
        {
            salvas.Add(Salvar(pasta, "mapa", Mapa(a, costas, tema), tema));
            salvas.Add(Salvar(pasta, "gutenberg-richter", GutenbergRichter(a, tema), tema));
            salvas.Add(Salvar(pasta, "energia", Energia(a, tema), tema));
            salvas.Add(Salvar(pasta, "omori", Omori(a, tema), tema));
            salvas.Add(Salvar(pasta, "andes", Andes(a, tema), tema));
        }

        return salvas;
    }

    private static string Salvar(string pasta, string nome, Figura figura, Tema tema)
    {
        using (figura)
        {
            var caminho = Path.Combine(pasta, $"{nome}-{tema.Nome}.png");
            figura.Salvar(caminho);
            return caminho;
        }
    }

    // ---------- 2. Onde a Terra treme ----------

    public static Figura Mapa(Analise a, IReadOnlyList<(double Lon, double Lat)[]> costas, Tema t)
    {
        const double inicioX = Pacifico.Corte, fimX = Pacifico.Corte + 360, inicioY = -78, fimY = 88;
        var fig = new Figura(2000, 1215, t);
        const float esquerda = 75, direita = 1942, topo = 148;
        var altura = (float)((direita - esquerda) * (fimY - inicioY) / (fimX - inicioX)); // proporção 1:1 em graus
        var ax = new Eixos(fig, new SKRect(esquerda, topo, direita, topo + altura),
            new Escala(inicioX, fimX), new Escala(inicioY, fimY));

        foreach (var (xs, ys) in Pacifico.LinhasDasCostas(costas))
        {
            ax.Linha(xs, ys, t.Eixo, 0.6);
        }

        // rasos primeiro, profundos por cima
        for (var faixa = 0; faixa < Analise.Profundidades.Count; faixa++)
        {
            var grupo = a.Terremotos.Where(e => Analise.FaixaDe(e.Profundidade) == faixa).ToArray();
            ax.Pontos(grupo.Select(e => Pacifico.LongitudeNoMapa(e.Longitude)).ToArray(),
                grupo.Select(e => e.Latitude).ToArray(), 1.3, t.Rampa[faixa], alfa: 0.85f);
        }

        // (texto, longitude e latitude do ponto, longitude e latitude do texto)
        (string, (double, double), (double, double))[] destaques =
        [
            ("Japão", (142, 38), (163, 28)),
            ("Tonga e Fiji:\nos mais profundos", (-178, -20), (-150, -42)),
            ("Andes", (-70, -24), (-48, -38)),
            ("Himalaia", (85, 29), (66, 48)),
        ];
        foreach (var (texto, (lon, lat), (lonTexto, latTexto)) in destaques)
        {
            ax.Anotar(texto, (Pacifico.LongitudeNoMapa(lon), lat), (Pacifico.LongitudeNoMapa(lonTexto), latTexto));
        }

        ax.Legenda(
            Analise.Profundidades.Select((f, i) => (ItemLegenda)new ItemPonto(f.Nome, t.Rampa[i], 1.3, Alfa: 0.85f))
                .ToArray(),
            new SKPoint(ax.Area.MidX, ax.Area.Bottom), Ancora.SuperiorCentro, colunas: 3, escalaMarcador: 7);
        ax.Titulo("Os terremotos desenham as placas tectônicas",
            $"{Br(a.Terremotos.Count)} terremotos de magnitude 4,5 ou mais, 2000 a 2024, coloridos pela profundidade");
        fig.Fonte("Dados: USGS, catálogo ComCat (domínio público). Contornos: Natural Earth");
        return fig;
    }

    // ---------- 3. Gutenberg-Richter ----------

    public static Figura GutenbergRichter(Analise a, Tema t)
    {
        var fig = new Figura(1392, 996, t);
        var ax = new Eixos(fig, new SKRect(228, 146, 1343, 810), new Escala(4.4, 9.3),
            new Escala(0.02, 20000, Log: true));
        double[] inteiras = [5, 6, 7, 8, 9];
        double[] decadas = [0.1, 1, 10, 100, 1000, 10000];
        ax.Grade(inteiras, decadas);

        var linha = Enumerable.Range(0, 50).Select(i => Analise.Mc + (i * (9.1 - Analise.Mc) / 49)).ToArray();
        ax.Linha(linha, linha.Select(a.GR.PorAno).ToArray(), t.Laranja);

        var incompletos = Enumerable.Range(0, a.MagnitudesGrade.Length).Where(i => a.MagnitudesGrade[i] < Analise.Mc)
            .ToArray();
        var completos = Enumerable.Range(0, a.MagnitudesGrade.Length).Where(i => a.MagnitudesGrade[i] >= Analise.Mc)
            .ToArray();
        ax.Pontos(incompletos.Select(i => a.MagnitudesGrade[i]).ToArray(), incompletos.Select(i => a.PorAnoGrade[i]).ToArray(),
            34, t.Apagado, borda: t.Fundo, larguraBorda: 1.2);
        ax.Pontos(completos.Select(i => a.MagnitudesGrade[i]).ToArray(), completos.Select(i => a.PorAnoGrade[i]).ToArray(),
            34, t.Azul, borda: t.Fundo, larguraBorda: 1.2);
        ax.Moldura();

        foreach (var (m, modelo, deslocamento) in new[]
                 {
                     (5.0, "{0} por ano", (12.0, 6.0)), (7.0, "{0} por ano", (12.0, 6.0)), (9.0, "2 em 25 anos", (-10.0, -12.0)),
                 })
        {
            var valor = a.PorAnoAcima(m);
            var rotulo = string.Format(System.Globalization.CultureInfo.InvariantCulture, modelo,
                Br(valor, valor >= 10 ? 0 : 1));
            ax.TextoDeslocado($"magnitude {Br(m)} ou mais:\n{rotulo}", (m, valor), deslocamento,
                deslocamento.Item1 > 0 ? Horizontal.Esquerda : Horizontal.Direita,
                deslocamento.Item2 > 0 ? Vertical.Base : Vertical.Topo);
        }

        ax.MarcasX(inteiras.Select(v => (v, Br(v))));
        ax.MarcasY(decadas.Select(v => (v, Automatico(v))));
        ax.NomeX("magnitude");
        ax.NomeY("terremotos por ano com essa magnitude ou mais");
        ax.Legenda(
        [
            new ItemLinha($"lei de Gutenberg-Richter (b = {Br(a.GR.B, 2)})", t.Laranja),
            new ItemPonto("abaixo de 5: catálogo incompleto", t.Apagado, 34, t.Fundo, 1.2),
            new ItemPonto("catálogo do USGS", t.Azul, 34, t.Fundo, 1.2),
        ], new SKPoint(ax.Area.Left, ax.Area.Bottom), Ancora.InferiorEsquerda);
        ax.Titulo($"Cada ponto de magnitude: {Br(Math.Pow(10, a.GR.B))} vezes mais raro",
            "Número de terremotos por ano acima de cada magnitude, 2000 a 2024 (escala logarítmica)");
        fig.Fonte(FonteUsgs);
        return fig;
    }

    // ---------- 4. Energia ----------

    public static Figura Energia(Analise a, Tema t)
    {
        var fig = new Figura(1690, 540, t);
        var ax = new Eixos(fig, new SKRect(48, 146, 1643, 312), new Escala(0, 1), new Escala(0, 1));
        (string Nome, double Parte, SKColor Cor)[] partes =
        [
            ("Sumatra, 2004 (magnitude 9,1)", a.Fatia(1), t.Azul),
            ("Tōhoku, Japão, 2011 (magnitude 9,1)", a.Fatia(2) - a.Fatia(1), t.Laranja),
            ("os 8 seguintes", a.Fatia(10) - a.Fatia(2), t.Verde),
            ($"os outros {Br(a.Terremotos.Count - 10)} terremotos", 1 - a.Fatia(10), t.Apagado),
        ];

        const double folga = 0.003; // fresta entre os blocos
        var inicio = 0.0;
        foreach (var (_, parte, cor) in partes)
        {
            ax.Retangulo(inicio, 0, inicio + parte - folga, 1, cor);
            var textoClaro = cor != t.Apagado || !t.EhClaro;
            fig.Texto($"{Br(100 * parte)}%", ax.Px(inicio + 0.012), ax.Py(0.5), 13,
                textoClaro ? SKColors.White : SKColor.Parse("#0b0b0b"), negrito: true, va: Vertical.Centro);
            inicio += parte;
        }

        ax.Legenda(partes.Select(p => (ItemLegenda)new ItemQuadrado(p.Nome, p.Cor)).ToArray(),
            new SKPoint(ax.Area.Left, ax.Area.Bottom + (0.2f * ax.Area.Height)), Ancora.SuperiorEsquerda, colunas: 2,
            comprimentoAlca: 1.2, alturaAlca: 1.2, margemDoPonto: 0);
        ax.Titulo($"Dois terremotos liberaram {Br(100 * a.Fatia(2))}% da energia de 25 anos",
            $"Energia de todos os {Br(a.Terremotos.Count)} terremotos de magnitude 4,5 ou mais, 2000 a 2024");
        fig.Fonte("Dados: USGS, catálogo ComCat. Energia estimada pela magnitude: log₁₀ E = 1,5 M + 4,8");
        return fig;
    }

    // ---------- 5. Omori ----------

    public static Figura Omori(Analise a, Tema t)
    {
        var fig = new Figura(1392, 996, t);
        var ax = new Eixos(fig, new SKRect(228, 146, 1343, 810), new Escala(0.008, 500, Log: true),
            new Escala(1, 2000, Log: true));
        (double, string)[] marcos = [(0.01, "15 min"), (0.1, "2,4 h"), (1, "1 dia"), (7, "1 semana"), (30, "1 mês"), (365, "1 ano")];
        double[] decadas = [1, 10, 100, 1000];
        ax.Grade(marcos.Select(m => m.Item1), decadas);

        var curva = Sismologia.Omori.Logspace(Math.Log10(0.01), Math.Log10(365), 200);
        ax.Linha(curva, curva.Select(a.Omori.TaxaPrevista).ToArray(), t.Laranja);
        var comDado = Enumerable.Range(0, a.Omori.Centros.Length).Where(i => a.Omori.TemDado[i]).ToArray();
        ax.Pontos(comDado.Select(i => a.Omori.Centros[i]).ToArray(), comDado.Select(i => a.Omori.Taxa[i]).ToArray(),
            40, t.Azul, borda: t.Fundo, larguraBorda: 1.5);
        ax.Moldura();

        ax.MarcasX(marcos);
        ax.MarcasY(decadas.Select(v => (v, Automatico(v))));
        ax.NomeX("tempo depois do terremoto principal");
        ax.NomeY("réplicas por dia");
        ax.Legenda(
        [
            new ItemLinha($"lei de Omori (p = {Br(a.Omori.P, 2)})", t.Laranja),
            new ItemPonto("réplicas de Tōhoku (magnitude 4,5+)", t.Azul, 40, t.Fundo, 1.5),
        ], new SKPoint(ax.Area.Left, ax.Area.Bottom), Ancora.InferiorEsquerda);
        ax.Titulo("As réplicas diminuem como 1/t",
            $"Réplicas do terremoto de Tōhoku ({a.Principal.Tempo:dd/MM/yyyy}) num raio de 600 km, no ano seguinte");
        fig.Fonte(FonteUsgs);
        return fig;
    }

    // ---------- 6. Andes ----------

    public static Figura Andes(Analise a, Tema t)
    {
        var fig = new Figura(1500, 996, t);
        var ax = new Eixos(fig, new SKRect(238, 146, 1415, 810), new Escala(-76, -60), new Escala(700, -10));
        var longitudes = Enumerable.Range(0, 9).Select(i => -76.0 + (2 * i)).ToArray();
        var profundidades = Enumerable.Range(0, 8).Select(i => 100.0 * i).ToArray();
        ax.Grade(longitudes, profundidades);
        ax.Pontos(a.FaixaAndes.Select(e => e.Longitude).ToArray(), a.FaixaAndes.Select(e => e.Profundidade).ToArray(),
            10, t.Azul, alfa: 0.6f);
        ax.Moldura();

        (string, (double, double), (double, double))[] notas =
        [
            ("fossa Peru-Chile:\na placa começa a afundar", (-71.4, 25), (-75.6, 230)),
            ("a placa de Nazca desce\npor baixo dos Andes", (-67.6, 200), (-64.6, 120)),
            ("terremotos a mais de\n500 km de profundidade", (-63.4, 570), (-68.6, 470)),
        ];
        foreach (var (texto, ponto, posicao) in notas)
        {
            ax.Anotar(texto, ponto, posicao, Horizontal.Esquerda);
        }

        ax.MarcasX(longitudes.Select(v => (v, Automatico(v))));
        ax.MarcasY(profundidades.Select(v => (v, Automatico(v))));
        ax.NomeX("longitude (graus; à esquerda, o oceano Pacífico)");
        ax.NomeY("profundidade (km)");
        ax.Titulo("Uma placa afundando sob a América do Sul",
            "Profundidade dos terremotos entre 18° e 26° sul (norte do Chile, Bolívia e norte da Argentina), 2000 a 2024");
        fig.Fonte(FonteUsgs);
        return fig;
    }
}
