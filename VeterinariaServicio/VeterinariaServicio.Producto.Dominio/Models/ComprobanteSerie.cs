namespace VeterinariaServicio.Producto.Dominio.Models
{
    public class ComprobanteSerie
    {
        /// <summary>Tipo de comprobante al que pertenece la serie (01, 03...).</summary>
        public string Codigo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;

        /// <summary>Serie de 4 caracteres: F001, B001, N001...</summary>
        public string Serie { get; set; } = string.Empty;

        /// <summary>Último correlativo emitido (0 = todavía no se emitió ninguno).</summary>
        public int Correlativo { get; set; }

        /// <summary>Número que se emitirá a continuación.</summary>
        public int Siguiente { get; set; }

        /// <summary>"1" = habilitada, "0" = deshabilitada.</summary>
        public string Estado { get; set; } = "1";
    }
}
