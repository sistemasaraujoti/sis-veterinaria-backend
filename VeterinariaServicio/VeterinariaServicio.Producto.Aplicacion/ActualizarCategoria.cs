using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class ActualizarCategoria
    {
        public class Ejecuta : IRequest<Unit>
        {
            public string? CodUsuario { get; set; }

            /// <summary>Lo completa el controlador con el id de la ruta.</summary>
            public string IdCategoria { get; set; } = string.Empty;
            public string Descripcion { get; set; } = string.Empty;
        }

        public class Manejador : IRequestHandler<Ejecuta, Unit>
        {
            private readonly ICategoriaRepository _repositorio;
            public Manejador(ICategoriaRepository repositorio) => _repositorio = repositorio;

            public async Task<Unit> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var filas = await _repositorio.Actualizar(request.IdCategoria, request.Descripcion.Trim(), request.CodUsuario);
                if (filas == 0)
                {
                    throw new CategoriaNoEncontradaException();
                }
                return Unit.Value;
            }
        }
    }
}
