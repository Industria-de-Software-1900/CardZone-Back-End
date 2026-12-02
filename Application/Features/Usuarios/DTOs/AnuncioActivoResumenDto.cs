namespace Application.Features.Usuarios.DTOs;

public record  AnuncioActivoResumenDto(
    Guid Id,
    string Titulo,
    decimal? Precio,
    string Modalidad,
    string CondicionDeclarada,
    string? CondicionVerificada,
    string Ciudad,
    string? FotoPortadaUrl,
    DateTimeOffset CreadoEn
);
