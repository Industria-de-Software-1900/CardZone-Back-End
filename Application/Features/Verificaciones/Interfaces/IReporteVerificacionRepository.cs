using Core.Entities;

namespace Application.Features.Verificaciones.Interfaces;

public interface IReporteVerificacionRepository
{
    void Agregar(ReporteVerificacion reporte);
}
