namespace VeterinariaServicio.Producto.Dominio.Models
{
    public class Proveedor
    {
        /// <summary>Código automático: PRV0000001, PRV0000002, ...</summary>
        public string CodProveedor { get; set; } = string.Empty;
        public string Ruc { get; set; } = string.Empty;
        public string RazonSocial { get; set; } = string.Empty;
        public string? Direccion { get; set; }
        public string? Telefono { get; set; }
        public string? Correo { get; set; }

        /// <summary>"1" = habilitado, "0" = deshabilitado.</summary>
        public string Estado { get; set; } = "1";
    }
}
