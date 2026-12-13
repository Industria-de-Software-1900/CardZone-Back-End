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

    public const string CodigoNoDisponible = "PUBLICACION_NO_DISPONIBLE";
    public const string CodigoSoloIntercambio = "SOLO_INTERCAMBIO";
    public const string CodigoMetodoNoAceptado = "METODO_PAGO_NO_ACEPTADO";
    public const string CodigoEntregaNoAceptada = "ENTREGA_NO_ACEPTADA";

    /// <summary>
    /// HU-05.1: Activa → EnNegociacion al crear un pedido. Sale de la búsqueda y nadie más puede comprarla.
    /// </summary>
    public void ReservarParaCompra(Guid compradorId, string metodoPago, string tipoEntrega, DateTimeOffset ahora)
    {
        if (PerteneceA(compradorId))
            throw new DomainException("No puedes comprar tu propio anuncio.");

        if (EstaEliminada() || Estado != EstadosPublicacion.Activa)
        {
            throw new ConflictoEstadoException(
                CodigoNoDisponible,
                "Este anuncio ya no está disponible; puede que otra persona lo haya comprado.");
        }

        if (Modalidad == ModalidadesPublicacion.Trade || Precio is null)
            throw new ReglaNegocioException(CodigoSoloIntercambio, "Este anuncio es solo para intercambio; no se puede comprar.");

        if (!MetodosPago.Contains(metodoPago))
            throw new ReglaNegocioException(CodigoMetodoNoAceptado, $"El vendedor no acepta el pago por {metodoPago}.");

        if (!TipoEntrega.Contains(tipoEntrega))
            throw new ReglaNegocioException(CodigoEntregaNoAceptada, $"El vendedor no ofrece la entrega {tipoEntrega}.");

        Estado = EstadosPublicacion.EnNegociacion;
        ActualizadoEn = ahora;
    }

    /// <summary>HU-05.2: el pedido se completó; la publicación queda Vendida.</summary>
    public void MarcarVendida(DateTimeOffset ahora)
    {
        Estado = EstadosPublicacion.Vendida;
        ActualizadoEn = ahora;
    }

    /// <summary>HU-05.2: el pedido se canceló; si seguía reservada, vuelve a estar a la venta.</summary>
    public void LiberarReserva(DateTimeOffset ahora)
    {
        if (Estado != EstadosPublicacion.EnNegociacion)
            return;

        Estado = EstadosPublicacion.Activa;
        ActualizadoEn = ahora;
    }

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
