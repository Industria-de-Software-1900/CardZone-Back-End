using Application.Features.Publicaciones.DTOs;
using FluentValidation;

namespace Application.Features.Publicaciones.Validators;

public class EditarPublicacionRequestValidator : AbstractValidator<EditarPublicacionRequest>
{
    public EditarPublicacionRequestValidator(IValidator<IDatosPublicacion> datosPublicacionValidator)
    {
        Include(datosPublicacionValidator);
    }
}
