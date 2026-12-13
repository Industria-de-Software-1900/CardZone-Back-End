using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Interfaces;
using Core.Constants;
using Core.Entities;
using Core.Events;
using Core.Rules;
using FluentValidation;
using FluentValidation.Results;

namespace Application.Features.Ofertas.Services;

/// <summary>HU-07.2: acepta el último monto (R6). Aceptar dos veces devuelve la misma oferta sin cambios (R12).</summary>
public class AceptarOferta : IAceptarOferta
{
    private readonly IGestorNegociacion _gestor;

    public AceptarOferta(IGestorNegociacion gestor)
    {
        _gestor = gestor;
    }

    public Task<OfertaDto> EjecutarAsync(Guid ofertaId, CancellationToken cancellationToken = default) =>
        _gestor.ResponderAsync(ofertaId, Aceptar, cancellationToken);

    private static ResultadoAccionOferta Aceptar(ContextoAccionOferta c)
    {
        if (c.Negociacion.Ultima.Estado == EstadosOferta.Aceptada)
            return ResultadoAccionOferta.SinCambios;

        c.Negociacion.ValidarTurno(c.UsuarioId);
        GestorNegociacion.ValidarPublicacionNegociable(c.Publicacion);

        var monto = c.Negociacion.Ultima.Monto;
        c.Negociacion.Ultima.Aceptar(c.Ahora);
        return new ResultadoAccionOferta(
            $"Aceptó la oferta de {MontosOferta.Lempiras(monto)}", null, OfertaActualizada.Aceptada, monto);
    }
}

/// <summary>HU-07.2: rechaza el último monto (R6, R9).</summary>
public class RechazarOferta : IRechazarOferta
{
    private readonly IGestorNegociacion _gestor;

    public RechazarOferta(IGestorNegociacion gestor)
    {
        _gestor = gestor;
    }

    public Task<OfertaDto> EjecutarAsync(Guid ofertaId, CancellationToken cancellationToken = default) =>
        _gestor.ResponderAsync(ofertaId, Rechazar, cancellationToken);

    private static ResultadoAccionOferta Rechazar(ContextoAccionOferta c)
    {
        c.Negociacion.ValidarTurno(c.UsuarioId);

        var monto = c.Negociacion.Ultima.Monto;
        c.Negociacion.Ultima.Rechazar(c.Ahora);
        return new ResultadoAccionOferta("Rechazó la oferta", null, OfertaActualizada.Rechazada, monto);
    }
}

/// <summary>
/// HU-07.2: propone otro monto (R6, R7): estrictamente entre el último del comprador y el último del vendedor
/// (al inicio, el precio publicado), y cumpliendo R3 y R4. La ronda anterior queda Contraofertada.
/// </summary>
public class ContraofertarOferta : IContraofertarOferta
{
    private readonly IGestorNegociacion _gestor;
    private readonly IValidator<ContraofertarRequest> _validator;

    public ContraofertarOferta(IGestorNegociacion gestor, IValidator<ContraofertarRequest> validator)
    {
        _gestor = gestor;
        _validator = validator;
    }

    public async Task<OfertaDto> EjecutarAsync(
        Guid ofertaId,
        ContraofertarRequest request,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);
        return await _gestor.ResponderAsync(ofertaId, c => Contraofertar(c, request.Monto), cancellationToken);
    }

    private static ResultadoAccionOferta Contraofertar(ContextoAccionOferta c, decimal monto)
    {
        c.Negociacion.ValidarTurno(c.UsuarioId);
        GestorNegociacion.ValidarPublicacionNegociable(c.Publicacion);

        var precio = c.Publicacion.Precio!.Value;
        var ultimoComprador = c.Negociacion.UltimoMontoDe(c.Negociacion.CompradorId) ?? 0m;
        var ultimoVendedor = c.Negociacion.UltimoMontoDe(c.Negociacion.VendedorId) ?? precio;

        var error = MontosOferta.ValidarContraoferta(monto, precio, ultimoComprador, ultimoVendedor);
        if (error is not null)
            throw ErrorMonto(error);

        var anterior = c.Negociacion.Ultima;
        anterior.MarcarContraofertada(c.Ahora);
        var nueva = Oferta.Crear(c.Conversacion.Id, c.UsuarioId, monto, anterior.Id, c.Ahora);

        return new ResultadoAccionOferta(
            $"Contraofertó {MontosOferta.Lempiras(monto)}", nueva, OfertaActualizada.Contraofertada, monto);
    }

    /// <summary>400 con errors.monto, como pide el contrato.</summary>
    public static ValidationException ErrorMonto(string mensaje) =>
        new([new ValidationFailure(nameof(ContraofertarRequest.Monto), mensaje)]);
}
