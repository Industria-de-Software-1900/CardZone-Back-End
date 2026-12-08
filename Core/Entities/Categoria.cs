using Core.Enums;

namespace Core.Entities;

public class Categoria
{
    public short Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public TipoCategoria Tipo { get; set; }
    public short Orden { get; set; }
}
