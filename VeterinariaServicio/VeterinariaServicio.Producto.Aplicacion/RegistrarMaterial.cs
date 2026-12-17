using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class RegistrarMaterial
    {
        public class Ejecuta : IRequest<MaterialDto>
        {
            public string? CodUsuario { get; set; }
            public string Descripcion { get; set; } = string.Empty;
        }

        public class Manejador : IRequestHandler<Ejecuta, MaterialDto>
        {
            private readonly IMaterialRepository _repositorio;
            public Manejador(IMaterialRepository repositorio) => _repositorio = repositorio;

            public async Task<MaterialDto> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var descripcion = request.Descripcion.Trim();
                var id = await _repositorio.Registrar(descripcion, request.CodUsuario);
                return new MaterialDto { IdMaterial = id, Descripcion = descripcion, Estado = "1" };
            }
        }
    }
}
