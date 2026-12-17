using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class ConsultaMaterial
    {
        public class Ejecuta : IRequest<List<MaterialDto>>
        {
            /// <summary>true = solo los habilitados (combo de Registrar productos); false = todos (página de Materiales).</summary>
            public bool SoloHabilitados { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, List<MaterialDto>>
        {
            private readonly IMaterialRepository _repositorio;

            public Manejador(IMaterialRepository repositorio)
            {
                _repositorio = repositorio;
            }

            public async Task<List<MaterialDto>> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var materiales = await _repositorio.Listar(request.SoloHabilitados);

                return materiales.Select(m => new MaterialDto
                {
                    IdMaterial = m.IdMaterial,
                    Descripcion = m.Descripcion,
                    Estado = m.Estado
                }).ToList();
            }
        }
    }
}
