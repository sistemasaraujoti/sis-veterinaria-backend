namespace VeterinariaServicio.Producto.Dominio.Models
{
    public class Cliente
    {
        public long IdCliente { get; set; }
        public string Codigo { get; set; } = string.Empty;

        /// <summary>Catálogo 06 de SUNAT: 0 sin documento, 1 DNI, 4 carnet de extranjería, 6 RUC, 7 pasaporte, A cédula diplomática.</summary>
        public string TipoDocumento { get; set; } = string.Empty;
        public string NumeroDocumento { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string? Nombres { get; set; }
        public string? ApellidoPaterno { get; set; }
        public string? ApellidoMaterno { get; set; }
        public string? RazonSocial { get; set; }
        public string? NombreComercial { get; set; }
        public string? Direccion { get; set; }
        public string? Ubigeo { get; set; }
        public string? Email { get; set; }
        public string? Telefono { get; set; }

        /// <summary>"1" = habilitado, "0" = deshabilitado.</summary>
        public string Estado { get; set; } = "1";
    }
}
