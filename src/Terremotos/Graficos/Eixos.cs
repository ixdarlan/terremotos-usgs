using SkiaSharp;

namespace Terremotos.Graficos;

/// <summary>Escala de um eixo: linear ou logarítmica. Min maior que Max inverte o eixo.</summary>
public sealed record Escala(double Min, double Max, bool Log = false)
{
    public double Fracao(double valor) => Log
        ? (Math.Log10(valor) - Math.Log10(Min)) / (Math.Log10(Max) - Math.Log10(Min))
        : (valor - Min) / (Max - Min);
}

/// <summary>Um item de legenda: linha, ponto (com o tamanho do Matplotlib, em pontos²) ou quadrado.</summary>
public abstract record ItemLegenda(string Rotulo, SKColor Cor);

public sealed record ItemLinha(string Rotulo, SKColor Cor, double Largura = 2) : ItemLegenda(Rotulo, Cor);

public sealed record ItemPonto(string Rotulo, SKColor Cor, double Tamanho, SKColor? Borda = null, double LarguraBorda = 0,
    float Alfa = 1) : ItemLegenda(Rotulo, Cor);

public sealed record ItemQuadrado(string Rotulo, SKColor Cor) : ItemLegenda(Rotulo, Cor);

public enum Ancora
{
    InferiorEsquerda,
    SuperiorEsquerda,
    SuperiorCentro,
}

/// <summary>
/// Área de dados de uma figura, no estilo do repositório: só os eixos esquerdo e inferior, grade
/// cinza atrás dos dados, sem tracinhos nas marcas e rótulos em cinza.
/// </summary>
public sealed class Eixos(Figura figura, SKRect area, Escala x, Escala y)
{
    private float _larguraRotulosY;

    public Figura Figura { get; } = figura;
    public SKRect Area { get; } = area;
    public Escala X { get; } = x;
    public Escala Y { get; } = y;
    private Tema Tema => Figura.Tema;
    private SKCanvas Canvas => Figura.Canvas;

    public float Px(double valor) => Area.Left + ((float)X.Fracao(valor) * Area.Width);

    public float Py(double valor) => Area.Bottom - ((float)Y.Fracao(valor) * Area.Height);

    public SKPoint Ponto(double vx, double vy) => new(Px(vx), Py(vy));

    // ---------- Moldura, grade e marcas ----------

    public void Grade(IEnumerable<double> xs, IEnumerable<double> ys)
    {
        using var pincel = Traco(Tema.Grade, 0.8);
        foreach (var v in xs)
        {
            Canvas.DrawLine(Px(v), Area.Top, Px(v), Area.Bottom, pincel);
        }

        foreach (var v in ys)
        {
            Canvas.DrawLine(Area.Left, Py(v), Area.Right, Py(v), pincel);
        }
    }

    public void Moldura()
    {
        using var pincel = Traco(Tema.Eixo, 0.8);
        pincel.StrokeCap = SKStrokeCap.Butt;
        Canvas.DrawLine(Area.Left, Area.Top, Area.Left, Area.Bottom, pincel);
        Canvas.DrawLine(Area.Left, Area.Bottom, Area.Right, Area.Bottom, pincel);
    }

    public void MarcasX(IEnumerable<(double Valor, string Rotulo)> marcas)
    {
        foreach (var (valor, rotulo) in marcas)
        {
            Figura.Texto(rotulo, Px(valor), Area.Bottom + Figura.Pt(6), 11, Tema.Texto2, ha: Horizontal.Centro,
                va: Vertical.Topo);
        }
    }

    public void MarcasY(IEnumerable<(double Valor, string Rotulo)> marcas)
    {
        foreach (var (valor, rotulo) in marcas)
        {
            Figura.Texto(rotulo, Area.Left - Figura.Pt(6), Py(valor), 11, Tema.Texto2, ha: Horizontal.Direita,
                va: Vertical.Centro);
            _larguraRotulosY = Math.Max(_larguraRotulosY, Figura.LarguraDoTexto(rotulo, 11));
        }
    }

    public void NomeX(string nome) =>
        Figura.Texto(nome, Area.MidX, Area.Bottom + Figura.Pt(6 + 11 + 6), 11, Tema.Texto2, ha: Horizontal.Centro,
            va: Vertical.Topo);

    public void NomeY(string nome)
    {
        var x = Area.Left - Figura.Pt(6 + 4) - _larguraRotulosY - Figura.Pt(5.5);
        Figura.Texto(nome, x, Area.MidY, 11, Tema.Texto2, ha: Horizontal.Centro, va: Vertical.Centro, rotacao: -90);
    }

    public void Titulo(string titulo, string? subtitulo = null) => Figura.Titulo(Area.Left, Area.Top, titulo, subtitulo);

    // ---------- Dados ----------

    /// <summary>Pontos como no scatter do Matplotlib: <paramref name="tamanho"/> é a área do marcador em pontos².</summary>
    public void Pontos(IReadOnlyList<double> xs, IReadOnlyList<double> ys, double tamanho, SKColor cor, float alfa = 1,
        SKColor? borda = null, double larguraBorda = 0, Func<double, double>? transformarX = null)
    {
        var raio = Figura.Pt(Math.Sqrt(tamanho)) / 2;
        using var preenchimento = new SKPaint
        {
            Color = cor.WithAlpha((byte)Math.Round(alfa * 255)),
            IsAntialias = true,
            Style = SKPaintStyle.Fill,
        };
        using var contorno = borda is { } b ? Traco(b, larguraBorda) : null;

        Canvas.Save();
        Canvas.ClipRect(Area);
        for (var i = 0; i < xs.Count; i++)
        {
            var px = Px(transformarX?.Invoke(xs[i]) ?? xs[i]);
            var py = Py(ys[i]);
            Canvas.DrawCircle(px, py, raio, preenchimento);
            if (contorno is not null)
            {
                Canvas.DrawCircle(px, py, raio, contorno);
            }
        }

        Canvas.Restore();
    }

    public void Linha(IReadOnlyList<double> xs, IReadOnlyList<double> ys, SKColor cor, double largura = 2,
        bool recortar = true)
    {
        using var construtor = new SKPathBuilder();
        construtor.MoveTo(Ponto(xs[0], ys[0]));
        for (var i = 1; i < xs.Count; i++)
        {
            construtor.LineTo(Ponto(xs[i], ys[i]));
        }

        using var caminho = construtor.Detach();
        using var pincel = Traco(cor, largura);
        Canvas.Save();
        if (recortar)
        {
            Canvas.ClipRect(Area);
        }

        Canvas.DrawPath(caminho, pincel);
        Canvas.Restore();
    }

    public void Retangulo(double x0, double y0, double x1, double y1, SKColor cor)
    {
        using var pincel = new SKPaint { Color = cor, IsAntialias = true, Style = SKPaintStyle.Fill };
        Canvas.DrawRect(SKRect.Create(Px(x0), Py(y1), Px(x1) - Px(x0), Py(y0) - Py(y1)), pincel);
    }

    // ---------- Anotações ----------

    /// <summary>Texto em <paramref name="posicaoTexto"/> ligado por um traço fino ao ponto <paramref name="alvo"/> (coordenadas de dados).</summary>
    public void Anotar(string texto, (double X, double Y) alvo, (double X, double Y) posicaoTexto,
        Horizontal ha = Horizontal.Centro, Vertical va = Vertical.Centro, double tamanho = 10)
    {
        var ancora = Ponto(posicaoTexto.X, posicaoTexto.Y);
        var destino = Ponto(alvo.X, alvo.Y);
        var caixa = Figura.Caixa(texto, ancora.X, ancora.Y, tamanho, ha: ha, va: va);

        // como no Matplotlib: o traço sai do centro da caixa do texto, cortado na borda, com folga de 2 pt
        var inicio = SaidaDaCaixa(caixa, destino);
        var direcao = destino - inicio;
        var comprimento = direcao.Length;
        if (comprimento > Figura.Pt(4))
        {
            var unitario = new SKPoint(direcao.X / comprimento, direcao.Y / comprimento);
            var folga = Figura.Pt(2);
            using var pincel = Traco(Tema.Texto2, 0.8);
            Canvas.DrawLine(inicio + new SKPoint(unitario.X * folga, unitario.Y * folga),
                destino - new SKPoint(unitario.X * folga, unitario.Y * folga), pincel);
        }

        Figura.Texto(texto, ancora.X, ancora.Y, tamanho, Tema.Texto, ha: ha, va: va);
    }

    /// <summary>Texto deslocado de um ponto de dados por (dx, dy) em pontos tipográficos (dy positivo sobe).</summary>
    public void TextoDeslocado(string texto, (double X, double Y) alvo, (double Dx, double Dy) deslocamento,
        Horizontal ha, Vertical va, double tamanho = 10) =>
        Figura.Texto(texto, Px(alvo.X) + Figura.Pt(deslocamento.Dx), Py(alvo.Y) - Figura.Pt(deslocamento.Dy), tamanho,
            Tema.Texto, ha: ha, va: va);

    private static SKPoint SaidaDaCaixa(SKRect caixa, SKPoint destino)
    {
        var centro = new SKPoint(caixa.MidX, caixa.MidY);
        var d = destino - centro;
        if (caixa.Contains(destino) || (d.X == 0 && d.Y == 0))
        {
            return centro;
        }

        var tx = d.X == 0 ? float.PositiveInfinity : (caixa.Width / 2) / Math.Abs(d.X);
        var ty = d.Y == 0 ? float.PositiveInfinity : (caixa.Height / 2) / Math.Abs(d.Y);
        var t = Math.Min(tx, ty);
        return centro + new SKPoint(d.X * t, d.Y * t);
    }

    // ---------- Legenda ----------

    /// <summary>
    /// Legenda sem moldura, com as medidas do Matplotlib (em unidades do tamanho da fonte): alça de
    /// <paramref name="comprimentoAlca"/>, 0,8 entre alça e texto, 0,5 entre linhas e 2 entre colunas.
    /// Os itens preenchem uma coluna por vez.
    /// </summary>
    public void Legenda(IReadOnlyList<ItemLegenda> itens, SKPoint ponto, Ancora ancora, int colunas = 1,
        double comprimentoAlca = 2, double alturaAlca = 0.7, double escalaMarcador = 1, double margemDoPonto = 0.5)
    {
        const double tamanho = 10;
        var fs = Figura.Pt(tamanho);
        var altLinha = 1.2f * fs;
        var passoLinha = altLinha + (0.5f * fs);
        var alca = (float)comprimentoAlca * fs;
        var folgaTexto = 0.8f * fs;
        var entreColunas = 2f * fs;
        var borda = 0.4f * fs;
        var afastamento = (float)margemDoPonto * fs;

        var linhasPorColuna = (int)Math.Ceiling(itens.Count / (double)colunas);
        var grupos = Enumerable.Range(0, colunas)
            .Select(c => itens.Skip(c * linhasPorColuna).Take(linhasPorColuna).ToArray())
            .Where(g => g.Length > 0)
            .ToArray();
        var largurasColunas = grupos
            .Select(g => alca + folgaTexto + g.Max(i => Figura.LarguraDoTexto(i.Rotulo, tamanho)))
            .ToArray();
        var largura = largurasColunas.Sum() + ((grupos.Length - 1) * entreColunas) + (2 * borda);
        var altura = (linhasPorColuna * altLinha) + ((linhasPorColuna - 1) * 0.5f * fs) + (2 * borda);

        var (esquerda, topo) = ancora switch
        {
            Ancora.InferiorEsquerda => (ponto.X + afastamento, ponto.Y - afastamento - altura),
            Ancora.SuperiorEsquerda => (ponto.X + afastamento, ponto.Y + afastamento),
            _ => (ponto.X - (largura / 2), ponto.Y + afastamento),
        };

        var xColuna = esquerda + borda;
        for (var c = 0; c < grupos.Length; c++)
        {
            for (var l = 0; l < grupos[c].Length; l++)
            {
                var item = grupos[c][l];
                var meioY = topo + borda + (l * passoLinha) + (altLinha / 2);
                DesenharAlca(item, xColuna, meioY, alca, (float)alturaAlca * fs, escalaMarcador);
                Figura.Texto(item.Rotulo, xColuna + alca + folgaTexto, meioY, tamanho, Tema.Texto, va: Vertical.Centro);
            }

            xColuna += largurasColunas[c] + entreColunas;
        }
    }

    private void DesenharAlca(ItemLegenda item, float x, float meioY, float comprimento, float altura, double escala)
    {
        switch (item)
        {
            case ItemLinha linha:
                using (var pincel = Traco(linha.Cor, linha.Largura))
                {
                    Canvas.DrawLine(x, meioY, x + comprimento, meioY, pincel);
                }

                break;

            case ItemPonto ponto:
                var raio = Figura.Pt(Math.Sqrt(ponto.Tamanho) * escala) / 2;
                using (var pincel = new SKPaint
                {
                    Color = ponto.Cor.WithAlpha((byte)Math.Round(ponto.Alfa * 255)),
                    IsAntialias = true,
                })
                {
                    Canvas.DrawCircle(x + (comprimento / 2), meioY, raio, pincel);
                }

                if (ponto.Borda is { } b)
                {
                    using var contorno = Traco(b, ponto.LarguraBorda);
                    Canvas.DrawCircle(x + (comprimento / 2), meioY, raio, contorno);
                }

                break;

            case ItemQuadrado quadrado:
                using (var pincel = new SKPaint { Color = quadrado.Cor, IsAntialias = true })
                {
                    Canvas.DrawRect(SKRect.Create(x, meioY - (altura / 2), comprimento, altura), pincel);
                }

                break;
        }
    }

    private static SKPaint Traco(SKColor cor, double largura) => new()
    {
        Color = cor,
        IsAntialias = true,
        Style = SKPaintStyle.Stroke,
        StrokeWidth = Figura.Pt(largura),
        StrokeCap = SKStrokeCap.Round,
        StrokeJoin = SKStrokeJoin.Round,
    };
}
