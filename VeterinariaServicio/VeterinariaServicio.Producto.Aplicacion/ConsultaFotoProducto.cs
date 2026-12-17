using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Foto de un producto; devuelve null si todavía no tiene.</summary>
    public class ConsultaFotoProducto
    {
        public class Ejecuta : IRequest<FotoProductoDto?>
        {
            public string IdProducto { get; set; } = string.Empty;
        }

        public class Manejador : IRequestHandler<Ejecuta, FotoProductoDto?>
        {
            private readonly IProductoRepository _repositorio;
            public Manejador(IProductoRepository repositorio) => _repositorio = repositorio;

            public async Task<FotoProductoDto?> Handle(Ejecuta request, CancellationToken ct)
            {
                var foto = await _repositorio.ObtenerFoto(request.IdProducto);
                if (foto is null) return null;

                return new FotoProductoDto
                {
                    Foto = foto.Foto,
                    TipoContenido = foto.TipoContenido
                };
            }
        }
    }
}
