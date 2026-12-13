using Application.Features.Verificaciones.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Entities;

namespace Infrastructure.Persistence.Repositories;

public class ReporteVerificacionRepository : IReporteVerificacionRepository
{
    private readonly AppDbContext _dbContext;

    public ReporteVerificacionRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Agregar(ReporteVerificacion reporte) => _dbContext.ReportesVerificacion.Add(reporte);
}
