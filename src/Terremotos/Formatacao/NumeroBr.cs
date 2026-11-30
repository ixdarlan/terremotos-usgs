using System.Globalization;

namespace Terremotos.Formatacao;

/// <summary>Números no formato brasileiro: 1.234,5, com o sinal de menos tipográfico (−).</summary>
public static class NumeroBr
{
    public const char Menos = '−';

    /// <summary>Formata com <paramref name="casas"/> casas decimais, arredondando metade para o par (como o Python).</summary>
    public static string Br(double valor, int casas = 0)
    {
        var arredondado = Math.Round(valor, casas, MidpointRounding.ToEven);
        if (arredondado == 0)
        {
            arredondado = 0; // evita "−0"
        }

        var texto = arredondado.ToString("N" + casas, CultureInfo.InvariantCulture);
        return texto.Replace(",", "§").Replace(".", ",").Replace("§", ".").Replace('-', Menos);
    }

    /// <summary>Rótulo de eixo: inteiros sem casas; frações com as casas necessárias para aparecer o primeiro algarismo.</summary>
    public static string Automatico(double valor)
    {
        if (valor == 0)
        {
            return "0";
        }

        if (Math.Abs(valor) >= 1 && valor == Math.Floor(valor))
        {
            return Br(valor);
        }

        var casas = Math.Max(1, -(int)Math.Floor(Math.Log10(Math.Abs(valor))));
        return Br(valor, casas);
    }
}
