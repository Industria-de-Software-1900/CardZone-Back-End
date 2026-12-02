using Application.Features.Verificacion.DTOs;
using Application.Features.Verificacion.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Entities;
using Core.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class VerificacionContactoRepository : IVerificacionContactoRepository
{
    private readonly AppDbContext _dbContext;

    public VerificacionContactoRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<EstadoContactoUsuario?> ObtenerEstadoContactoAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == usuarioId)
            .Select(u => new EstadoContactoUsuario(
                u.Id,
                u.Email!,
                u.CorreoVerificado,
                u.PhoneNumber,
                u.TelefonoVerificado))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<(bool Exitoso, string? Error)> ActualizarTelefonoPendienteAsync(
        Guid usuarioId,
        string telefonoNormalizado,
        CancellationToken cancellationToken = default)
    {
        var enUso = await _dbContext.Users
            .AnyAsync(u => u.Id != usuarioId && u.PhoneNumber == telefonoNormalizado, cancellationToken);

        if (enUso)
        {
            return (false, "Este número de teléfono ya está asociado a otra cuenta.");
        }

        var usuario = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == usuarioId, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.");

        usuario.PhoneNumber = telefonoNormalizado;
        usuario.PhoneNumberConfirmed = false;
        usuario.TelefonoVerificado = false;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return (true, null);
    }

    public async Task<CodigoVerificacion?> ObtenerUltimoCodigoAsync(
        Guid usuarioId,
        string canalCanonico,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.CodigosVerificacion
            .Where(c => c.UsuarioId == usuarioId && c.Canal == canalCanonico)
            .OrderByDescending(c => c.CreadoEn)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task GuardarNuevoCodigoAsync(
        CodigoVerificacion nuevoCodigo,
        DateTimeOffset ahora,
        CancellationToken cancellationToken = default)
    {
        // Invalida códigos previos sin usar del mismo canal
        var previosActivos = await _dbContext.CodigosVerificacion
            .Where(c => c.UsuarioId == nuevoCodigo.UsuarioId
                     && c.Canal == nuevoCodigo.Canal
                     && c.UsadoEn == null)
            .ToListAsync(cancellationToken);

        foreach (var previo in previosActivos)
        {
            previo.Invalidar(ahora);
        }

        _dbContext.CodigosVerificacion.Add(nuevoCodigo);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task IncrementarIntentoFallidoAsync(
        CodigoVerificacion codigo,
        CancellationToken cancellationToken = default)
    {
        if (codigo.Intentos < 5)
        {
            codigo.RegistrarIntentoFallido();
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task ConfirmarCanalAsync(
        CodigoVerificacion codigo,
        DateTimeOffset ahora,
        CancellationToken cancellationToken = default)
    {
        var usuario = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == codigo.UsuarioId, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.");

        codigo.MarcarComoUsado(ahora);

        if (codigo.Canal == "Correo")
        {
            usuario.CorreoVerificado = true;
            usuario.EmailConfirmed = true;
        }
        else if (codigo.Canal == "Telefono")
        {
            usuario.TelefonoVerificado = true;
            usuario.PhoneNumberConfirmed = true;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}