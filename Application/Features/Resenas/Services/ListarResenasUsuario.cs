using Application.Common.DTOs;
using Application.Features.Resenas.DTOs;
using Application.Features.Resenas.Interfaces;
using Core.Exceptions;
using FluentValidation;

namespace Application.Features.Resenas.Services;

public class ListarResenasUsuario : IListarResenasUsuario
{
    private readonly IValidator<ResenasQuery> _validator;
    private readonly IResenaRepository _repository;

    public ListarResenasUsuario(IValidator<ResenasQuery> validator, IResenaRepository repository)
    {
        _validator = validator;
        _repository = repository;
    }

    public async Task<PaginadoResponse<ResenaDto>> EjecutarAsync(
        Guid usuarioId, ResenasQuery query, CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(query, cancellationToken);

        if (!await _repository.ExisteUsuarioAsync(usuarioId, cancellationToken))
            throw new NotFoundException($"No se encontró el usuario con identificador '{usuarioId}'.");

        return await _repository.ListarRecibidasAsync(usuarioId, query, cancellationToken);
    }
}
