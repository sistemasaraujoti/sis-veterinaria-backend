using MediatR;
using System;
using System.Collections.Generic;
using System.Text;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class ConsultaProducto
    {
        public class Ejecuta : IRequest<List<ProductoListaDto>> { }

        public class Manejador : IRequestHandler<Ejecuta, List<ProductoListaDto>>
        {
            private readonly IProductoRepository _repositorio;
            public Manejador(IProductoRepository repositorio) => _repositorio = repositorio;

            public async Task<List<ProductoListaDto>> Handle(Ejecuta request, CancellationToken ct)
            {
                var productos = await _repositorio.Listar();
                return productos.Select(p => new ProductoListaDto
                {
                    IdProducto = p.IdProducto,
                    Categoria = p.Categoria,
                    IdMaterial = p.IdMaterial,
                    Material = p.Material,
                    Descripcion = p.Descripcion,
                    PrecioCompra = p.PrecioCompra,
                    PrecioVenta = p.PrecioVenta,
                    tallas=p.tallas,
                    Stock = p.Stock,
                    StockMinimo = p.StockMinimo
                }).ToList();
            }
        }
    }
}
