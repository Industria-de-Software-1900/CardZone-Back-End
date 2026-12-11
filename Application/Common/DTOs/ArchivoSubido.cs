namespace Application.Common.DTOs;

/// <summary>
/// Archivo recibido por HTTP, sin depender de IFormFile. El controller es dueño del stream.
/// </summary>
public record ArchivoSubido(Stream Contenido, string NombreArchivo, string ContentType, long TamanoBytes);
