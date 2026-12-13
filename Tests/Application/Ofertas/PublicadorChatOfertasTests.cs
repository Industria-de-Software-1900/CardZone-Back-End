using Application.Common.Interfaces;
using Application.Features.Mensajes.DTOs;
using Application.Features.Mensajes.Interfaces;
using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Services;
using Core.Entities;
using FluentAssertions;
using Moq;

namespace CardZone.Tests.Application.Ofertas;

/// <summary>HU-07.2 + HU-07.1: el mensaje de sistema de la oferta se guarda en el chat y se emite con su ofertaId.</summary>
public class PublicadorChatOfertasTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Publicar_GuardaMensajeActualizaConversacionYEmiteConOfertaId()
    {
        var comprador = Guid.NewGuid();
        var vendedor = Guid.NewGuid();
        var conversacion = Conversacion.Crear(Guid.NewGuid(), comprador, vendedor, Ahora.AddDays(-1));
        var conversaciones = new Mock<IConversacionRepository>();
        conversaciones.Setup(c => c.ObtenerAsync(conversacion.Id, It.IsAny<CancellationToken>())).ReturnsAsync(conversacion);
        var mensajes = new Mock<IMensajeRepository>();
        var unitOfWork = new Mock<IUnitOfWork>();
        var difusor = new Mock<IDifusorMensajesChat>();
        var ofertaId = Guid.NewGuid();

        await new PublicadorChatOfertas(conversaciones.Object, mensajes.Object, unitOfWork.Object, difusor.Object)
            .PublicarAsync(new MensajeOfertaChat(conversacion.Id, comprador, ofertaId, "Ofreció L 750.00", Ahora));

        mensajes.Verify(m => m.Agregar(It.Is<Mensaje>(x => x.Texto == "Ofreció L 750.00" && x.AutorId == comprador)), Times.Once);
        unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        conversacion.UltimoMensajeEn.Should().Be(Ahora);
        difusor.Verify(d => d.DifundirAsync(
            It.Is<IReadOnlyList<Guid>>(u => u.Contains(comprador) && u.Contains(vendedor)),
            It.Is<MensajeDto>(dto => dto.OfertaId == ofertaId && dto.Texto == "Ofreció L 750.00"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Publicar_ConversacionInexistente_NoHaceNada()
    {
        var mensajes = new Mock<IMensajeRepository>();

        await new PublicadorChatOfertas(Mock.Of<IConversacionRepository>(), mensajes.Object, Mock.Of<IUnitOfWork>(),
                Mock.Of<IDifusorMensajesChat>())
            .PublicarAsync(new MensajeOfertaChat(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "x", Ahora));

        mensajes.Verify(m => m.Agregar(It.IsAny<Mensaje>()), Times.Never);
    }
}
