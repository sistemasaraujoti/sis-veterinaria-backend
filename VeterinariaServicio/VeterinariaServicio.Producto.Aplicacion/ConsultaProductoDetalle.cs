using System;
using System.Collections.Generic;
using System.Text;

using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class ConsultaProductoDetalle
    {
        public class Ejecuta : IRequest<List<ProductoDetalleDto>>
        {
            public string IdProducto { get; set; } = string.Empty;
        }

        public class Manejador : IRequestHandler<Ejecuta, List<ProductoDetalleDto>>
        {
            private readonly IProductoRepository _repositorio;
            public Manejador(IProductoRepository repositorio) => _repositorio = repositorio;

            public async Task<List<ProductoDetalleDto>> Handle(Ejecuta request, CancellationToken ct)
            {
                var detalle = await _repositorio.ListarDetalle(request.IdProducto);
                return detalle.Select(d => new ProductoDetalleDto
                {
                    IdProducto = d.IdProducto,
                    Descripcion = d.Descripcion,
                    IdTalla = d.IdTalla,
                    Talla = d.Talla,
                    Stock = d.Stock,
                    IdCategoria = d.IdCategoria,
                    IdMaterial = d.IdMaterial,
                    Material = d.Material,
                    PrecioCompra = d.PrecioCompra,
                    PrecioVenta = d.PrecioVenta,
                    PrecioVentaMayor = d.PrecioVentaMayor,
                    PrecioVentaOferta = d.PrecioVentaOferta,
                    StockMinimo = d.StockMinimo
                }).ToList();
            }
        }
    }
}
