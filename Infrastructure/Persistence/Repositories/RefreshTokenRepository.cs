using System;
using Application.Common.Interfaces;
using CardZone.Infrastructure.Persistence;
using Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

public class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly AppDbContext _dbContext;

    public RefreshTokenRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AgregarAsync(TokenRefresh token, CancellationToken cancellationToken = default)
    {
        await _dbContext.TokensRefresh.AddAsync(token, cancellationToken);
    }

    public async Task<TokenRefresh?> ObtenerPorHashAsync(string tokenHash, CancellationToken cancellationToken = default)
    {
        return await _dbContext.TokensRefresh
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);
    }

    public async Task RevocarTodosPorUsuarioAsync(Guid usuarioId, CancellationToken cancellationToken = default)
    {
        var activos = await _dbContext.TokensRefresh
            .Where(t => t.UsuarioId == usuarioId && t.RevocadoEn == null)
            .ToListAsync(cancellationToken);

        foreach (var token in activos)
        {
            token.Revocar();
        }
    }
}
