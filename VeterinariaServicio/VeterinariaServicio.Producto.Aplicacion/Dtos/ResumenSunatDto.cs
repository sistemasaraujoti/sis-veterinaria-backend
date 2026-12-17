namespace VeterinariaServicio.Producto.Aplicacion.Dtos
{
    /// <summary>Un Resumen Diario ya registrado (tabla resumen_sunat).</summary>
    public class ResumenSunatDto
    {
        public long IdResumen { get; set; }
        public string Ruc { get; set; } = string.Empty;
        public string NombreArchivo { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public string? Ticket { get; set; }
        /// <summary>T en proceso, E aceptado, R rechazado, X no se pudo enviar.</summary>
        public string Estado { get; set; } = string.Empty;
        public string? CodigoRespuesta { get; set; }
        public string? MensajeRespuesta { get; set; }
        /// <summary>A informa boletas, B da de baja una boleta ya aceptada.</summary>
        public string Tipo { get; set; } = "A";
    }

    /// <summary>Lo que se guardó de un resumen para poder descargarlo.</summary>
    public class ArchivosResumenSunatDto
    {
        public string NombreArchivo { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        /// <summary>XML firmado tal como se envió, en texto latin1 (un char por byte).</summary>
        public string? XmlFirmado { get; set; }
        public byte[]? Cdr { get; set; }
    }
}
