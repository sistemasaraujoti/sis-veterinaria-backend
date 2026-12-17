using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class RegistrarColor
    {
        public class Ejecuta : IRequest<ColorDto>
        {
            public string? CodUsuario { get; set; }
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

                // Hex repetido: solo se avisa, no se bloquea.
                var aviso = await _repositorio.BuscarPorHex(hex);
                var id = await _repositorio.Registrar(descripcion, hex, request.Familia, request.CodUsuario);

                return new ColorDto
                {
                    IdColor = id,
                    Descripcion = descripcion,
                    Hex = hex,
                    Familia = request.Familia,
                    Estado = "1",
                    AvisoHex = aviso
                };
            }
        }
    }
}
