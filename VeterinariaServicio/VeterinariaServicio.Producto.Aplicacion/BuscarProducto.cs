using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Búsqueda de productos para el buscador de ventas (por código, descripción, material o categoría, con tope de filas).</summary>
    public class BuscarProducto
    {
        /// <summary>Mínimo de caracteres para buscar: con menos se devolvería media tabla.</summary>
        public const int MinimoCaracteres = 2;
        public const int LimitePorDefecto = 8;
        public const int LimiteMaximo = 20;

        public class Ejecuta : IRequest<List<ProductoListaDto>>
        {
            public string Texto { get; set; } = string.Empty;
            public int Limite { get; set; } = LimitePorDefecto;
        }

        public class Manejador : IRequestHandler<Ejecuta, List<ProductoListaDto>>
        {
            private readonly IProductoRepository _repositorio;
            public Manejador(IProductoRepository repositorio) => _repositorio = repositorio;

            public async Task<List<ProductoListaDto>> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var texto = (request.Texto ?? string.Empty).Trim();
                if (texto.Length < MinimoCaracteres)
                {
                    return new List<ProductoListaDto>();
                }

                var limite = Math.Clamp(request.Limite, 1, LimiteMaximo);
                var productos = await _repositorio.Buscar(texto, limite);
                return productos.Select(p => new ProductoListaDto
                {
                    IdProducto = p.IdProducto,
                    Categoria = p.Categoria,
                    IdMaterial = p.IdMaterial,
                    Material = p.Material,
                    Descripcion = p.Descripcion,
                    PrecioCompra = p.PrecioCompra,
                    PrecioVenta = p.PrecioVenta,
                    tallas = p.tallas,
                    Stock = p.Stock,
                    StockMinimo = p.StockMinimo
                }).ToList();
            }
        }
    }
}
