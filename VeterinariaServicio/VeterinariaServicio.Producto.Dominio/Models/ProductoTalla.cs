using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinariaServicio.Producto.Dominio.Models
{
    public class ProductoTalla
    {
        public string IdProducto { get; set; } = string.Empty;
        public string IdCategoria { get; set; } = string.Empty;
        public string IdMaterial { get; set; } = string.Empty;
        public string IdTalla { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public decimal PrecioCompra { get; set; }
        public decimal PrecioVenta { get; set; }
        public decimal PrecioVentaMayor { get; set; }
        public decimal PrecioVentaOferta { get; set; }
        public int Stock { get; set; }
        public int StockMinimo { get; set; }
        public string? CodUsuario { get; set; }
    }
}
