namespace VeterinariaServicio.Producto.Aplicacion.Interfaces
{
    /// <summary>Respuesta de getStatus: 0 procesó bien, 98 en proceso, 99 procesó con errores.</summary>
    public class EstadoTicketSunat
    {
        public string Codigo { get; set; } = string.Empty;
        public byte[]? Cdr { get; set; }
    }

    /// <summary>Servicio web SOAP de SUNAT (billService).</summary>
    public interface ISunatServicio
    {
        /// <summary>sendSummary: devuelve el ticket.</summary>
        Task<string> EnviarResumen(string ruc, string nombreZip, byte[] zip);

        /// <summary>getStatus.</summary>
        Task<EstadoTicketSunat> ConsultarTicket(string ruc, string ticket);
    }
}
