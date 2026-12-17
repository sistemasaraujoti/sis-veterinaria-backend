using System;
using System.Collections.Generic;
using System.Text;

using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class RegistrarProducto
    {
        public class Ejecuta : IRequest<int>
        {
            public string? CodUsuario { get; set; }
            public List<ProductoItemDto> Items { get; set; } = new();
        }

        public class Manejador : IRequestHandler<Ejecuta, int>
        {
            private readonly IProductoRepository _repositorio;

            public Manejador(IProductoRepository repositorio)
            {
                _repositorio = repositorio;
            }

            public async Task<int> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var items = request.Items.Select(i => new ProductoTalla
                {
                    IdProducto = i.IdProducto,
                    IdCategoria = i.IdCategoria,
                    IdMaterial = i.IdMaterial,
                    IdTalla = i.IdTalla,
                    Descripcion = i.Descripcion,
                    PrecioCompra = i.PrecioCompra,
                    PrecioVenta = i.PrecioVenta,
                    PrecioVentaMayor = i.PrecioVentaMayor,
                    PrecioVentaOferta = i.PrecioVentaOferta,
                    Stock = i.Stock,
                    StockMinimo = i.StockMinimo,
                    CodUsuario = request.CodUsuario
                }).ToList();

                await _repositorio.Registrar(items);
                return items.Count;
            }
        }
    }
}