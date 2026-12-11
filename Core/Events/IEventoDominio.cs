namespace Core.Events;

/// <summary>
/// Marca un hecho del dominio que ya ocurrió y que otras partes del sistema pueden escuchar.
/// </summary>
public interface IEventoDominio
{
    DateTimeOffset OcurridoEn { get; }
}
