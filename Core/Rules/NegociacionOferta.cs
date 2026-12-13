using Core.Constants;
using Core.Entities;
using Core.Exceptions;

namespace Core.Rules;

/// <summary>
/// HU-07.2: una negociación es la cadena de rondas (filas de oferta) que empieza en una fila sin padre.
/// Su estado visible, el turno y el vencimiento (48 h por ronda) salen de la última ronda.
/// </summary>
public sealed class NegociacionOferta
{
    public const int HorasParaResponder = 48;
    public static readonly TimeSpan PlazoRespuesta = TimeSpan.FromHours(HorasParaResponder);

    private NegociacionOferta(IReadOnlyList<Oferta> rondas, Guid compradorId, Guid vendedorId)
    {
        Rondas = rondas;
        CompradorId = compradorId;
        VendedorId = vendedorId;
    }

    public IReadOnlyList<Oferta> Rondas { get; }
    public Guid CompradorId { get; }
    public Guid VendedorId { get; }

    /// <summary>Identificador estable de la negociación: la primera ronda.</summary>
    public Oferta Raiz => Rondas[0];
    public Oferta Ultima => Rondas[^1];
    public DateTimeOffset VenceEn => Ultima.CreadaEn + PlazoRespuesta;

    public bool Contiene(Guid ofertaId) => Rondas.Any(r => r.Id == ofertaId);

    public bool EstaVencida(DateTimeOffset ahora) =>
        Ultima.Estado == EstadosOferta.Pendiente && ahora >= VenceEn;

    public bool EstaAbierta(DateTimeOffset ahora) =>
        Ultima.Estado == EstadosOferta.Pendiente && !EstaVencida(ahora);

    /// <summary>Estado del contrato: Pendiente (responde el vendedor), Contraofertada (responde el comprador) o el final.</summary>
    public string EstadoVisible(DateTimeOffset ahora)
    {
        if (EstaVencida(ahora))
            return EstadosOferta.Vencida;

        if (Ultima.Estado != EstadosOferta.Pendiente)
            return Ultima.Estado;

        return Ultima.AutorId == CompradorId ? EstadosOferta.Pendiente : EstadosOferta.Contraofertada;
    }

    public decimal? UltimoMontoDe(Guid usuarioId) =>
        Rondas.LastOrDefault(r => r.AutorId == usuarioId)?.Monto;

    /// <summary>
    /// R6 y R9: solo responde quien recibió el último monto y solo si la negociación sigue abierta.
    /// El vencimiento lo maneja el llamador (hay que guardarlo antes de rechazar la acción).
    /// </summary>
    public void ValidarTurno(Guid usuarioId)
    {
        if (Ultima.Estado == EstadosOferta.Vencida)
            throw Conflicto(CodigosOferta.OfertaVencida, "La oferta venció sin respuesta.");

        if (Ultima.Estado != EstadosOferta.Pendiente)
            throw Conflicto(CodigosOferta.OfertaResuelta, "Esta oferta ya fue resuelta.");

        if (Ultima.AutorId == usuarioId)
            throw Conflicto(CodigosOferta.NoEsSuTurno, "Debe esperar la respuesta de la otra parte.");
    }

    /// <summary>Arma las negociaciones de una conversación, de la más antigua a la más reciente.</summary>
    public static IReadOnlyList<NegociacionOferta> Armar(IEnumerable<Oferta> filas, Guid compradorId, Guid vendedorId)
    {
        var lista = filas.ToList();
        var hijas = lista
            .Where(o => o.OfertaPadreId is not null)
            .GroupBy(o => o.OfertaPadreId!.Value)
            .ToDictionary(g => g.Key, g => g.OrderBy(o => o.CreadaEn).First());

        return lista
            .Where(o => o.OfertaPadreId is null)
            .OrderBy(o => o.CreadaEn)
            .ThenBy(o => o.Id)
            .Select(raiz =>
            {
                var rondas = new List<Oferta> { raiz };
                while (hijas.TryGetValue(rondas[^1].Id, out var hija) && rondas.Count <= lista.Count)
                    rondas.Add(hija);
                return new NegociacionOferta(rondas, compradorId, vendedorId);
            })
            .ToList();
    }

    public static ConflictoEstadoException Conflicto(string codigo, string mensaje) => new(codigo, mensaje);
}
