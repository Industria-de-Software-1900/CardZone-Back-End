namespace Application.Features.Catalogos.DTOs;

public record CondicionDto(string Tipo, string Codigo, string Nombre, string Descripcion, string? FotoUrl, short Orden);
