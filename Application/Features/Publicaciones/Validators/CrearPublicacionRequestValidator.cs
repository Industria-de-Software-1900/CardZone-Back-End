using Application.Features.Publicaciones.DTOs;
using FluentValidation;

namespace Application.Features.Publicaciones.Validators;

public class CrearPublicacionRequestValidator : AbstractValidator<CrearPublicacionRequest>
{
    public CrearPublicacionRequestValidator(IValidator<IDatosPublicacion> datosPublicacionValidator)
    {
        Include(datosPublicacionValidator);
    }
}
