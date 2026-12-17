using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Listado de Entradas y Salidas: una fila por código con sus totales en el rango de fechas.</summary>
    public class ConsultaMovimientos
    {
        public class Ejecuta : IRequest<List<ResumenMovimientoDto>>
        {
            public DateOnly Desde { get; set; }
            public DateOnly Hasta { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, List<ResumenMovimientoDto>>
        {
            private readonly IProductoRepository _repositorio;
            public Manejador(IProductoRepository repositorio) => _repositorio = repositorio;

            public async Task<List<ResumenMovimientoDto>> Handle(Ejecuta request, CancellationToken ct)
            {
                var resumen = await _repositorio.ListarMovimientos(request.Desde, request.Hasta);
                return resumen.Select(r => new ResumenMovimientoDto
                {
                    IdProducto = r.IdProducto,
                    Categoria = r.Categoria,
                    IdMaterial = r.IdMaterial,
                    Material = r.Material,
                    Descripcion = r.Descripcion,
                    Ingresos = r.Ingresos,                    Salidas = r.Salidas,
                    Stock = r.Stock
                }).ToList();
            }
        }
    }
}
