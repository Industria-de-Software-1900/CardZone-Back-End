using Core.Enums;

namespace Core.Entities;

public class GuiaCondicion
{
    public TipoCondicion Tipo { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string? FotoUrl { get; set; }
    public short Orden { get; set; }
}
