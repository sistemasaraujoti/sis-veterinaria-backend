using FluentValidation;
using MediatR;
using VeterinariaServicio.Usuario.Aplicacion.Interfaces;

namespace VeterinariaServicio.Usuario.Aplicacion
{
    public class Login
    {
        public class Ejecuta : IRequest<Resultado>
        {
            public required string Dni { get; set; }
            public required string Clave { get; set; }

          
        }

        public class EjecutaValidacion : AbstractValidator<Ejecuta>
        {
            public EjecutaValidacion()
            {
                RuleFor(x => x.Dni).NotEmpty();
                RuleFor(x => x.Clave).NotEmpty();
               
            }
        }

        public class Resultado
        {
            public int IdUsuario { get; set; }
            public string NombreCompleto { get; set; } = string.Empty;
            public string Nombre { get; set; } = string.Empty;
            public string Dni { get; set; } = string.Empty;
        }

        public class Manejador : IRequestHandler<Ejecuta, Resultado>
        {
            private readonly IUsuarioRepository _repositorio;

            public Manejador(IUsuarioRepository repositorio)
            {
                _repositorio = repositorio;
            }

            public async Task<Resultado> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var usuario = await _repositorio.ObtenerPorDni(request.Dni);

                if (usuario is null
                    || usuario.Estado != "1"
                    ||   usuario.Clave != request.Clave)
                {
                    throw new CredencialesInvalidasException();
                }

                return new Resultado
                {
                    IdUsuario = usuario.IdUsuario,
                    NombreCompleto = usuario.NombreCompleto,
                    Nombre=usuario.Nombre,
                    Dni = usuario.Dni,   // ← nuevo

                };
            }
        }
    }
}