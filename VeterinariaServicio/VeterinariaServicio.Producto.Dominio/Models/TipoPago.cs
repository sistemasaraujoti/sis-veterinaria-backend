namespace VeterinariaServicio.Producto.Dominio.Models
{
    public class TipoPago
    {
        /// <summary>Código de 2 caracteres (01 efectivo, 02 yape...).</summary>
        public string Codigo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;

        /// <summary>"1" = habilitado, "0" = deshabilitado.</summary>
        public string Estado { get; set; } = "1";
    }
}
