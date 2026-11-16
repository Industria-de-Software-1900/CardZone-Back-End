using System;
using Core.Enums;

namespace Core.Entities;

public class CodigoVerificacion : BaseEntity
{
    public Guid UsuarioId{get ; private set;}
    public CanalVerificacion Canal {get; private set;}
    public string CodigoHash {get; private set;} = string.Empty;
    public short Intentos {get; private set;}
    public DateTimeOffset CreadoEn {get; private set;}
    public DateTimeOffset ExpiraEn {get; private set;}
    public DateTimeOffset UsadoEn {get; private set;}

    private CodigoVerificacion(){}


    public static CodigoVerificacion CrearParaCorreo(Guid IdUsuario, string CodigoHash, TimeSpan vigencia)
    {
        var ahora = DateTimeOffset.UtcNow;
        return new CodigoVerificacion
        {
            UsuarioId = usuarioId;
            
        }
    }

        
    

}
