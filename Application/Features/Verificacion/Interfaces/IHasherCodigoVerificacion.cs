using System;

namespace Application.Features.Verificacion.Interfaces;

public interface IHasherCodigoVerificacion
{
    string GenerarCodigoSeisDigitos();
    string Hashear(string codigoPlano);
    bool Verificar(string codigoPlano, string hashAlmacenado);
}
