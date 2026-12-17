using System.Globalization;
using System.Xml.Linq;
using VeterinariaServicio.Producto.Aplicacion.Dtos;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>
    /// XML del Resumen Diario de boletas (SummaryDocuments), según la "Guía de elaboración de Resumen diario de
    /// boletas de venta y notas electrónicas" (v2, enero 2018, UBL 2.0). Sale SIN firmar.
    /// Agrega boletas (ConditionCode 1); con <see cref="ResumenDiarioDto.EsBaja"/> las da de baja (ConditionCode 3).
    /// </summary>
    public static class GeneradorXmlResumen
    {
        private static readonly XNamespace P = "urn:sunat:names:specification:ubl:peru:schema:xsd:SummaryDocuments-1";
        private static readonly XNamespace Ext = "urn:oasis:names:specification:ubl:schema:xsd:CommonExtensionComponents-2";
        private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
        private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
        private static readonly XNamespace Sac = "urn:sunat:names:specification:ubl:peru:schema:xsd:SunatAggregateComponents-1";
        private static readonly XNamespace Ds = "http://www.w3.org/2000/09/xmldsig#";

        private static readonly CultureInfo Cultura = CultureInfo.InvariantCulture;

        private const decimal TasaIgvOficial = 0.18m;

        /// <summary>RC-20261023-1 (el id dentro del XML).</summary>
        public static string Id(ResumenDiarioDto r) =>
            $"RC-{r.FechaGeneracion:yyyyMMdd}-{r.Correlativo}";

        /// <summary>RUC-RC-20261023-1 (nombre del archivo, sin extensión).</summary>
        public static string NombreArchivo(ResumenDiarioDto r) => $"{r.Emisor.Ruc}-{Id(r)}";

        public static byte[] Generar(ResumenDiarioDto r)
        {
            var moneda = r.Moneda;
            var ruc = r.Emisor.Ruc;
            var id = Id(r);

            XElement Monto(XName nombre, decimal valor) =>
                new(nombre, new XAttribute("currencyID", moneda), valor.ToString("0.00", Cultura));

            XElement Pago(decimal valor, string instruccion) =>
                new(Sac + "BillingPayment",
                    Monto(Cbc + "PaidAmount", valor),
                    new XElement(Cbc + "InstructionID", instruccion));

            var raiz = new XElement(P + "SummaryDocuments",
                new XAttribute(XNamespace.Xmlns + "p", P),
                new XAttribute(XNamespace.Xmlns + "ext", Ext),
                new XAttribute(XNamespace.Xmlns + "cbc", Cbc),
                new XAttribute(XNamespace.Xmlns + "cac", Cac),
                new XAttribute(XNamespace.Xmlns + "sac", Sac),
                new XAttribute(XNamespace.Xmlns + "ds", Ds),

                new XElement(Ext + "UBLExtensions",
                    new XElement(Ext + "UBLExtension",
                        new XElement(Ext + "ExtensionContent"))),

                new XElement(Cbc + "UBLVersionID", "2.0"),
                new XElement(Cbc + "CustomizationID", "1.1"),
                new XElement(Cbc + "ID", id),
                // Según la tabla de la guía: ReferenceDate = fecha de emisión de los documentos,
                // IssueDate = fecha de generación del resumen (los comentarios del ejemplo dicen lo contrario).
                new XElement(Cbc + "ReferenceDate", r.FechaEmision.ToString("yyyy-MM-dd", Cultura)),
                new XElement(Cbc + "IssueDate", r.FechaGeneracion.ToString("yyyy-MM-dd", Cultura)),

                new XElement(Cac + "Signature",
                    new XElement(Cbc + "ID", "S" + id),
                    new XElement(Cac + "SignatoryParty",
                        new XElement(Cac + "PartyIdentification", new XElement(Cbc + "ID", ruc)),
                        new XElement(Cac + "PartyName", new XElement(Cbc + "Name", r.Emisor.RazonSocial))),
                    new XElement(Cac + "DigitalSignatureAttachment",
                        new XElement(Cac + "ExternalReference", new XElement(Cbc + "URI", "#S" + id)))),

                new XElement(Cac + "AccountingSupplierParty",
                    new XElement(Cbc + "CustomerAssignedAccountID", ruc),
                    new XElement(Cbc + "AdditionalAccountID", "6"),
                    new XElement(Cac + "Party",
                        new XElement(Cac + "PartyLegalEntity",
                            new XElement(Cbc + "RegistrationName", r.Emisor.RazonSocial)))));

            var linea = 0;
            foreach (var b in r.Boletas)
            {
                linea++;
                var item = new XElement(Sac + "SummaryDocumentsLine",
                    new XElement(Cbc + "LineID", linea.ToString(Cultura)),
                    new XElement(Cbc + "DocumentTypeCode", "03"),
                    new XElement(Cbc + "ID", $"{b.Serie}-{b.Numero}"));

                // El cliente solo se informa si está identificado
                if (b.ClienteTipoDoc != "0" && !string.IsNullOrWhiteSpace(b.ClienteNumDoc))
                {
                    item.Add(new XElement(Cac + "AccountingCustomerParty",
                        new XElement(Cbc + "CustomerAssignedAccountID", b.ClienteNumDoc),
                        new XElement(Cbc + "AdditionalAccountID", b.ClienteTipoDoc)));
                }

                item.Add(
                    new XElement(Cac + "Status", new XElement(Cbc + "ConditionCode", r.EsBaja ? "3" : "1")),   // 1 = adicionar, 3 = anular
                    Monto(Sac + "TotalAmount", b.Total),
                    Pago(b.TotalGravado, "01"),     // operaciones gravadas
                    Pago(0m, "02"),                 // exoneradas
                    Pago(b.TotalInafecto, "03"),    // inafectas
                    new XElement(Cac + "TaxTotal",
                        Monto(Cbc + "TaxAmount", b.Igv),
                        new XElement(Cac + "TaxSubtotal",
                            Monto(Cbc + "TaxAmount", b.Igv),
                            new XElement(Cac + "TaxCategory",
                                // SUNAT exige la tasa (2992) y valida que el tributo 1000 lleve la tasa oficial del IGV (3504 rechazó 0.00),
                                // aunque la línea sea inafecta: bajo el RUS (tasa 0 en la venta) igual se informa 18.00
                                new XElement(Cbc + "Percent", ((b.IgvPorcentaje > 0m ? b.IgvPorcentaje : TasaIgvOficial) * 100m).ToString("0.00", Cultura)),
                                new XElement(Cac + "TaxScheme",
                                    new XElement(Cbc + "ID", "1000"),
                                    new XElement(Cbc + "Name", "IGV"),
                                    new XElement(Cbc + "TaxTypeCode", "VAT"))))));
                raiz.Add(item);
            }

            return XmlSunat.Serializar(raiz);
        }
    }
}
