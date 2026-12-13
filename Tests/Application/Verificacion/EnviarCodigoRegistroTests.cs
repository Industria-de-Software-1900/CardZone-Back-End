using Application.Common.Interfaces;
using Application.Features.Verificacion.Interfaces;
using Application.Features.Verificacion.Services;
using Core.Entities;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Application.Verificacion;

/// <summary>HU-01.1: el código del registro se envía por correo, vence en 10 min y se confirma con el mismo hasher.</summary>
public class EnviarCodigoRegistroTests
{
    private static readonly Guid UsuarioId = Guid.Parse("a0000000-0000-0000-0000-000000000009");
    private const string Correo = "duelista@cardzone.hn";
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);

    private readonly Mock<IVerificacionContactoRepository> _repository = new();
    private readonly Mock<IServicioCorreo> _correo = new();
    private readonly IHasherCodigoVerificacion _hasher = new HasherCodigoVerificacion();
    private CodigoVerificacion? _guardado;
    private string? _cuerpoEnviado;

    public EnviarCodigoRegistroTests()
    {
        _repository.Setup(r => r.GuardarNuevoCodigoAsync(It.IsAny<CodigoVerificacion>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .Callback<CodigoVerificacion, DateTimeOffset, CancellationToken>((c, _, _) => _guardado = c)
            .Returns(Task.CompletedTask);
        _correo.Setup(c => c.EnviarCorreoAsync(Correo, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, string, string, CancellationToken>((_, _, cuerpo, _) => _cuerpoEnviado = cuerpo)
            .Returns(Task.CompletedTask);
    }

    private EnviarCodigoRegistro Servicio() => new(
        _repository.Object,
        _hasher,
        [new EstrategiaEnvioCorreo(_correo.Object), new EstrategiaEnvioTelefono(Mock.Of<IServicioSms>())],
        new FakeTimeProvider(Ahora),
        NullLogger<EnviarCodigoRegistro>.Instance);

    [Fact]
    public async Task GenerarYEnviar_GuardaCodigoDeCorreoQueVenceEn10Minutos()
    {
        await Servicio().GenerarYEnviarCodigoCorreoAsync(UsuarioId, Correo);

        _guardado.Should().NotBeNull();
        _guardado!.UsuarioId.Should().Be(UsuarioId);
        _guardado.Canal.Should().Be("Correo");
        _guardado.CreadoEn.Should().Be(Ahora);
        _guardado.ExpiraEn.Should().Be(Ahora.AddMinutes(10));
    }

    [Fact]
    public async Task GenerarYEnviar_EnviaElCodigoPorCorreoYEseCodigoSeConfirmaConElHasher()
    {
        await Servicio().GenerarYEnviarCodigoCorreoAsync(UsuarioId, Correo);

        _correo.Verify(c => c.EnviarCorreoAsync(Correo, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        var codigo = System.Text.RegularExpressions.Regex.Match(_cuerpoEnviado!, @"<strong>(\d{6})</strong>").Groups[1].Value;
        codigo.Should().HaveLength(6);
        _hasher.Verificar(codigo, _guardado!.CodigoHash).Should().BeTrue();
    }

    [Fact]
    public async Task GenerarYEnviar_FallaElCorreo_NoRompeElRegistroYElCodigoQuedaGuardado()
    {
        _correo.Setup(c => c.EnviarCorreoAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("SMTP caído"));

        var accion = () => Servicio().GenerarYEnviarCodigoCorreoAsync(UsuarioId, Correo);

        await accion.Should().NotThrowAsync();
        _guardado.Should().NotBeNull();
    }
}
