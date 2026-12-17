using System.Xml.Linq;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Arma y lee los mensajes SOAP del billService de SUNAT (manual del programador, sección 2).</summary>
    public static class SunatSoap
    {
        private static readonly XNamespace Soap = "http://schemas.xmlsoap.org/soap/envelope/";
        private static readonly XNamespace Ser = "http://service.sunat.gob.pe";
        private static readonly XNamespace Wsse = "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-secext-1.0.xsd";

        private static string Sobre(string usuario, string clave, XElement operacion) =>
            new XDocument(
                new XElement(Soap + "Envelope",
                    new XAttribute(XNamespace.Xmlns + "soapenv", Soap),
                    new XAttribute(XNamespace.Xmlns + "ser", Ser),
                    new XAttribute(XNamespace.Xmlns + "wsse", Wsse),
                    new XElement(Soap + "Header",
                        new XElement(Wsse + "Security",
                            new XElement(Wsse + "UsernameToken",
                                new XElement(Wsse + "Username", usuario),
                                new XElement(Wsse + "Password", clave)))),
                    new XElement(Soap + "Body", operacion))).ToString(SaveOptions.DisableFormatting);

        public static string SendSummary(string usuario, string clave, string nombreZip, byte[] zip) =>
            Sobre(usuario, clave, new XElement(Ser + "sendSummary",
                new XElement("fileName", nombreZip),
                new XElement("contentFile", Convert.ToBase64String(zip))));

        public static string GetStatus(string usuario, string clave, string ticket) =>
            Sobre(usuario, clave, new XElement(Ser + "getStatus", new XElement("ticket", ticket)));

        private static XDocument Cargar(string respuesta)
        {
            var doc = XDocument.Parse(respuesta);
            var falla = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "Fault");
            if (falla is not null)
            {
                var codigo = falla.Elements().FirstOrDefault(e => e.Name.LocalName == "faultcode")?.Value ?? string.Empty;
                var mensaje = falla.Elements().FirstOrDefault(e => e.Name.LocalName == "faultstring")?.Value ?? "Error de SUNAT";
                // "soap-env:Client.0151" -> "0151"
                var punto = codigo.LastIndexOf('.');
                throw new SunatServicioException(punto >= 0 ? codigo[(punto + 1)..] : codigo, mensaje);
            }
            return doc;
        }

        private static string? Valor(XDocument doc, string nombre) =>
            doc.Descendants().FirstOrDefault(e => e.Name.LocalName == nombre)?.Value;

        public static string LeerTicket(string respuesta)
        {
            var ticket = Valor(Cargar(respuesta), "ticket");
            return string.IsNullOrWhiteSpace(ticket)
                ? throw new SunatServicioException(string.Empty, "SUNAT no devolvió ticket")
                : ticket.Trim();
        }

        public static (string Codigo, byte[]? Contenido) LeerEstado(string respuesta)
        {
            var doc = Cargar(respuesta);
            var codigo = Valor(doc, "statusCode")?.Trim()
                ?? throw new SunatServicioException(string.Empty, "SUNAT no devolvió statusCode");
            var contenido = Valor(doc, "content");
            return (codigo, string.IsNullOrWhiteSpace(contenido) ? null : Convert.FromBase64String(contenido.Trim()));
        }
    }
}
