using Core.Rules;
using FluentAssertions;

namespace CardZone.Tests.Core.Rules;

public class MesHondurasTests
{
    private static DateTimeOffset Utc(int y, int m, int d, int h = 0) => new(y, m, d, h, 0, 0, TimeSpan.Zero);

    [Fact]
    public void RangoUtc_Primero0300Utc_SigueSiendoElMesAnteriorEnHonduras()
    {
        // 2026-12-01 03:00 UTC = 2026-11-30 21:00 en Honduras
        var (inicio, fin) = MesHonduras.RangoUtc(Utc(2026, 12, 1, 3));

        inicio.Should().Be(Utc(2026, 11, 1, 6));
        fin.Should().Be(Utc(2026, 12, 1, 6));
        MesHonduras.Etiqueta(Utc(2026, 12, 1, 3)).Should().Be("2026-11");
    }

    [Fact]
    public void RangoUtc_Primero0600Utc_YaEsElMesNuevo()
    {
        var (inicio, fin) = MesHonduras.RangoUtc(Utc(2026, 12, 1, 6));

        inicio.Should().Be(Utc(2026, 12, 1, 6));
        fin.Should().Be(Utc(2027, 1, 1, 6));
        inicio.Offset.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public void RangoUtc_FinDeDiciembre_CruzaElAnio()
    {
        // 2027-01-01 05:59 UTC = 2026-12-31 23:59 en Honduras
        var ahora = new DateTimeOffset(2027, 1, 1, 5, 59, 0, TimeSpan.Zero);

        MesHonduras.RangoUtc(ahora).Should().Be((Utc(2026, 12, 1, 6), Utc(2027, 1, 1, 6)));
        MesHonduras.Etiqueta(ahora).Should().Be("2026-12");
    }
}
