using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Movimientos de stock de un producto (todas sus tallas) en el rango de fechas.</summary>
    public class ConsultaMovimientosProducto
    {
        public class Ejecuta : IRequest<List<MovimientoDetalleDto>>
        {
            public string IdProducto { get; set; } = string.Empty;

            /// <summary>Si viene, solo los movimientos de ese material; si no, los de todos.</summary>
            public string? IdMaterial { get; set; }
            public DateOnly Desde { get; set; }
            public DateOnly Hasta { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, List<MovimientoDetalleDto>>
        {
            private readonly IProductoRepository _repositorio;
            public Manejador(IProductoRepository repositorio) => _repositorio = repositorio;

            public async Task<List<MovimientoDetalleDto>> Handle(Ejecuta request, CancellationToken ct)
            {
                var movimientos = await _repositorio.ListarMovimientosProducto(request.IdProducto, request.Desde, request.Hasta, request.IdMaterial);
                return movimientos.Select(m => new MovimientoDetalleDto
                {
                    IdProducto = m.IdProducto,
                    Categoria = m.Categoria,
                    IdMaterial = m.IdMaterial,
                    Material = m.Material,
                    Talla = m.Talla,
                    Comprobante = m.Comprobante,
                    Concepto = m.Concepto,
                    Fecha = m.Fecha,
                    Ingresos = m.Ingresos,
                    Salidas = m.Salidas
                }).ToList();
            }
        }
    }
}
