namespace VeterinariaServicio.Producto.Aplicacion.Dtos
{
    public class MovimientoDetalleDto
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
