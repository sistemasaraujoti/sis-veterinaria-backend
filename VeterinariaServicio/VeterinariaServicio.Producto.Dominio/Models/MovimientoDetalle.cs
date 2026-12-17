namespace VeterinariaServicio.Producto.Dominio.Models
{
    /// <summary>Un movimiento de stock de un producto (resultado de sp_movimientos_por_producto).</summary>
    public class MovimientoDetalle
    {
        public string IdProducto { get; set; } = string.Empty;
        public string? Categoria { get; set; }
        public string IdMaterial { get; set; } = string.Empty;
        public string? Material { get; set; }
        public string? Talla { get; set; }
        public string? Comprobante { get; set; }
        public string Concepto { get; set; } = string.Empty;
        public DateTime Fecha { get; set; }
        public int Ingresos { get; set; }
        public int Salidas { get; set; }
    }
}
