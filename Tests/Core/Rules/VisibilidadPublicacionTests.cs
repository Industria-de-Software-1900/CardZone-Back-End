using Core.Constants;
using Core.Rules;
using FluentAssertions;

namespace CardZone.Tests.Core.Rules;

/// <summary>HU-03.3 CA2: pausada u oculta solo la ve su dueño; el resto de estados es público.</summary>
public class VisibilidadPublicacionTests
{
    private static readonly Guid Dueno = Guid.Parse("10000000-0000-0000-0000-000000000001");
    private static readonly Guid Otro = Guid.Parse("10000000-0000-0000-0000-000000000002");

    public static TheoryData<string, string, bool> Casos()
    {
        var casos = new TheoryData<string, string, bool>();
        foreach (var estado in EstadosPublicacion.Todos)
        {
            var publica = estado is not (EstadosPublicacion.Pausada or EstadosPublicacion.Oculta);
            casos.Add(estado, "dueno", true);
            casos.Add(estado, "otro", publica);
            casos.Add(estado, "anonimo", publica);
        }
        return casos;
    }

    [Theory]
    [MemberData(nameof(Casos))]
    public void PuedeVer_SegunEstadoYQuienMira_DevuelveLoEsperado(string estado, string quien, bool esperado)
    {
        Guid? usuarioId = quien switch
        {
            "dueno" => Dueno,
            "otro" => Otro,
            _ => null
        };

        VisibilidadPublicacion.PuedeVer(estado, Dueno, usuarioId).Should().Be(esperado);
    }
}
