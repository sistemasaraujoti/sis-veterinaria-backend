using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class ActualizarProducto
    {
        public class Ejecuta : IRequest<Unit>
        {
            public string? CodUsuario { get; set; }

            // Clave de la fila (talla) que se actualiza
            public string IdProducto { get; set; } = string.Empty;
            public string IdCategoria { get; set; } = string.Empty;
            public string IdMaterial { get; set; } = string.Empty;
            public string IdTalla { get; set; } = string.Empty;

            public string? Descripcion { get; set; }

            /// <summary>true = la descripción se aplica a todas las filas del código (todos los materiales y tallas); false = no se toca.</summary>
            public bool DescripcionCambio { get; set; }

            public decimal PrecioCompra { get; set; }
            public decimal PrecioVenta { get; set; }
            public decimal PrecioVentaMayor { get; set; }
            public decimal PrecioVentaOferta { get; set; }
            public int Stock { get; set; }
            public int StockMinimo { get; set; }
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
                var item = new ProductoTalla
                {
                    IdProducto = request.IdProducto,
                    IdCategoria = request.IdCategoria,
                    IdMaterial = request.IdMaterial,
                    IdTalla = request.IdTalla,
                    Descripcion = request.Descripcion,
                    PrecioCompra = request.PrecioCompra,
                    PrecioVenta = request.PrecioVenta,
                    PrecioVentaMayor = request.PrecioVentaMayor,
                    PrecioVentaOferta = request.PrecioVentaOferta,
                    Stock = request.Stock,
                    StockMinimo = request.StockMinimo,
                    CodUsuario = request.CodUsuario
                };

                var filas = await _repositorio.Actualizar(item, request.DescripcionCambio);
                if (filas == 0)
                {
                    throw new ProductoNoEncontradoException();
                }

                return Unit.Value;
            }
        }
    }
}
