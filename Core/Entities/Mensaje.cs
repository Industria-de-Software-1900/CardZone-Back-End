using Core.Exceptions;

namespace Core.Entities;

/// <summary>Tabla mensaje (HU-07.1): texto o foto dentro de una conversación (el CHECK exige uno de los dos).</summary>
public class Mensaje
{
    public const int LongitudMaximaTextoColumna = 2000;
    public const int LongitudMaximaFotoUrl = 500;

    private Mensaje() { }

    public Guid Id { get; private set; }
    public Guid ConversacionId { get; private set; }
    public Guid AutorId { get; private set; }
    public string? Texto { get; private set; }
    public string? FotoUrl { get; private set; }
    /// <summary>HU-07.3: contiene palabras de riesgo (pago o contacto fuera de la app); se entrega igual, con aviso.</summary>
    public bool MarcadoRiesgo { get; private set; }
    public DateTimeOffset EnviadoEn { get; private set; }
    public DateTimeOffset? LeidoEn { get; private set; }

    public static Mensaje CrearTexto(Guid conversacionId, Guid autorId, string texto, DateTimeOffset ahora)
    {
        var limpio = texto?.Trim() ?? string.Empty;
        if (limpio.Length == 0)
            throw new DomainException("Escribe un mensaje.");
        if (limpio.Length > LongitudMaximaTextoColumna)
            throw new DomainException($"El mensaje no puede superar {LongitudMaximaTextoColumna} caracteres.");

        return Nuevo(conversacionId, autorId, limpio, null, ahora);
    }

    public static Mensaje CrearFoto(Guid conversacionId, Guid autorId, string fotoUrl, DateTimeOffset ahora)
    {
        if (string.IsNullOrWhiteSpace(fotoUrl))
            throw new DomainException("La foto del mensaje es obligatoria.");

        return Nuevo(conversacionId, autorId, null, fotoUrl, ahora);
    }

    public void MarcarRiesgo() => MarcadoRiesgo = true;

    private static Mensaje Nuevo(Guid conversacionId, Guid autorId, string? texto, string? fotoUrl, DateTimeOffset ahora) => new()
    {
        Id = Guid.NewGuid(),
        ConversacionId = conversacionId,
        AutorId = autorId,
        Texto = texto,
        FotoUrl = fotoUrl,
        EnviadoEn = ahora
    };
}
