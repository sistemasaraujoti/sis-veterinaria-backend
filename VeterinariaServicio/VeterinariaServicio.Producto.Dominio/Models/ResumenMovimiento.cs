namespace VeterinariaServicio.Producto.Dominio.Models
{
    /// <summary>Una fila del listado de Entradas y Salidas: un código y material con sus totales del rango (resultado de sp_lista_entradas_salidas).</summary>
    public class ResumenMovimiento
    {
        public string IdProducto { get; set; } = string.Empty;
        public string? Categoria { get; set; }
        public string IdMaterial { get; set; } = string.Empty;
        public string? Material { get; set; }
        public string? Descripcion { get; set; }
        public long Ingresos { get; set; }        public long Salidas { get; set; }
        public long Stock { get; set; }
    }
}
