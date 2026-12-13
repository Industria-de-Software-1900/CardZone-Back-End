using Core.Constants;
using Core.Enums;
using Core.Exceptions;
using Core.Rules;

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
    public string Estado { get; set; } = EstadosPublicacion.Activa;
    public int Vistas { get; set; }
    public DateTimeOffset CreadoEn { get; set; }
    public DateTimeOffset ActualizadoEn { get; set; }
    public DateTimeOffset? EliminadoEn { get; set; }

    public ICollection<FotoPublicacion> Fotos { get; set; } = new List<FotoPublicacion>();
    public DetalleTcg? DetalleTcg { get; set; }
    public DetalleVideojuego? DetalleVideojuego { get; set; }

    public bool PerteneceA(Guid usuarioId) => VendedorId == usuarioId;

    public bool EstaEliminada() => EliminadoEn is not null;

    /// <summary>
    /// Activa → Pausada.
    /// </summary>
    public void Pausar(DateTimeOffset ahora)
    {
        if (Estado != EstadosPublicacion.Activa)
            throw TransicionInvalida("pausar", "activa");

        Estado = EstadosPublicacion.Pausada;
        ActualizadoEn = ahora;
    }

    /// <summary>
    /// Pausada → Activa, respetando el límite del plan (HU-02.5).
    /// </summary>
    public void Reactivar(DateTimeOffset ahora, PlanUsuario plan, int activasDelVendedor)
    {
        if (Estado != EstadosPublicacion.Pausada)
            throw TransicionInvalida("reactivar", "pausada");

        LimitePublicaciones.ValidarNuevaActiva(plan, activasDelVendedor);

        Estado = EstadosPublicacion.Activa;
        ActualizadoEn = ahora;
    }

    /// <summary>
    /// Una publicación vendida ya no se puede editar.
    /// </summary>
    public void ValidarEditable()
    {
        if (Estado == EstadosPublicacion.Vendida)
        {
            throw new ConflictoEstadoException(
                ConflictoEstadoException.EstadoInvalido,
                "No se puede editar una publicación vendida.");
        }
    }

    /// <summary>
    /// HU-04.2: un verificador confirmó el artículo como auténtico y le asignó su condición.
    /// </summary>
    public void AsignarCondicionVerificada(string codigoCondicion, DateTimeOffset ahora)
    {
        CondicionVerificada = codigoCondicion;
        ActualizadoEn = ahora;
    }

    /// <summary>
    /// Borrado lógico.
    /// </summary>
    public void Eliminar(DateTimeOffset ahora)
    {
        if (EstaEliminada())
        {
            throw new ConflictoEstadoException(
                ConflictoEstadoException.EstadoInvalido,
                "La publicación ya fue eliminada.");
        }

        EliminadoEn = ahora;
        ActualizadoEn = ahora;
    }

    private ConflictoEstadoException TransicionInvalida(string accion, string estadoRequerido) =>
        new(ConflictoEstadoException.EstadoInvalido,
            $"Solo se puede {accion} una publicación {estadoRequerido}; su estado actual es {Estado}.");
}
