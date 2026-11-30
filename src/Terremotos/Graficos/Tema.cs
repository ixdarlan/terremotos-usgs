using SkiaSharp;

namespace Terremotos.Graficos;

/// <summary>
/// Cores de um tema. Cada figura é desenhada nos dois temas e salva em
/// figuras/&lt;nome&gt;-claro.png e figuras/&lt;nome&gt;-escuro.png; o README troca entre elas
/// conforme o tema do GitHub.
/// </summary>
public sealed record Tema(
    string Nome,
    SKColor Fundo,
    SKColor Texto,
    SKColor Texto2,
    SKColor Grade,
    SKColor Eixo,
    SKColor Apagado,
    SKColor Azul,
    SKColor Laranja,
    SKColor Verde,
    SKColor Amarelo,
    SKColor[] Rampa)
{
    public static readonly Tema Claro = new(
        "claro",
        Fundo: Cor("#ffffff"),
        Texto: Cor("#191919"),
        Texto2: Cor("#666666"),
        Grade: Cor("#e7e7e7"),
        Eixo: Cor("#c2c2c2"),
        Apagado: Cor("#cfcfcf"),
        Azul: Cor("#257de0"),
        Laranja: Cor("#f47230"),
        Verde: Cor("#00b894"),
        Amarelo: Cor("#f2a600"),
        Rampa: [Cor("#84b9f3"), Cor("#257de0"), Cor("#0f4a96")]);

    public static readonly Tema Escuro = new(
        "escuro",
        Fundo: Cor("#0d1117"),
        Texto: Cor("#efefef"),
        Texto2: Cor("#9c9c9c"),
        Grade: Cor("#21262d"),
        Eixo: Cor("#474d57"),
        Apagado: Cor("#3b4250"),
        Azul: Cor("#338ced"),
        Laranja: Cor("#e76624"),
        Verde: Cor("#00a888"),
        Amarelo: Cor("#d28e05"),
        Rampa: [Cor("#1757ac"), Cor("#338ced"), Cor("#9dc8f7")]);

    public static IReadOnlyList<Tema> Todos { get; } = [Escuro, Claro];

    public bool EhClaro => Fundo == SKColors.White;

    private static SKColor Cor(string hex) => SKColor.Parse(hex);
}
