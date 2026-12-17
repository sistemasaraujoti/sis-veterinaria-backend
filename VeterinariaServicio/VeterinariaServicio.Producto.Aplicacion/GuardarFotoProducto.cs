using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Guarda (o reemplaza) la foto de un producto.</summary>
    public class GuardarFotoProducto
    {
        public class Ejecuta : IRequest<Unit>
        {
            public string? CodUsuario { get; set; }
            public string IdProducto { get; set; } = string.Empty;
            public byte[] Foto { get; set; } = Array.Empty<byte>();
            public string TipoContenido { get; set; } = string.Empty;
        }

        public class Manejador : IRequestHandler<Ejecuta, Unit>
        {
            private readonly IProductoRepository _repositorio;

            public Manejador(IProductoRepository repositorio)
            {
                _repositorio = repositorio;
            }

            public async Task<Unit> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var resultado = await _repositorio.GuardarFoto(
                    request.IdProducto, request.Foto, request.TipoContenido, request.CodUsuario);

                // fn_guardar_foto_producto: 1 = ok; -1 = el producto no existe; -2 = imagen vacía
                return resultado switch
                {
                    1 => Unit.Value,
                    -1 => throw new ProductoNoEncontradoException("No existe un producto con ese código"),
                    _ => throw new ArgumentException("La imagen está vacía")
                };
            }
        }
    }
}
