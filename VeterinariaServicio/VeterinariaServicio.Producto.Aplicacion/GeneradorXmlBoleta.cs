using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using VeterinariaServicio.Producto.Aplicacion.Dtos;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>
    /// XML UBL 2.1 de la boleta de venta electrónica (tipo 03), según la "Guía de elaboración de documentos
    /// electrónicos XML - Boleta Electrónica UBL 2.1" (v1.0, mayo 2017). Sale SIN firmar: el bloque
    /// ext:ExtensionContent queda vacío para la firma XMLDSig (Fase 2).
    /// Soporta las afectaciones 10 (gravado, con IGV) y 30 (inafecto, Nuevo RUS). Unidad de medida: NIU.
    /// </summary>
    public static class GeneradorXmlBoleta
    {
        private static readonly XNamespace Inv = "urn:oasis:names:specification:ubl:schema:xsd:Invoice-2";
        private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
        private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
        private static readonly XNamespace Ext = "urn:oasis:names:specification:ubl:schema:xsd:CommonExtensionComponents-2";
        private static readonly XNamespace Ds = "http://www.w3.org/2000/09/xmldsig#";

        private const string Gravado = "10";
        private const string Inafecto = "30";

        private static readonly CultureInfo Cultura = CultureInfo.InvariantCulture;

        /// <summary>RUC-03-B001-1 (sin extensión). El correlativo va sin ceros a la izquierda.</summary>
        public static string NombreArchivo(ComprobanteSunatDto c) =>
            $"{c.Emisor.Ruc}-{c.Codigo}-{c.Serie}-{c.Numero}";

        /// <summary>Id de la firma dentro del XML (cac:Signature/cbc:ID y ds:Signature/@Id de la Fase 2).</summary>
        public static string IdFirma(string ruc) => "Signature" + ruc;

        /// <summary>El XML en ISO-8859-1, como pide el manual del programador.</summary>
        public static byte[] Generar(ComprobanteSunatDto c)
        {
            foreach (var i in c.Items)
            {
                if (i.AfectacionIgv != Gravado && i.AfectacionIgv != Inafecto)
                {
                    throw new SunatInvalidoException(
                        $"La línea {i.Item} tiene la afectación '{i.AfectacionIgv}': por ahora solo se genera XML con 10 (gravado) o 30 (inafecto)");
                }
            }

            var moneda = c.Moneda;
            var ruc = c.Emisor.Ruc;

            XElement Monto(XName nombre, decimal valor) =>
                new(nombre, new XAttribute("currencyID", moneda), Dos(valor));

            // Categoría y tributo según el catálogo 05
            XElement Categoria(string afectacion, bool conPorcentaje, string? motivo)
            {
                var gravado = afectacion == Gravado;
                var categoria = new XElement(Cac + "TaxCategory",
                    new XElement(Cbc + "ID",
                        new XAttribute("schemeID", "UN/ECE 5305"),
                        new XAttribute("schemeName", "Tax Category Identifier"),
                        new XAttribute("schemeAgencyName", "United Nations Economic Commission for Europe"),
                        gravado ? "S" : "O"));
                if (conPorcentaje)
                {
                    categoria.Add(new XElement(Cbc + "Percent", (c.IgvPorcentaje * 100).ToString("0.00", Cultura)));
                }
                if (motivo != null)
                {
                    categoria.Add(new XElement(Cbc + "TaxExemptionReasonCode",
                        new XAttribute("listAgencyName", "PE:SUNAT"),
                        new XAttribute("listName", "SUNAT:Codigo de Tipo de Afectación del IGV"),
                        new XAttribute("listURI", "urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo07"),
                        motivo));
                }
                categoria.Add(new XElement(Cac + "TaxScheme",
                    new XElement(Cbc + "ID",
                        new XAttribute("schemeID", "UN/ECE 5153"),
                        new XAttribute("schemeAgencyID", "6"),
                        gravado ? "1000" : "9998"),
                    new XElement(Cbc + "Name", gravado ? "IGV" : "INAFECTO"),
                    new XElement(Cbc + "TaxTypeCode", gravado ? "VAT" : "FRE")));
                return categoria;
            }

            XElement Documento(string tipo, string numero) =>
                new(Cbc + "CompanyID",
                    new XAttribute("schemeID", tipo),
                    new XAttribute("schemeName", "SUNAT:Identificador de Documento de Identidad"),
                    new XAttribute("schemeAgencyName", "PE:SUNAT"),
                    new XAttribute("schemeURI", "urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo06"),
                    numero);

            // ---- Emisor: nombre comercial solo si está declarado en el RUC; domicilio fiscal = 0000
            var emisor = new XElement(Cac + "Party");
            if (!string.IsNullOrWhiteSpace(c.Emisor.NombreComercial))
            {
                emisor.Add(new XElement(Cac + "PartyName", new XElement(Cbc + "Name", c.Emisor.NombreComercial)));
            }
            emisor.Add(new XElement(Cac + "PartyTaxScheme",
                new XElement(Cbc + "RegistrationName", c.Emisor.RazonSocial),
                Documento("6", ruc),
                new XElement(Cac + "RegistrationAddress", new XElement(Cbc + "AddressTypeCode", "0000")),
                new XElement(Cac + "TaxScheme", new XElement(Cbc + "ID", "-"))));

            // ---- Cliente: sin documento (tipo 0) va con guion
            var sinDocumento = c.ClienteTipoDoc == "0" || string.IsNullOrWhiteSpace(c.ClienteNumDoc);
            var cliente = new XElement(Cac + "Party",
                new XElement(Cac + "PartyTaxScheme",
                    new XElement(Cbc + "RegistrationName", c.ClienteNombre),
                    Documento(sinDocumento ? "0" : c.ClienteTipoDoc, sinDocumento ? "-" : c.ClienteNumDoc),
                    new XElement(Cac + "TaxScheme", new XElement(Cbc + "ID", "-"))));

            // ---- Totales de la cabecera
            var impuestos = new XElement(Cac + "TaxTotal", Monto(Cbc + "TaxAmount", c.Igv));
            if (c.TotalGravado > 0)
            {
                impuestos.Add(new XElement(Cac + "TaxSubtotal",
                    Monto(Cbc + "TaxableAmount", c.TotalGravado),
                    Monto(Cbc + "TaxAmount", c.Igv),
                    Categoria(Gravado, false, null)));
            }
            if (c.TotalInafecto > 0)
            {
                impuestos.Add(new XElement(Cac + "TaxSubtotal",
                    Monto(Cbc + "TaxableAmount", c.TotalInafecto),
                    Monto(Cbc + "TaxAmount", 0m),
                    Categoria(Inafecto, false, null)));
            }

            var raiz = new XElement(Inv + "Invoice",
                new XAttribute(XNamespace.Xmlns + "cac", Cac),
                new XAttribute(XNamespace.Xmlns + "cbc", Cbc),
                new XAttribute(XNamespace.Xmlns + "ds", Ds),
                new XAttribute(XNamespace.Xmlns + "ext", Ext),

                new XElement(Ext + "UBLExtensions",
                    new XElement(Ext + "UBLExtension",
                        new XElement(Ext + "ExtensionContent"))),

                new XElement(Cbc + "UBLVersionID", "2.1"),
                new XElement(Cbc + "CustomizationID", "2.0"),
                new XElement(Cbc + "ProfileID",
                    new XAttribute("schemeName", "SUNAT:Identificador de Tipo de Operación"),
                    new XAttribute("schemeAgencyName", "PE:SUNAT"),
                    new XAttribute("schemeURI", "urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo17"),
                    "0101"),
                new XElement(Cbc + "ID", $"{c.Serie}-{c.Numero}"),
                new XElement(Cbc + "IssueDate", c.FechaEmision.ToString("yyyy-MM-dd", Cultura)),
                new XElement(Cbc + "IssueTime", c.HoraEmision.ToString(@"hh\:mm\:ss", Cultura)),
                new XElement(Cbc + "InvoiceTypeCode",
                    new XAttribute("listAgencyName", "PE:SUNAT"),
                    new XAttribute("listName", "SUNAT:Identificador de Tipo de Documento"),
                    new XAttribute("listURI", "urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo01"),
                    c.Codigo),
                new XElement(Cbc + "Note",
                    new XAttribute("languageLocaleID", "1000"), MontoEnLetras.Convertir(c.Total, moneda)),
                new XElement(Cbc + "DocumentCurrencyCode",
                    new XAttribute("listID", "ISO 4217 Alpha"),
                    new XAttribute("listName", "Currency"),
                    new XAttribute("listAgencyName", "United Nations Economic Commission for Europe"),
                    moneda),

                new XElement(Cac + "Signature",
                    new XElement(Cbc + "ID", "IDSign" + ruc),
                    new XElement(Cac + "SignatoryParty",
                        new XElement(Cac + "PartyIdentification", new XElement(Cbc + "ID", ruc)),
                        new XElement(Cac + "PartyName", new XElement(Cbc + "Name", c.Emisor.RazonSocial))),
                    new XElement(Cac + "DigitalSignatureAttachment",
                        new XElement(Cac + "ExternalReference", new XElement(Cbc + "URI", "#" + IdFirma(ruc))))),

                new XElement(Cac + "AccountingSupplierParty", emisor),
                new XElement(Cac + "AccountingCustomerParty", cliente),
                impuestos,
                new XElement(Cac + "LegalMonetaryTotal",
                    Monto(Cbc + "LineExtensionAmount", c.TotalGravado + c.TotalInafecto),
                    Monto(Cbc + "TaxInclusiveAmount", c.Total),
                    Monto(Cbc + "AllowanceTotalAmount", 0m),
                    Monto(Cbc + "PayableAmount", c.Total)));

            foreach (var i in c.Items)
            {
                raiz.Add(new XElement(Cac + "InvoiceLine",
                    new XElement(Cbc + "ID", i.Item.ToString(Cultura)),
                    new XElement(Cbc + "InvoicedQuantity",
                        new XAttribute("unitCode", "NIU"),
                        new XAttribute("unitCodeListID", "UN/ECE rec 20"),
                        new XAttribute("unitCodeListAgencyName", "United Nations Economic Commission for Europe"),
                        i.Cantidad.ToString(Cultura)),
                    Monto(Cbc + "LineExtensionAmount", i.ValorVenta),
                    new XElement(Cac + "PricingReference",
                        new XElement(Cac + "AlternativeConditionPrice",
                            Monto(Cbc + "PriceAmount", i.PrecioUnitario),
                            new XElement(Cbc + "PriceTypeCode",
                                new XAttribute("listName", "SUNAT:Indicador de Tipo de Precio"),
                                new XAttribute("listAgencyName", "PE:SUNAT"),
                                new XAttribute("listURI", "urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo16"),
                                "01"))),
                    new XElement(Cac + "TaxTotal",
                        Monto(Cbc + "TaxAmount", i.Igv),
                        new XElement(Cac + "TaxSubtotal",
                            Monto(Cbc + "TaxAmount", i.Igv),
                            Categoria(i.AfectacionIgv, true, i.AfectacionIgv))),
                    new XElement(Cac + "Item",
                        new XElement(Cbc + "Description", i.Descripcion),
                        new XElement(Cac + "SellersItemIdentification", new XElement(Cbc + "ID", i.IdProducto))),
                    new XElement(Cac + "Price",
                        // Valor unitario sin IGV: hasta 4 decimales (SUNAT admite hasta 10)
                        new XElement(Cbc + "PriceAmount", new XAttribute("currencyID", moneda),
                            i.ValorUnitario.ToString("0.00##", Cultura)))));
            }

            return XmlSunat.Serializar(raiz);
        }

        private static string Dos(decimal valor) => valor.ToString("0.00", Cultura);
    }

    /// <summary>Escritura común de los XML de SUNAT: ISO-8859-1 con la declaración que muestran las guías.</summary>
    internal static class XmlSunat
    {
        public static byte[] Serializar(XElement raiz)
        {
            var codificacion = Encoding.Latin1;
            using var ms = new MemoryStream();
            var cabecera = codificacion.GetBytes("<?xml version=\"1.0\" encoding=\"ISO-8859-1\" standalone=\"no\"?>\n");
            ms.Write(cabecera, 0, cabecera.Length);

            using (var w = XmlWriter.Create(ms, new XmlWriterSettings
            {
                Indent = true,
                Encoding = codificacion,
                OmitXmlDeclaration = true
            }))
            {
                raiz.Save(w);
            }
            return ms.ToArray();
        }
    }
}
