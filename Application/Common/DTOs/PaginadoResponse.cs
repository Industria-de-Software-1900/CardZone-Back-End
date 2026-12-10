namespace Application.Common.DTOs;

public record PaginadoResponse<T>(
    IReadOnlyList<T> Items,
    int Pagina,
    int TamanoPagina,
    int Total);
