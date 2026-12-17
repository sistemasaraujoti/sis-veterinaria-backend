using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Aumenta o disminuye el stock de una talla de un producto.</summary>
    public class AjustarStock
    {
        public class Ejecuta : IRequest<int>
        {
            public string? CodUsuario { get; set; }
            public string IdProducto { get; set; } = string.Empty;
            public string IdMaterial { get; set; } = string.Empty;
            public string IdTalla { get; set; } = string.Empty;

            /// <summary>Siempre positiva; el signo lo define Operacion.</summary>
            public int Cantidad { get; set; }

            /// <summary>"A" = aumentar, "D" = disminuir.</summary>
            public string Operacion { get; set; } = string.Empty;
        }

        /// <summary>Devuelve el nuevo stock de la talla.</summary>
        public class Manejador : IRequestHandler<Ejecuta, int>
        {
            private readonly IProductoRepository _repositorio;

            public Manejador(IProductoRepository repositorio)
            {
                _repositorio = repositorio;
            }

            public async Task<int> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var resultado = await _repositorio.AjustarStock(
                    request.IdProducto, request.IdMaterial, request.IdTalla, request.Cantidad, request.Operacion, request.CodUsuario);

                // fn_ajustar_stock: >= 0 = nuevo stock; negativos = error
                return resultado switch
                {
                    >= 0 => resultado,
                    -1 => throw new ProductoNoEncontradoException("No existe un producto con ese código, material y talla"),
                    -2 => throw new StockInsuficienteException(),
                    -3 => throw new ArgumentException("La cantidad debe ser mayor que 0"),
                    _ => throw new ArgumentException("La operación debe ser 'A' (aumentar) o 'D' (disminuir)")
                };
            }
        }
    }
}
