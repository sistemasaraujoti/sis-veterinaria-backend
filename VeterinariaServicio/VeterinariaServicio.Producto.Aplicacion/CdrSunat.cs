using System.IO.Compression;
using System.Xml.Linq;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Lee la constancia de recepción (CDR, ApplicationResponse) que SUNAT devuelve dentro de un ZIP.</summary>
    public static class CdrSunat
    {
        public static (string? Codigo, string? Descripcion) Leer(byte[] zip)
        {
            using var archivo = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read);
            var entrada = archivo.Entries.FirstOrDefault(e => e.Name.EndsWith(".xml", StringComparison.OrdinalIgnoreCase));
            if (entrada is null)
            {
                return (null, null);
            }

            using var flujo = entrada.Open();
            var doc = XDocument.Load(flujo);
            var respuesta = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "Response");

            string? Hijo(string nombre) =>
                respuesta?.Elements().FirstOrDefault(e => e.Name.LocalName == nombre)?.Value.Trim();

            return (Hijo("ResponseCode"), Hijo("Description"));
        }

        public static byte[] Comprimir(string nombreEntrada, byte[] contenido)
        {
            using var salida = new MemoryStream();
            using (var zip = new ZipArchive(salida, ZipArchiveMode.Create, true))
            {
                var entrada = zip.CreateEntry(nombreEntrada, CompressionLevel.Optimal);
                using var flujo = entrada.Open();
                flujo.Write(contenido);
            }
            return salida.ToArray();
        }
    }
}
