using Application.Common.Interfaces;
using Core.Events;
using FluentAssertions;
using Infrastructure.Eventos;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace CardZone.Tests.Infrastructure.Eventos;

/// <summary>HU-14.1: el publicador ejecuta todos los manejadores registrados y aísla los que fallan.</summary>
public class PublicadorEventosTests
{
    private static readonly PagoConfirmado Evento =
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new DateTimeOffset(2026, 12, 12, 15, 0, 0, TimeSpan.Zero));

    private readonly List<string> _ejecutados = [];

    private static PublicadorEventos Publicador(params IManejadorEvento<PagoConfirmado>[] manejadores)
    {
        var services = new ServiceCollection();
        foreach (var manejador in manejadores)
            services.AddSingleton(manejador);
        return new PublicadorEventos(services.BuildServiceProvider(), NullLogger<PublicadorEventos>.Instance);
    }

    [Fact]
    public async Task Publicar_VariosManejadores_LosEjecutaTodosEnOrden()
    {
        // Arrange
        var publicador = Publicador(new Manejador("a", _ejecutados), new Manejador("b", _ejecutados));

        // Act
        await publicador.PublicarAsync(Evento);

        // Assert
        _ejecutados.Should().Equal("a", "b");
    }

    [Fact]
    public async Task Publicar_UnManejadorFalla_LosDemasSeEjecutanYNoPropaga()
    {
        // Arrange
        var publicador = Publicador(new Manejador("a", _ejecutados, fallar: true), new Manejador("b", _ejecutados));

        // Act
        var act = () => publicador.PublicarAsync(Evento);

        // Assert
        await act.Should().NotThrowAsync();
        _ejecutados.Should().Equal("a", "b");
    }

    [Fact]
    public async Task Publicar_SinManejadores_NoHaceNada()
    {
        // Act
        var act = () => Publicador().PublicarAsync(Evento);

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Publicar_Cancelado_PropagaLaCancelacion()
    {
        // Arrange
        var publicador = Publicador(new Manejador("a", _ejecutados, cancelar: true));

        // Act
        var act = () => publicador.PublicarAsync(Evento);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    private sealed class Manejador(string nombre, List<string> ejecutados, bool fallar = false, bool cancelar = false)
        : IManejadorEvento<PagoConfirmado>
    {
        public Task ManejarAsync(PagoConfirmado evento, CancellationToken cancellationToken = default)
        {
            ejecutados.Add(nombre);
            if (cancelar) throw new OperationCanceledException();
            if (fallar) throw new InvalidOperationException("falla simulada");
            return Task.CompletedTask;
        }
    }
}
