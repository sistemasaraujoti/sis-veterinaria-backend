using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class ConsultaColor
    {
        public class Ejecuta : IRequest<List<ColorDto>>
        {
            /// <summary>true = solo los habilitados; false = todos (página Paleta de colores).</summary>
            public bool SoloHabilitados { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, List<ColorDto>>
        {
            private readonly IColorRepository _repositorio;
            public Manejador(IColorRepository repositorio) => _repositorio = repositorio;

            public async Task<List<ColorDto>> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var colores = await _repositorio.Listar(request.SoloHabilitados);
                return colores.Select(c => new ColorDto
                {
                    IdColor = c.IdColor,
                    Descripcion = c.Descripcion,
                    Hex = c.Hex,
                    Familia = c.Familia,
                    Estado = c.Estado
                }).ToList();
            }
        }
    }
}
