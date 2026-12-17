namespace VeterinariaServicio.Producto.Dominio.Models
{
    public class Color
    {
        public string IdColor { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;

        /// <summary>Código #RRGGBB en mayúsculas.</summary>
        public string Hex { get; set; } = string.Empty;
        public string Familia { get; set; } = string.Empty;

        /// <summary>"1" = habilitado, "0" = deshabilitado.</summary>
        public string Estado { get; set; } = "1";
    }
}
