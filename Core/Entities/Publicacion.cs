using System;

namespace Core.Entities;

public class Publicacion
{
    public Guid Id { get; set; }
    public Guid VendedorId { get; set; }
    public short CategoriaId { get; set; }
    public string TipoCondicion { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string CondicionDeclarada { get; set; } = string.Empty;
    public string? CondicionVerificada { get; set; }
    public decimal? Precio { get; set; }
    public string Modalidad { get; set; } = string.Empty;
    public string[] MetodosPago { get; set; } = [];
    public string[] TipoEntrega { get; set; } = [];
    public decimal CostoEnvio { get; set; }
    public string Ciudad { get; set; } = string.Empty;
    public string Estado { get; set; } = "Activa";
    public int Vistas { get; set; }
    public DateTimeOffset CreadoEn { get; set; }
    public DateTimeOffset ActualizadoEn { get; set; }
    public DateTimeOffset? EliminadoEn { get; set; }

    public ICollection<FotoPublicacion> Fotos { get; set; } = new List<FotoPublicacion>();
    public DetalleTcg? DetalleTcg { get; set; }
    public DetalleVideojuego? DetalleVideojuego { get; set; }
}
