using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class RegistrarCategoria
    {
        public class Ejecuta : IRequest<CategoriaDto>
        {
            public string? CodUsuario { get; set; }
            public string Descripcion { get; set; } = string.Empty;
        }

        public class Manejador : IRequestHandler<Ejecuta, CategoriaDto>
        {
            private readonly ICategoriaRepository _repositorio;
            public Manejador(ICategoriaRepository repositorio) => _repositorio = repositorio;

            public async Task<CategoriaDto> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var descripcion = request.Descripcion.Trim();
                var id = await _repositorio.Registrar(descripcion, request.CodUsuario);
                return new CategoriaDto { IdCategoria = id, Descripcion = descripcion, Estado = "1" };
            }
        }
    }
}
