using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Xml;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class XmlFirmado
    {
        public byte[] Contenido { get; set; } = Array.Empty<byte>();
        /// <summary>DigestValue de la firma (base64).</summary>
        public string Hash { get; set; } = string.Empty;
    }

    /// <summary>
    /// Firma XMLDSig (enveloped, C14N, RSA-SHA256) dentro de ext:UBLExtensions/ext:UBLExtension/ext:ExtensionContent,
    /// como pide el manual del programador (sección 3). El XML conserva su codificación ISO-8859-1.
    /// El certificado es de PRUEBA y autofirmado (RUC en el OU): el ambiente beta no exige uno registrado.
    /// Para producción hay que cambiarlo por el certificado digital real registrado en SOL.
    /// </summary>
    public class FirmadorXml
    {
        private const string UriRsaSha256 = "http://www.w3.org/2001/04/xmldsig-more#rsa-sha256";
        private const string UriSha256 = "http://www.w3.org/2001/04/xmlenc#sha256";
        private const string NsExt = "urn:oasis:names:specification:ubl:schema:xsd:CommonExtensionComponents-2";
        private const string NsCac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
        private const string NsCbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

        private readonly SunatOpciones _opciones;
        private readonly object _candado = new();
        private readonly Dictionary<string, X509Certificate2> _certificados = new();

        public FirmadorXml(SunatOpciones opciones)
        {
            _opciones = opciones;
        }

        public XmlFirmado Firmar(byte[] xml, string ruc)
        {
            var certificado = ObtenerCertificado(ruc);

            var doc = new XmlDocument { PreserveWhitespace = true };
            using (var entrada = new MemoryStream(xml))
            {
                doc.Load(entrada);
            }

            var ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("ext", NsExt);
            ns.AddNamespace("cac", NsCac);
            ns.AddNamespace("cbc", NsCbc);

            var contenido = doc.SelectSingleNode("/*/ext:UBLExtensions/ext:UBLExtension/ext:ExtensionContent", ns)
                ?? throw new InvalidOperationException("El XML no tiene ext:ExtensionContent donde ubicar la firma");

            // La referencia cac:Signature/.../URI (#Id) debe apuntar al Id de ds:Signature.
            var uri = doc.SelectSingleNode(
                    "/*/cac:Signature/cac:DigitalSignatureAttachment/cac:ExternalReference/cbc:URI", ns)?.InnerText
                ?? throw new InvalidOperationException("El XML no tiene cac:Signature con su URI");

            using var rsa = certificado.GetRSAPrivateKey()
                ?? throw new InvalidOperationException("El certificado no tiene clave privada RSA");

            var firmado = new SignedXml(doc) { SigningKey = rsa };
            firmado.Signature.Id = uri.TrimStart('#');
            firmado.SignedInfo!.CanonicalizationMethod = SignedXml.XmlDsigC14NTransformUrl;
            firmado.SignedInfo.SignatureMethod = UriRsaSha256;

            var referencia = new Reference("") { DigestMethod = UriSha256 };
            referencia.AddTransform(new XmlDsigEnvelopedSignatureTransform());
            firmado.AddReference(referencia);

            var datosX509 = new KeyInfoX509Data(certificado);
            datosX509.AddSubjectName(certificado.Subject);
            var info = new KeyInfo();
            info.AddClause(datosX509);
            firmado.KeyInfo = info;

            firmado.ComputeSignature();

            contenido.RemoveAll();
            contenido.AppendChild(doc.ImportNode(firmado.GetXml(), true));

            using var salida = new MemoryStream();
            doc.Save(salida); // usa la codificación de la declaración (ISO-8859-1)

            return new XmlFirmado
            {
                Contenido = salida.ToArray(),
                Hash = Convert.ToBase64String(referencia.DigestValue!)
            };
        }

        /// <summary>Verifica la firma de un XML ya firmado (lo usan las pruebas).</summary>
        public static bool Verificar(byte[] xmlFirmado)
        {
            var doc = new XmlDocument { PreserveWhitespace = true };
            using (var entrada = new MemoryStream(xmlFirmado))
            {
                doc.Load(entrada);
            }
            var nodo = doc.GetElementsByTagName("Signature", SignedXml.XmlDsigNamespaceUrl);
            if (nodo.Count != 1)
            {
                return false;
            }
            var firmado = new SignedXml(doc);
            firmado.LoadXml((XmlElement)nodo[0]!);
            return firmado.CheckSignature();
        }

        private X509Certificate2 ObtenerCertificado(string ruc)
        {
            lock (_candado)
            {
                if (_certificados.TryGetValue(ruc, out var existente))
                {
                    return existente;
                }

                var ruta = Path.Combine(_opciones.CarpetaCertificados, $"prueba-{ruc}.pfx");
                X509Certificate2 certificado;

                if (File.Exists(ruta))
                {
                    certificado = X509CertificateLoader.LoadPkcs12FromFile(ruta, _opciones.ClaveCertificado);
                }
                else
                {
                    using var rsa = RSA.Create(2048);
                    var solicitud = new CertificateRequest(
                        $"CN=CERTIFICADO DE PRUEBA {ruc}, OU={ruc}, O=PRUEBA BETA, C=PE",
                        rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                    using var autofirmado = solicitud.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(2));
                    var pfx = autofirmado.Export(X509ContentType.Pfx, _opciones.ClaveCertificado);
                    try
                    {
                        Directory.CreateDirectory(_opciones.CarpetaCertificados);
                        File.WriteAllBytes(ruta, pfx);
                    }
                    catch (IOException) { } // sin disco escribible se regenera en cada arranque: no importa en el beta
                    catch (UnauthorizedAccessException) { }
                    certificado = X509CertificateLoader.LoadPkcs12(pfx, _opciones.ClaveCertificado);
                }

                _certificados[ruc] = certificado;
                return certificado;
            }
        }
    }
}
