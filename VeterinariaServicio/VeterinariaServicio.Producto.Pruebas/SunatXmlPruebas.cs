using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Dtos;

namespace VeterinariaServicio.Producto.Pruebas
{
    /// <summary>
    /// Fact que se omite si los XSD oficiales de UBL 2.1 no están disponibles
    /// (no se versionan en el repositorio: ver README, sección "Pruebas").
    /// </summary>
    public sealed class FactSiHayXsdAttribute : FactAttribute
    {
        public FactSiHayXsdAttribute()
        {
            if (!SunatXmlPruebas.HayXsd())
                Skip = "Faltan los XSD de UBL 2.1 (Documentos-SUNAT/UBL-2.1-OASIS/xsd/maindoc).";
        }
    }

    public class SunatXmlPruebas
    {
        private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
        private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
        private static readonly XNamespace Ext = "urn:oasis:names:specification:ubl:schema:xsd:CommonExtensionComponents-2";
        private static readonly XNamespace Ds = "http://www.w3.org/2000/09/xmldsig#";
        private static readonly XNamespace Sac = "urn:sunat:names:specification:ubl:peru:schema:xsd:SunatAggregateComponents-1";

        private static EmisorSunatDto Emisor() => new()
        {
            Ruc = "10123456789",
            RazonSocial = "PEREZ NUÑEZ JUAN",
            NombreComercial = "VETERINARIA MI MASCOTA"
        };

        // Boleta de 2 x S/ 35.50 = S/ 71.00 bajo el Nuevo RUS (sin IGV, afectación 30)
        internal static ComprobanteSunatDto BoletaRus() => new()
        {
            IdVenta = 1, Codigo = "03", Serie = "B001", Numero = 1,
            FechaEmision = new DateTime(2026, 10, 23), HoraEmision = new TimeSpan(10, 30, 5),
            Moneda = "PEN", IgvPorcentaje = 0m,
            TotalGravado = 0m, TotalInafecto = 71.00m, Igv = 0m, Total = 71.00m, Estado = "E",
            ClienteTipoDoc = "0", ClienteNumDoc = "0", ClienteNombre = "CLIENTES VARIOS",
            Emisor = Emisor(),
            Items =
            {
                new ComprobanteSunatItemDto
                {
                    Item = 1, IdProducto = "COLLAR01", Descripcion = "Collar para perro \"M\"", Cantidad = 2,
                    PrecioUnitario = 35.50m, ValorUnitario = 35.50m, ValorVenta = 71.00m, Igv = 0m, AfectacionIgv = "30"
                }
            }
        };

        // La misma venta con IGV 18% (régimen general): base 60.17, IGV 10.83
        private static ComprobanteSunatDto BoletaGravada()
        {
            var c = BoletaRus();
            c.IgvPorcentaje = 0.18m; c.TotalGravado = 60.17m; c.TotalInafecto = 0m; c.Igv = 10.83m;
            c.ClienteTipoDoc = "1"; c.ClienteNumDoc = "12345678"; c.ClienteNombre = "PAZOS ATOCHE LUANA";
            c.Items[0].ValorUnitario = 30.0847m; c.Items[0].ValorVenta = 60.17m; c.Items[0].Igv = 10.83m;
            c.Items[0].AfectacionIgv = "10";
            return c;
        }

        private static XDocument Leer(byte[] xml)
        {
            using var ms = new MemoryStream(xml);
            return XDocument.Load(ms);
        }

        // ---------------------------------------------------------------
        // Validación contra los XSD oficiales de UBL 2.1 (OASIS)
        // ---------------------------------------------------------------
        internal static bool HayXsd()
        {
            for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
                if (Directory.Exists(Path.Combine(dir.FullName, "Documentos-SUNAT", "UBL-2.1-OASIS", "xsd", "maindoc")))
                    return true;
            return false;
        }

        private static string CarpetaXsd()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                var candidata = Path.Combine(dir.FullName, "Documentos-SUNAT", "UBL-2.1-OASIS", "xsd", "maindoc");
                if (Directory.Exists(candidata)) return candidata;
                dir = dir.Parent;
            }
            throw new DirectoryNotFoundException(
                "No se encontró Documentos-SUNAT\\UBL-2.1-OASIS\\xsd\\maindoc subiendo desde " + AppContext.BaseDirectory);
        }

        private static List<string> Validar(byte[] xml)
        {
            // ext:UBLExtensions va vacío hasta la firma (Fase 2) y el XSD exige una firma completa dentro:
            // se valida el resto del documento sin ese bloque.
            var doc = Leer(xml);
            doc.Root!.Element(Ext + "UBLExtensions")!.Remove();

            var esquemas = new XmlSchemaSet { XmlResolver = new XmlUrlResolver() };

            // El esquema de xmldsig trae un DOCTYPE: .NET lo prohíbe por defecto, así que se carga aparte.
            var dsig = Path.GetFullPath(Path.Combine(CarpetaXsd(), "..", "common", "UBL-xmldsig-core-schema-2.1.xsd"));
            using (var lector = XmlReader.Create(dsig, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Parse,
                XmlResolver = new XmlUrlResolver()
            }))
            {
                esquemas.Add(Ds.NamespaceName, lector);
            }

            esquemas.Add("urn:oasis:names:specification:ubl:schema:xsd:Invoice-2",
                Path.Combine(CarpetaXsd(), "UBL-Invoice-2.1.xsd"));
            esquemas.Compile();

            var errores = new List<string>();
            doc.Validate(esquemas, (_, e) => errores.Add($"{e.Severity}: {e.Message}"));
            return errores;
        }

        [FactSiHayXsd]
        public void BoletaRus_cumple_el_XSD_de_UBL_21()
        {
            Assert.Empty(Validar(GeneradorXmlBoleta.Generar(BoletaRus())));
        }

        [FactSiHayXsd]
        public void BoletaGravada_cumple_el_XSD_de_UBL_21()
        {
            Assert.Empty(Validar(GeneradorXmlBoleta.Generar(BoletaGravada())));
        }

        [FactSiHayXsd]
        public void El_validador_XSD_detecta_un_XML_mal_armado()
        {
            // Control de la prueba anterior: si el validador no detectara errores, pasaría siempre.
            var doc = Leer(GeneradorXmlBoleta.Generar(BoletaRus()));
            doc.Root!.Element(Cbc + "UBLVersionID")!.Remove();
            doc.Root!.Element(Cac + "LegalMonetaryTotal")!.Remove();
            var ms = new MemoryStream();
            doc.Save(ms);

            Assert.NotEmpty(Validar(ms.ToArray()));
        }

        // ---------------------------------------------------------------
        // Contenido de la boleta
        // ---------------------------------------------------------------
        [Fact]
        public void BoletaRus_declara_todo_como_inafecto_sin_IGV()
        {
            var doc = Leer(GeneradorXmlBoleta.Generar(BoletaRus()));
            var raiz = doc.Root!;

            // Cabecera: un solo subtotal, inafecto (O / 9998 / INAFECTO / FRE), IGV 0.00
            var cabecera = raiz.Element(Cac + "TaxTotal")!;
            Assert.Equal("0.00", cabecera.Element(Cbc + "TaxAmount")!.Value);
            var sub = Assert.Single(cabecera.Elements(Cac + "TaxSubtotal"));
            Assert.Equal("71.00", sub.Element(Cbc + "TaxableAmount")!.Value);
            Assert.Equal("O", sub.Descendants(Cbc + "ID").First().Value);
            Assert.Equal("9998", sub.Element(Cac + "TaxCategory")!.Element(Cac + "TaxScheme")!.Element(Cbc + "ID")!.Value);
            Assert.Equal("FRE", sub.Descendants(Cbc + "TaxTypeCode").Single().Value);

            var total = raiz.Element(Cac + "LegalMonetaryTotal")!;
            Assert.Equal("71.00", total.Element(Cbc + "LineExtensionAmount")!.Value);
            Assert.Equal("71.00", total.Element(Cbc + "PayableAmount")!.Value);

            // Línea: afectación 30, sin IGV
            var linea = raiz.Element(Cac + "InvoiceLine")!;
            Assert.Equal("30", linea.Descendants(Cbc + "TaxExemptionReasonCode").Single().Value);
            Assert.Equal("0.00", linea.Element(Cac + "TaxTotal")!.Element(Cbc + "TaxAmount")!.Value);
            Assert.Equal("NIU", linea.Element(Cbc + "InvoicedQuantity")!.Attribute("unitCode")!.Value);
            Assert.Equal("35.50", linea.Element(Cac + "Price")!.Element(Cbc + "PriceAmount")!.Value);
        }

        [Fact]
        public void BoletaGravada_declara_IGV_18()
        {
            var raiz = Leer(GeneradorXmlBoleta.Generar(BoletaGravada())).Root!;

            var cabecera = raiz.Element(Cac + "TaxTotal")!;
            Assert.Equal("10.83", cabecera.Element(Cbc + "TaxAmount")!.Value);
            var sub = Assert.Single(cabecera.Elements(Cac + "TaxSubtotal"));
            Assert.Equal("60.17", sub.Element(Cbc + "TaxableAmount")!.Value);
            Assert.Equal("S", sub.Descendants(Cbc + "ID").First().Value);
            Assert.Equal("VAT", sub.Descendants(Cbc + "TaxTypeCode").Single().Value);

            var total = raiz.Element(Cac + "LegalMonetaryTotal")!;
            Assert.Equal("60.17", total.Element(Cbc + "LineExtensionAmount")!.Value);
            Assert.Equal("71.00", total.Element(Cbc + "TaxInclusiveAmount")!.Value);

            var linea = raiz.Element(Cac + "InvoiceLine")!;
            Assert.Equal("10", linea.Descendants(Cbc + "TaxExemptionReasonCode").Single().Value);
            Assert.Equal("18.00", linea.Descendants(Cbc + "Percent").Single().Value);
            Assert.Equal("30.0847", linea.Element(Cac + "Price")!.Element(Cbc + "PriceAmount")!.Value);
        }

        [Fact]
        public void Boleta_lleva_los_datos_de_identificacion()
        {
            var raiz = Leer(GeneradorXmlBoleta.Generar(BoletaRus())).Root!;

            Assert.Equal("2.1", raiz.Element(Cbc + "UBLVersionID")!.Value);
            Assert.Equal("2.0", raiz.Element(Cbc + "CustomizationID")!.Value);
            Assert.Equal("B001-1", raiz.Element(Cbc + "ID")!.Value);
            Assert.Equal("2026-10-23", raiz.Element(Cbc + "IssueDate")!.Value);
            Assert.Equal("10:30:05", raiz.Element(Cbc + "IssueTime")!.Value);
            Assert.Equal("03", raiz.Element(Cbc + "InvoiceTypeCode")!.Value);
            Assert.Equal("PEN", raiz.Element(Cbc + "DocumentCurrencyCode")!.Value);
            Assert.Equal("SON SETENTA Y UNO CON 00/100 SOLES", raiz.Element(Cbc + "Note")!.Value);

            // Emisor: RUC con tipo 6 y domicilio fiscal 0000 (sin ubigeo)
            var emisor = raiz.Element(Cac + "AccountingSupplierParty")!.Element(Cac + "Party")!;
            Assert.Equal("VETERINARIA MI MASCOTA", emisor.Element(Cac + "PartyName")!.Element(Cbc + "Name")!.Value);
            var fiscal = emisor.Element(Cac + "PartyTaxScheme")!;
            Assert.Equal("PEREZ NUÑEZ JUAN", fiscal.Element(Cbc + "RegistrationName")!.Value);
            Assert.Equal("6", fiscal.Element(Cbc + "CompanyID")!.Attribute("schemeID")!.Value);
            Assert.Equal("10123456789", fiscal.Element(Cbc + "CompanyID")!.Value);
            Assert.Equal("0000", fiscal.Descendants(Cbc + "AddressTypeCode").Single().Value);

            // Cliente sin documento: tipo 0 y guion
            var cliente = raiz.Element(Cac + "AccountingCustomerParty")!.Descendants(Cbc + "CompanyID").Single();
            Assert.Equal("0", cliente.Attribute("schemeID")!.Value);
            Assert.Equal("-", cliente.Value);
        }

        [Fact]
        public void Boleta_sin_nombre_comercial_omite_PartyName()
        {
            var c = BoletaRus();
            c.Emisor.NombreComercial = null;
            var emisor = Leer(GeneradorXmlBoleta.Generar(c)).Root!
                .Element(Cac + "AccountingSupplierParty")!.Element(Cac + "Party")!;
            Assert.Null(emisor.Element(Cac + "PartyName"));
        }

        [Fact]
        public void Boleta_sale_en_ISO_8859_1_con_la_declaracion_de_las_guias()
        {
            var bytes = GeneradorXmlBoleta.Generar(BoletaRus());
            var texto = Encoding.Latin1.GetString(bytes);

            Assert.StartsWith("<?xml version=\"1.0\" encoding=\"ISO-8859-1\" standalone=\"no\"?>", texto);
            // La Ñ ocupa un solo byte (0xD1) en ISO-8859-1
            Assert.Contains((byte)0xD1, bytes);
            Assert.Contains("PEREZ NUÑEZ JUAN", texto);
        }

        [Theory]
        [InlineData("20")]
        [InlineData("31")]
        public void Boleta_rechaza_afectaciones_no_soportadas(string afectacion)
        {
            var c = BoletaRus();
            c.Items[0].AfectacionIgv = afectacion;
            var ex = Assert.Throws<SunatInvalidoException>(() => GeneradorXmlBoleta.Generar(c));
            Assert.Contains($"afectación '{afectacion}'", ex.Message);
        }

        [Fact]
        public void NombreArchivo_es_RUC_03_serie_numero_sin_ceros()
        {
            Assert.Equal("10123456789-03-B001-1", GeneradorXmlBoleta.NombreArchivo(BoletaRus()));
        }

        // ---------------------------------------------------------------
        // Monto en letras (leyenda 1000)
        // ---------------------------------------------------------------
        [Theory]
        [InlineData(71.00, "SON SETENTA Y UNO CON 00/100 SOLES")]
        [InlineData(118.00, "SON CIENTO DIECIOCHO CON 00/100 SOLES")]
        [InlineData(100.00, "SON CIEN CON 00/100 SOLES")]
        [InlineData(0.50, "SON CERO CON 50/100 SOLES")]
        [InlineData(1660.60, "SON MIL SEISCIENTOS SESENTA CON 60/100 SOLES")]
        [InlineData(21000.00, "SON VEINTIUN MIL CON 00/100 SOLES")]
        [InlineData(31001.05, "SON TREINTA Y UN MIL UNO CON 05/100 SOLES")]
        [InlineData(1000000.00, "SON UN MILLON CON 00/100 SOLES")]
        [InlineData(2500000.99, "SON DOS MILLONES QUINIENTOS MIL CON 99/100 SOLES")]
        public void MontoEnLetras_convierte_bien(double monto, string esperado)
        {
            Assert.Equal(esperado, MontoEnLetras.Convertir((decimal)monto, "PEN"));
        }

        // ---------------------------------------------------------------
        // Resumen Diario (sin XSD: el esquema SummaryDocuments de SUNAT no se pudo conseguir)
        // ---------------------------------------------------------------
        internal static ResumenDiarioDto ResumenRus() => new()
        {
            Emisor = Emisor(),
            FechaEmision = new DateTime(2026, 10, 23),
            FechaGeneracion = new DateTime(2026, 10, 24),
            Correlativo = 1,
            Boletas =
            {
                new ResumenBoletaDto
                {
                    Serie = "B001", Numero = 1, ClienteTipoDoc = "0", ClienteNumDoc = "0",
                    Total = 71.00m, TotalGravado = 0m, TotalInafecto = 71.00m, Igv = 0m
                },
                new ResumenBoletaDto
                {
                    Serie = "B001", Numero = 2, ClienteTipoDoc = "1", ClienteNumDoc = "12345678",
                    Total = 15.50m, TotalGravado = 0m, TotalInafecto = 15.50m, Igv = 0m
                }
            }
        };

        [Fact]
        public void Resumen_tiene_nombre_id_y_fechas_de_la_guia()
        {
            var r = ResumenRus();
            Assert.Equal("RC-20261024-1", GeneradorXmlResumen.Id(r));
            Assert.Equal("10123456789-RC-20261024-1", GeneradorXmlResumen.NombreArchivo(r));

            var raiz = Leer(GeneradorXmlResumen.Generar(r)).Root!;
            Assert.Equal("SummaryDocuments", raiz.Name.LocalName);
            Assert.Equal("urn:sunat:names:specification:ubl:peru:schema:xsd:SummaryDocuments-1", raiz.Name.NamespaceName);
            Assert.Equal("RC-20261024-1", raiz.Element(Cbc + "ID")!.Value);
            Assert.Equal("2026-10-23", raiz.Element(Cbc + "ReferenceDate")!.Value);   // emisión de las boletas
            Assert.Equal("2026-10-24", raiz.Element(Cbc + "IssueDate")!.Value);       // generación del resumen
            Assert.Equal("10123456789",
                raiz.Element(Cac + "AccountingSupplierParty")!.Element(Cbc + "CustomerAssignedAccountID")!.Value);
        }

        [Fact]
        public void Resumen_de_baja_marca_las_boletas_con_ConditionCode_3()
        {
            var r = ResumenRus();
            r.EsBaja = true;
            var lineas = Leer(GeneradorXmlResumen.Generar(r)).Root!.Elements(Sac + "SummaryDocumentsLine").ToList();
            Assert.Equal(2, lineas.Count);
            Assert.All(lineas, l => Assert.Equal("3", l.Element(Cac + "Status")!.Element(Cbc + "ConditionCode")!.Value));
        }

        [Fact]
        public void Resumen_lista_las_boletas_como_inafectas()
        {
            var raiz = Leer(GeneradorXmlResumen.Generar(ResumenRus())).Root!;
            var lineas = raiz.Elements(Sac + "SummaryDocumentsLine").ToList();
            Assert.Equal(2, lineas.Count);

            var primera = lineas[0];
            Assert.Equal("1", primera.Element(Cbc + "LineID")!.Value);
            Assert.Equal("03", primera.Element(Cbc + "DocumentTypeCode")!.Value);
            Assert.Equal("B001-1", primera.Element(Cbc + "ID")!.Value);
            Assert.Equal("1", primera.Element(Cac + "Status")!.Element(Cbc + "ConditionCode")!.Value);
            Assert.Equal("71.00", primera.Element(Sac + "TotalAmount")!.Value);
            Assert.Null(primera.Element(Cac + "AccountingCustomerParty"));    // cliente sin documento: no se informa

            var pagos = primera.Elements(Sac + "BillingPayment")
                .ToDictionary(p => p.Element(Cbc + "InstructionID")!.Value, p => p.Element(Cbc + "PaidAmount")!.Value);
            Assert.Equal("0.00", pagos["01"]);     // gravadas
            Assert.Equal("0.00", pagos["02"]);     // exoneradas
            Assert.Equal("71.00", pagos["03"]);    // inafectas
            Assert.Equal("0.00", primera.Element(Cac + "TaxTotal")!.Element(Cbc + "TaxAmount")!.Value);

            // La segunda boleta sí lleva cliente identificado (DNI = tipo 1)
            var cliente = lineas[1].Element(Cac + "AccountingCustomerParty")!;
            Assert.Equal("12345678", cliente.Element(Cbc + "CustomerAssignedAccountID")!.Value);
            Assert.Equal("1", cliente.Element(Cbc + "AdditionalAccountID")!.Value);
        }
    }
}
