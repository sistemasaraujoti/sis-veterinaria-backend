using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Quita la foto de un producto (la foto es una por código, compartida entre materiales y tallas).</summary>
    public class EliminarFotoProducto
    {
        public class Ejecuta : IRequest<Unit>
        {
            public string IdProducto { get; set; } = string.Empty;
        }

        public class Manejador : IRequestHandler<Ejecuta, Unit>
        {
            private readonly IProductoRepository _repositorio;
            public Manejador(IProductoRepository repositorio) => _repositorio = repositorio;

            public async Task<Unit> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                // fn_eliminar_foto_producto: 1 = eliminada; 0 = el producto no tenía foto
                var resultado = await _repositorio.EliminarFoto(request.IdProducto);
                if (resultado == 0)
                {
                    throw new ProductoNoEncontradoException("El producto no tiene foto");
                }
                return Unit.Value;
            }
        }
    }
}
