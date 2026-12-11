using System.Text.Json;
using Application.Common.Interfaces;
using Application.Features.Administracion.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Entities;

namespace Infrastructure.Auditoria;

/// <summary>HU-15.1: agrega la fila de accion_admin al contexto; el caso de uso la guarda junto con el cambio.</summary>
public class RegistroAuditoriaAdmin : IRegistroAuditoriaAdmin
{
    private static readonly JsonSerializerOptions OpcionesJson = new(JsonSerializerDefaults.Web);

    private readonly AppDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly TimeProvider _timeProvider;

    public RegistroAuditoriaAdmin(AppDbContext dbContext, ICurrentUserService currentUser, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public void Registrar(string accion, string entidad, string entidadId, object? antes, object? despues)
    {
        _dbContext.AccionesAdmin.Add(new AccionAdmin(
            _currentUser.ObtenerUsuarioIdObligatorio(),
            accion,
            entidad,
            entidadId,
            ComoJson(antes),
            ComoJson(despues),
            _currentUser.DireccionIp,
            _timeProvider.GetUtcNow()));
    }

    private static string? ComoJson(object? valor) =>
        valor is null ? null : JsonSerializer.Serialize(valor, valor.GetType(), OpcionesJson);
}
