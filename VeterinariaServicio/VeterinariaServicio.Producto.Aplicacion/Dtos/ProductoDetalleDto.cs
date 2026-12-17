using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinariaServicio.Producto.Aplicacion.Dtos
{
    public class ProductoDetalleDto
    {
        public string IdProducto { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public string IdTalla { get; set; } = string.Empty;
        public string? Talla { get; set; }
        public int Stock { get; set; }
        public string IdCategoria { get; set; } = string.Empty;
        public string IdMaterial { get; set; } = string.Empty;
        public string? Material { get; set; }
        public decimal PrecioCompra { get; set; }
        public decimal PrecioVenta { get; set; }
        public decimal PrecioVentaMayor { get; set; }
        public decimal PrecioVentaOferta { get; set; }
        public int StockMinimo { get; set; }
    }
}
