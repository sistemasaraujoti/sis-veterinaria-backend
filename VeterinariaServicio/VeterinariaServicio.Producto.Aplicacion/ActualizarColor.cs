using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class ActualizarColor
    {
        public class Ejecuta : IRequest<ColorDto>
        {
            public string? CodUsuario { get; set; }

            /// <summary>Lo completa el controlador con el id de la ruta.</summary>
            public string IdColor { get; set; } = string.Empty;
            public string Descripcion { get; set; } = string.Empty;
            public string Hex { get; set; } = string.Empty;
            public string Familia { get; set; } = string.Empty;
        }

        public class Manejador : IRequestHandler<Ejecuta, ColorDto>
        {
            private readonly IColorRepository _repositorio;
            public Manejador(IColorRepository repositorio) => _repositorio = repositorio;

            public async Task<ColorDto> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var descripcion = request.Descripcion.Trim();
                var hex = ColorReglas.NormalizarHex(request.Hex);

                // Hex repetido en OTRO color: solo se avisa, no se bloquea.
                var aviso = await _repositorio.BuscarPorHex(hex, request.IdColor);
                var filas = await _repositorio.Actualizar(request.IdColor, descripcion, hex, request.Familia, request.CodUsuario);
                if (filas == 0)
                {
                    throw new ColorNoEncontradoException();
                }

                return new ColorDto
                {
                    IdColor = request.IdColor,
                    Descripcion = descripcion,
                    Hex = hex,
                    Familia = request.Familia,
                    AvisoHex = aviso
                };
            }
        }
    }
}
