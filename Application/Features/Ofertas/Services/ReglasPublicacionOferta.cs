using Application.Features.Ofertas.DTOs;
using Core.Constants;
using Core.Exceptions;
using Core.Rules;
using FluentValidation;
using FluentValidation.Results;

namespace Application.Features.Ofertas.Services;

internal static class ReglasPublicacionOferta
{
    /// <summary>R1: solo publicaciones Activa, con precio y en modalidad Venta o VentaTrade. Devuelve el precio.</summary>
    public static decimal ValidarAbierta(PublicacionParaOferta publicacion)
    {
        var aceptaOfertas = !publicacion.Eliminada
            && publicacion.Estado == EstadosPublicacion.Activa
            && publicacion.Modalidad is ModalidadesPublicacion.Venta or ModalidadesPublicacion.VentaTrade
            && publicacion.Precio is > 0;

        if (!aceptaOfertas)
            throw new ConflictoEstadoException(NegociacionOferta.CodigoPublicacionNoActiva, "Este anuncio ya no acepta ofertas.");

        return publicacion.Precio!.Value;
    }

    /// <summary>R3, R4 y R7 se responden como 400 con errors.monto.</summary>
    public static void LanzarSiHayErrorDeMonto(string? error)
    {
        if (error is not null)
            throw new ValidationException([new ValidationFailure("Monto", error)]);
    }
}
