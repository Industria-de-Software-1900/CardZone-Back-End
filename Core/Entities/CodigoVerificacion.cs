using System;
using Core.Enums;

namespace Core.Entities;

public class CodigoVerificacion : BaseEntity
{
    public Guid UsuarioId{get ; private set;}
    public CanalVerificacion Canal {get; private set;} // Observacion: public string Canal { get; set; } = string.Empty; // "Correo" | "Telefono"
    public string CodigoHash {get; private set;} = string.Empty;
    public short Intentos {get; private set;}
    public DateTimeOffset CreadoEn {get; private set;}
    public DateTimeOffset ExpiraEn {get; private set;}
    public DateTimeOffset UsadoEn {get; private set;}

    private CodigoVerificacion(){}


    public static CodigoVerificacion CrearParaCorreo(Guid usuarioId, string codigoHash, TimeSpan vigencia)
    {
        var ahora = DateTimeOffset.UtcNow;
        return new CodigoVerificacion
        {
            UsuarioId = usuarioId,
            Canal = CanalVerificacion.Correo,
            CodigoHash = codigoHash,
            Intentos = 0,
            CreadoEn = ahora,
            ExpiraEn = ahora.Add(vigencia)
            
        };
    }

        
    

}
