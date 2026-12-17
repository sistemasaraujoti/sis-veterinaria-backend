namespace VeterinariaServicio.Producto.Dominio.Models
{
    public class Material
    {
        public string IdMaterial { get; set; } = string.Empty;
        public string? Descripcion { get; set; }

        /// <summary>"1" = habilitado, "0" = deshabilitado.</summary>
        public string Estado { get; set; } = "1";
    }
}
