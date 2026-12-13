namespace Application.Common.Interfaces;

/// <summary>Mensaje push: lo que muestra el teléfono y los datos que recibe la app al tocarlo.</summary>
public record MensajePush(string Titulo, string Texto, IReadOnlyDictionary<string, string> Datos);

/// <summary>Resultado de un envío: cuántos tokens lo recibieron y cuáles el proveedor dio por inválidos.</summary>
public record ResultadoPush(int Enviados, IReadOnlyList<string> TokensInvalidos)
{
    public static readonly ResultadoPush Vacio = new(0, []);
}

public interface IServicioPush
{
    /// <summary>
    /// Envía el mensaje a los tokens. No lanza por fallos del proveedor (se registran): quien notifica no debe
    /// fallar porque Firebase esté caído. Los tokens que el proveedor rechaza como inválidos vuelven en el resultado
    /// para que se borren.
    /// </summary>
    Task<ResultadoPush> EnviarAsync(
        MensajePush mensaje,
        IReadOnlyCollection<string> tokens,
        CancellationToken cancellationToken = default);
}
