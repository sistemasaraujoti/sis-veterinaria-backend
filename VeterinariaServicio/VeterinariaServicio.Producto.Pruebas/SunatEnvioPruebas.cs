using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using VeterinariaServicio.Producto.Aplicacion;

namespace VeterinariaServicio.Producto.Pruebas
{
    /// <summary>Fase 2: firma XMLDSig, ZIP, mensajes SOAP y lectura del CDR (sin llamar a SUNAT).</summary>
    public class SunatEnvioPruebas
    {
        private static readonly XNamespace Ds = "http://www.w3.org/2000/09/xmldsig#";
        private static readonly XNamespace Ext = "urn:oasis:names:specification:ubl:schema:xsd:CommonExtensionComponents-2";

        private static FirmadorXml Firmador()
        {
            var carpeta = Path.Combine(Path.GetTempPath(), "cert-pruebas-" + Guid.NewGuid().ToString("N"));
            return new FirmadorXml(new SunatOpciones { CarpetaCertificados = carpeta });
        }

        private static byte[] Boleta() => GeneradorXmlBoleta.Generar(SunatXmlPruebas.BoletaRus());
        private static byte[] Resumen() => GeneradorXmlResumen.Generar(SunatXmlPruebas.ResumenRus());

        [Fact]
        public void Boleta_firmada_verifica_y_va_en_ExtensionContent()
        {
            var firmado = Firmador().Firmar(Boleta(), "10123456789");

            Assert.True(FirmadorXml.Verificar(firmado.Contenido));
            var doc = XDocument.Parse(Encoding.Latin1.GetString(firmado.Contenido));
            var firma = doc.Root!.Element(Ext + "UBLExtensions")!.Element(Ext + "UBLExtension")!
                .Element(Ext + "ExtensionContent")!.Element(Ds + "Signature");
            Assert.NotNull(firma);
            Assert.NotEmpty(firmado.Hash);
            // el Id de la firma es el de la URI de cac:Signature
            Assert.Equal("Signature10123456789", (string?)firma!.Attribute("Id"));
        }

        [Fact]
        public void Resumen_firmado_verifica_y_usa_el_id_de_su_cac_Signature()
        {
            var firmado = Firmador().Firmar(Resumen(), "10123456789");

            Assert.True(FirmadorXml.Verificar(firmado.Contenido));
            var doc = XDocument.Parse(Encoding.Latin1.GetString(firmado.Contenido));
            var firma = doc.Descendants(Ds + "Signature").Single();
            Assert.StartsWith("SRC-", (string?)firma.Attribute("Id"));
        }

        [Fact]
        public void La_firma_conserva_la_codificacion_ISO_8859_1()
        {
            var firmado = Firmador().Firmar(Boleta(), "10123456789");
            var texto = Encoding.Latin1.GetString(firmado.Contenido);

            Assert.StartsWith("<?xml version=\"1.0\" encoding=\"ISO-8859-1\"", texto);
            Assert.Contains("PEREZ NUÑEZ JUAN", texto); // la Ñ sigue siendo un solo byte latin1
        }

        [Fact]
        public void Cambiar_un_dato_despues_de_firmar_invalida_la_firma()
        {
            var firmado = Firmador().Firmar(Boleta(), "10123456789");
            var alterado = Encoding.Latin1.GetBytes(
                Encoding.Latin1.GetString(firmado.Contenido).Replace("71.00", "99.00"));

            Assert.False(FirmadorXml.Verificar(alterado));
        }

        [Fact]
        public void El_certificado_de_prueba_lleva_el_RUC_en_el_OU_y_se_reutiliza()
        {
            var carpeta = Path.Combine(Path.GetTempPath(), "cert-pruebas-" + Guid.NewGuid().ToString("N"));
            var opciones = new SunatOpciones { CarpetaCertificados = carpeta };

            var primera = new FirmadorXml(opciones).Firmar(Boleta(), "10123456789");
            Assert.True(File.Exists(Path.Combine(carpeta, "prueba-10123456789.pfx")));

            // otra instancia lee el mismo .pfx
            var segunda = new FirmadorXml(opciones).Firmar(Boleta(), "10123456789");
            var subject = (string)XDocument.Parse(Encoding.Latin1.GetString(segunda.Contenido))
                .Descendants(Ds + "X509SubjectName").Single();
            Assert.Contains("OU=10123456789", subject);
            Assert.True(FirmadorXml.Verificar(primera.Contenido));
        }

        [Fact]
        public void Resumen_lleva_la_tasa_del_IGV_en_cada_linea_error_2992()
        {
            var r = SunatXmlPruebas.ResumenRus();
            r.Boletas[1].IgvPorcentaje = 0.18m; // una línea con IGV, la otra bajo RUS (0)
            var doc = XDocument.Parse(Encoding.Latin1.GetString(GeneradorXmlResumen.Generar(r)));
            XNamespace cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
            XNamespace cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";

            var tasas = doc.Descendants(cac + "TaxCategory").Select(c => (string?)c.Element(cbc + "Percent")).ToList();
            Assert.Equal(new[] { "18.00", "18.00" }, tasas); // RUS (tasa 0) también informa 18.00: SUNAT rechazó 0.00 con 3504
            // Percent va antes de TaxScheme (orden del esquema UBL)
            Assert.Equal("Percent", doc.Descendants(cac + "TaxCategory").First().Elements().First().Name.LocalName);
        }

        [Fact]
        public void Zip_contiene_solo_el_xml_con_el_nombre_dado()
        {
            var zip = CdrSunat.Comprimir("10123456789-RC-20261024-1.xml", Encoding.Latin1.GetBytes("<a/>"));

            using var archivo = new ZipArchive(new MemoryStream(zip));
            var entrada = Assert.Single(archivo.Entries);
            Assert.Equal("10123456789-RC-20261024-1.xml", entrada.Name);
        }

        [Fact]
        public void SendSummary_lleva_usuario_clave_nombre_y_zip_en_base64()
        {
            var sobre = SunatSoap.SendSummary("10123456789MODDATOS", "moddatos", "x.zip", new byte[] { 1, 2, 3 });
            var doc = XDocument.Parse(sobre);

            string Texto(string nombre) => doc.Descendants().First(e => e.Name.LocalName == nombre).Value;
            Assert.Equal("10123456789MODDATOS", Texto("Username"));
            Assert.Equal("moddatos", Texto("Password"));
            Assert.Equal("x.zip", Texto("fileName"));
            Assert.Equal(Convert.ToBase64String(new byte[] { 1, 2, 3 }), Texto("contentFile"));
            Assert.Equal("http://service.sunat.gob.pe",
                doc.Descendants().First(e => e.Name.LocalName == "sendSummary").Name.NamespaceName);
        }

        [Fact]
        public void Usuario_con_caracteres_especiales_se_escapa()
        {
            var sobre = SunatSoap.GetStatus("a&b", "<x>", "123");
            var doc = XDocument.Parse(sobre); // si no se escapara, no parsearía
            Assert.Equal("<x>", doc.Descendants().First(e => e.Name.LocalName == "Password").Value);
        }

        [Fact]
        public void Lee_el_ticket_de_la_respuesta()
        {
            const string r = "<S:Envelope xmlns:S=\"http://schemas.xmlsoap.org/soap/envelope/\"><S:Body>" +
                "<ns2:sendSummaryResponse xmlns:ns2=\"http://service.sunat.gob.pe\"><ticket>201100000011227</ticket>" +
                "</ns2:sendSummaryResponse></S:Body></S:Envelope>";

            Assert.Equal("201100000011227", SunatSoap.LeerTicket(r));
        }

        [Fact]
        public void Un_Fault_se_convierte_en_excepcion_con_el_codigo_de_SUNAT()
        {
            const string r = "<soap-env:Envelope xmlns:soap-env=\"http://schemas.xmlsoap.org/soap/envelope/\"><soap-env:Body>" +
                "<soap-env:Fault><faultcode>soap-env:Client.0111</faultcode><faultstring>No tiene el perfil para enviar comprobantes</faultstring>" +
                "</soap-env:Fault></soap-env:Body></soap-env:Envelope>";

            var ex = Assert.Throws<SunatServicioException>(() => SunatSoap.LeerTicket(r));
            Assert.Equal("0111", ex.Codigo);
            Assert.Contains("perfil", ex.Message);
        }

        [Fact]
        public void Lee_el_estado_con_su_contenido()
        {
            var cdr = new byte[] { 9, 8, 7 };
            var r = "<S:Envelope xmlns:S=\"http://schemas.xmlsoap.org/soap/envelope/\"><S:Body>" +
                "<ns2:getStatusResponse xmlns:ns2=\"http://service.sunat.gob.pe\"><status><content>" +
                Convert.ToBase64String(cdr) + "</content><statusCode>0</statusCode></status>" +
                "</ns2:getStatusResponse></S:Body></S:Envelope>";

            var (codigo, contenido) = SunatSoap.LeerEstado(r);
            Assert.Equal("0", codigo);
            Assert.Equal(cdr, contenido);
        }

        [Fact]
        public void Estado_en_proceso_no_trae_contenido()
        {
            const string r = "<S:Envelope xmlns:S=\"http://schemas.xmlsoap.org/soap/envelope/\"><S:Body>" +
                "<ns2:getStatusResponse xmlns:ns2=\"http://service.sunat.gob.pe\"><status><statusCode>98</statusCode></status>" +
                "</ns2:getStatusResponse></S:Body></S:Envelope>";

            var (codigo, contenido) = SunatSoap.LeerEstado(r);
            Assert.Equal("98", codigo);
            Assert.Null(contenido);
        }

        [Fact]
        public void Lee_codigo_y_descripcion_del_CDR()
        {
            const string cdr = "<ar:ApplicationResponse xmlns:ar=\"urn:oasis:names:specification:ubl:schema:xsd:ApplicationResponse-2\" " +
                "xmlns:cac=\"urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2\" " +
                "xmlns:cbc=\"urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2\">" +
                "<cbc:ID>1</cbc:ID><cac:DocumentResponse><cac:Response><cbc:ReferenceID>RC-20261024-1</cbc:ReferenceID>" +
                "<cbc:ResponseCode>0</cbc:ResponseCode><cbc:Description>El Resumen diario RC-20261024-1 ha sido aceptado</cbc:Description>" +
                "</cac:Response></cac:DocumentResponse></ar:ApplicationResponse>";
            var zip = CdrSunat.Comprimir("R-10123456789-RC-20261024-1.xml", Encoding.UTF8.GetBytes(cdr));

            var (codigo, descripcion) = CdrSunat.Leer(zip);
            Assert.Equal("0", codigo);
            Assert.Equal("El Resumen diario RC-20261024-1 ha sido aceptado", descripcion);
        }
    }
}
