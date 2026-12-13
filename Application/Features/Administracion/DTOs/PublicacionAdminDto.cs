namespace Application.Features.Administracion.DTOs;

public record PublicacionAdminDto(
    Guid Id,
    string Titulo,
    Guid VendedorId,
    string Vendedor,
    string Estado,
    string Modalidad,
    decimal? Precio,
    string Ciudad,
    DateTimeOffset CreadoEn,
    DateTimeOffset? EliminadoEn);
