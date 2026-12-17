namespace VeterinariaServicio.Producto.Dominio.Models
{
    public class Comprobante
    {
        /// <summary>Catálogo 01 de SUNAT (01, 03, 07, 08) o 00 = nota de venta interna.</summary>
        public string Codigo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;

        /// <summary>Letra con la que empiezan las series (F, B, N...). Null si depende del documento que modifica.</summary>
        public string? PrefijoSerie { get; set; }

        /// <summary>true = comprobante electrónico que se envía a SUNAT; false = interno.</summary>
        public bool EsSunat { get; set; } = true;

        /// <summary>true = el cliente debe tener RUC (factura).</summary>
        public bool RequiereRuc { get; set; }

        /// <summary>"1" = habilitado, "0" = deshabilitado.</summary>
        public string Estado { get; set; } = "1";
    }
}
