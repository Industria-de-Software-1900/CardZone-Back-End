using System;
using System.Security.Cryptography;
using System.Text;
using Application.Features.Verificacion.Interfaces;

namespace Application.Features.Verificacion.Services;

public class HasherCodigoVerificacion : IHasherCodigoVerificacion
{
    public string GenerarCodigoSeisDigitos()
    {
        return RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
    }

    public string Hashear(string codigoPlano)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(codigoPlano.Trim()));
        return Convert.ToHexString(bytes);
    }

    public bool Verificar(string codigoPlano, string hashAlmacenado)
    {
        var hashCalculado = Hashear(codigoPlano);
        var bytesCalculados = Encoding.UTF8.GetBytes(hashCalculado);
        var bytesAlmacenados = Encoding.UTF8.GetBytes(hashAlmacenado);

        return bytesCalculados.Length == bytesAlmacenados.Length
            && CryptographicOperations.FixedTimeEquals(bytesCalculados, bytesAlmacenados);
    }
}
