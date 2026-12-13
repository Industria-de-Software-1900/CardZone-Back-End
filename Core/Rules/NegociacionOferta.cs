using System.Globalization;
using Core.Constants;
using Core.Entities;
using Core.Exceptions;

namespace Core.Rules;

/// <summary>
/// HU-07.2: una negociación es la cadena de ofertas desde la primera del comprador hasta la última
/// contraoferta. Aplica las reglas del contrato de ofertas: turnos, montos permitidos y vencimiento a las 48 h.
/// </summary>
public sealed class NegociacionOferta
{
    public const string CodigoOfertaActivaExistente = "OfertaActivaExistente";
    public const string CodigoNoEsSuTurno = "NoEsSuTurno";
    public const string CodigoOfertaResuelta = "OfertaResuelta";
    public const string CodigoOfertaVencida = "OfertaVencida";
    public const string CodigoPublicacionNoActiva = "PublicacionNoActiva";

    /// <summary>La oferta mínima es el 50 % del precio publicado.</summary>
    public const decimal FraccionMinima = 0.5m;

    public NegociacionOferta(Conversacion conversacion, IReadOnlyList<Oferta> rondas, decimal precioPublicado)
    {
        if (rondas.Count == 0)
            throw new ArgumentException("Una negociación tiene al menos una oferta.", nameof(rondas));

        Conversacion = conversacion;
        Rondas = rondas;
        PrecioPublicado = precioPublicado;
    }

    public Conversacion Conversacion { get; }

    /// <summary>De la primera oferta a la última.</summary>
    public IReadOnlyList<Oferta> Rondas { get; }

    public decimal PrecioPublicado { get; }

    public Oferta Actual => Rondas[^1];

    public Oferta Primera => Rondas[0];

    public bool EstaAbierta(DateTimeOffset ahora) => Actual.EstaPendiente && !Actual.EstaVencida(ahora);

    /// <summary>
    /// Estado que ve la app: Pendiente (responde el vendedor), Contraofertada (responde el comprador),
    /// Aceptada, Rechazada o Vencida (también si venció y aún no se marcó).
    /// </summary>
    public string EstadoVisible(DateTimeOffset ahora)
    {
        if (!Actual.EstaPendiente)
            return Actual.Estado;
        if (Actual.EstaVencida(ahora))
            return EstadosOferta.Vencida;
        return Actual.AutorId == Conversacion.CompradorId ? EstadosOferta.Pendiente : EstadosOferta.Contraofertada;
    }

    public DateTimeOffset? VenceEn(DateTimeOffset ahora) => EstaAbierta(ahora) ? Actual.VenceEn : null;

    /// <summary>
    /// Solo responde quien recibió el último monto, mientras la oferta siga abierta.
    /// No valida el vencimiento: el caso de uso lo marca primero (ver <see cref="Actual"/>.EstaVencida).
    /// </summary>
    public void ValidarRespuesta(Guid usuarioId)
    {
        if (!Conversacion.EsParticipante(usuarioId))
            throw new ForbiddenException("Solo el comprador y el vendedor pueden responder esta oferta.");

        if (Actual.Estado == EstadosOferta.Vencida)
            throw new ConflictoEstadoException(CodigoOfertaVencida, "Esta oferta venció sin respuesta.");

        if (!Actual.EstaPendiente)
            throw new ConflictoEstadoException(CodigoOfertaResuelta, "Esta oferta ya fue respondida.");

        if (Actual.AutorId == usuarioId)
            throw new ConflictoEstadoException(CodigoNoEsSuTurno, "Esta oferta espera la respuesta de la otra parte.");
    }

    public static decimal MontoMinimo(decimal precioPublicado) =>
        Math.Ceiling(precioPublicado * FraccionMinima * 100m) / 100m;

    /// <summary>R3 y R4: 50 % del precio ≤ monto &lt; precio. Null si es válido.</summary>
    public static string? ErrorMontoInicial(decimal monto, decimal precioPublicado)
    {
        if (monto <= 0)
            return "El monto debe ser mayor que cero.";
        if (monto >= precioPublicado)
            return $"La oferta debe ser menor que el precio publicado (L {Lempiras(precioPublicado)}).";
        var minimo = MontoMinimo(precioPublicado);
        return monto < minimo ? $"La oferta mínima es L {Lempiras(minimo)}." : null;
    }

    /// <summary>
    /// R7: la contraoferta queda estrictamente entre el último monto del comprador y el último del vendedor
    /// (al inicio, el precio publicado). También cumple R3 y R4. Null si es válida.
    /// </summary>
    public string? ErrorContraoferta(decimal monto)
    {
        var error = ErrorMontoInicial(monto, PrecioPublicado);
        if (error is not null)
            return error;

        var ultimoComprador = UltimoMontoDe(Conversacion.CompradorId) ?? 0m;
        var ultimoVendedor = UltimoMontoDe(Conversacion.VendedorId) ?? PrecioPublicado;
        var (bajo, alto) = ultimoComprador < ultimoVendedor ? (ultimoComprador, ultimoVendedor) : (ultimoVendedor, ultimoComprador);

        return monto > bajo && monto < alto
            ? null
            : $"La contraoferta debe quedar entre L {Lempiras(bajo)} y L {Lempiras(alto)}.";
    }

    private static string Lempiras(decimal monto) => monto.ToString("N2", CultureInfo.InvariantCulture);

    private decimal? UltimoMontoDe(Guid autorId) =>
        Rondas.LastOrDefault(r => r.AutorId == autorId)?.Monto;

    /// <summary>Arma las negociaciones de una conversación siguiendo oferta_padre_id, de la más antigua a la más reciente.</summary>
    public static IReadOnlyList<NegociacionOferta> Agrupar(
        Conversacion conversacion, IEnumerable<Oferta> ofertas, decimal precioPublicado)
    {
        var lista = ofertas.ToList();
        var hijas = lista.Where(o => o.OfertaPadreId is not null).ToDictionary(o => o.OfertaPadreId!.Value);

        return lista
            .Where(o => o.OfertaPadreId is null)
            .OrderBy(o => o.CreadaEn)
            .Select(raiz =>
            {
                var cadena = new List<Oferta> { raiz };
                while (hijas.TryGetValue(cadena[^1].Id, out var hija))
                    cadena.Add(hija);
                return new NegociacionOferta(conversacion, cadena, precioPublicado);
            })
            .ToList();
    }
}
