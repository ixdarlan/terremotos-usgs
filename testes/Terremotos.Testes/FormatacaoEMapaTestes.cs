using Terremotos.Formatacao;
using Terremotos.Mapa;

namespace Terremotos.Testes;

public class FormatacaoEMapaTestes
{
    // ---------- números no formato brasileiro ----------

    [Theory]
    [InlineData(173042, 0, "173.042")]
    [InlineData(1775.6, 2, "1.775,60")]
    [InlineData(1.09, 2, "1,09")]
    [InlineData(-3.25, 1, "−3,2")] // menos tipográfico; 3,25 arredonda para 3,2 (metade para o par, como no Python)
    [InlineData(0, 0, "0")]
    [InlineData(-0.2, 0, "0")] // sem "−0"
    public void Br(double valor, int casas, string esperado) => Assert.Equal(esperado, NumeroBr.Br(valor, casas));

    [Theory]
    [InlineData(0, "0")]
    [InlineData(10_000, "10.000")]
    [InlineData(0.1, "0,1")]
    [InlineData(0.02, "0,02")]
    [InlineData(2.5, "2,5")]
    [InlineData(-76, "−76")]
    public void RotulosDosEixos(double valor, string esperado) => Assert.Equal(esperado, NumeroBr.Automatico(valor));

    [Fact]
    public void FonteInterVemDoRepositorio()
    {
        Assert.True(File.Exists(Path.Combine(Caminhos.Fontes, "Inter-Regular.ttf")));
        Assert.True(File.Exists(Path.Combine(Caminhos.Fontes, "Inter-Bold.ttf")));
        Assert.True(File.Exists(Path.Combine(Caminhos.Fontes, "OFL.txt")));
    }

    // ---------- mapa centrado no Pacífico ----------

    [Fact]
    public void LongitudesFicamNoIntervaloDoMapa()
    {
        double[] lon = [-180, -31, -30, 0, 142, 179.9, 180, 329.9];
        var x = lon.Select(v => Pacifico.LongitudeNoMapa(v)).ToArray();
        Assert.All(x, v => Assert.InRange(v, Pacifico.Corte, Pacifico.Corte + 360 - 1e-9));
        Assert.Equal(Pacifico.Corte, x[2]);
        Assert.Equal(142, x[4]);
        Assert.Equal(180, x[0]); // −180 vira 180: o Pacífico fica no meio
        Assert.Equal(329, x[1], 9);
    }

    [Fact]
    public void CostaEQuebradaOndeCruzaABordaDoMapa()
    {
        (double, double)[][] costas =
        [
            [(-35, 0), (-31, 1), (-29, 2), (-25, 3)],
            [(170, 0), (179, 0), (-179, 0)],
        ];
        var pedacos = Pacifico.LinhasDasCostas(costas).ToArray();
        // a primeira linha cruza os 30° oeste e vira dois pedaços; a segunda cruza 180° sem quebrar
        Assert.Equal([2, 2, 3], pedacos.Select(p => p.X.Length));
        Assert.Equal([170.0, 179.0, 181.0], pedacos[2].X);
    }
}
