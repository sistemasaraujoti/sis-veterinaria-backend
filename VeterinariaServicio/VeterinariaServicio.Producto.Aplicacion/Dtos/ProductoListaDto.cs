using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinariaServicio.Producto.Aplicacion.Dtos
{
    public class ProductoListaDto
    {
        public string IdProducto { get; set; } = string.Empty;
        public string? Categoria { get; set; }
        public string IdMaterial { get; set; } = string.Empty;
        public string? Material { get; set; }
        public string? Descripcion { get; set; }
        public decimal PrecioCompra { get; set; }
        public decimal PrecioVenta { get; set; }
        public string? tallas { get; set; }
        public int Stock { get; set; }
        public int StockMinimo { get; set; }
    }
}
