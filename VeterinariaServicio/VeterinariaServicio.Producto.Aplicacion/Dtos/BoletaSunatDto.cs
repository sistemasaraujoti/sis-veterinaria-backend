namespace VeterinariaServicio.Producto.Aplicacion.Dtos
{
    /// <summary>Una boleta o factura con su estado frente a SUNAT (documento_sunat + resumen_sunat).</summary>
    public class BoletaSunatDto
    {
        public long IdVenta { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Serie { get; set; } = string.Empty;
        public int Numero { get; set; }
        /// <summary>AAAA-MM-DD</summary>
        public string FechaEmision { get; set; } = string.Empty;
        public string ClienteNombre { get; set; } = string.Empty;
        public string ClienteTipoDoc { get; set; } = string.Empty;
        public string ClienteNumDoc { get; set; } = string.Empty;
        public decimal Total { get; set; }

        /// <summary>La venta está anulada: no se envía a SUNAT.</summary>
        public bool Anulada { get; set; }

        /// <summary>P pendiente, T dentro de un resumen en proceso, E aceptada, R rechazada, X error de envío.</summary>
        public string Estado { get; set; } = string.Empty;
        public long? IdResumen { get; set; }
        /// <summary>Id del RC dentro del archivo, por ejemplo RC-20261023-3.</summary>
        public string? Resumen { get; set; }
        public string? Ticket { get; set; }
        public string? CodigoRespuesta { get; set; }
        public string? MensajeRespuesta { get; set; }
        public DateTime? FechaEnvio { get; set; }

        /// <summary>Baja ante SUNAT: null sin baja, T en proceso, E aceptada, R rechazada.</summary>
        public string? BajaEstado { get; set; }
        public long? IdResumenBaja { get; set; }
        /// <summary>Id del RC de la baja, por ejemplo RC-20261027-1.</summary>
        public string? ResumenBaja { get; set; }
        public string? TicketBaja { get; set; }
        public string? BajaMensaje { get; set; }
    }
}
