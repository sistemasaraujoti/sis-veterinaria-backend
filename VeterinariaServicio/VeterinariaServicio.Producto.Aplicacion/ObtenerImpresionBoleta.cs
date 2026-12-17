using System.Globalization;
using System.Text;
using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>
    /// Datos de la representación impresa de una boleta, con su QR y su hash. El hash es el DigestValue de la firma
    /// del XML de la boleta: se firma una sola vez (al primer pedido), se guarda en documento_sunat y de ahí en
    /// adelante se reutiliza. Ese XML individual NO se envía a SUNAT (las boletas viajan en el resumen diario).
    /// </summary>
    public class ObtenerImpresionBoleta
    {
        private static readonly CultureInfo Cultura = CultureInfo.InvariantCulture;

        /// <summary>Texto del QR: RUC|tipo|serie|número|IGV|total|fecha|tipo doc. cliente|n.º doc. cliente| (con | final).</summary>
        public static string TextoQr(ComprobanteSunatDto c)
        {
            var sinDocumento = c.ClienteTipoDoc == "0" || string.IsNullOrWhiteSpace(c.ClienteNumDoc);
            return string.Join("|",
                c.Emisor.Ruc, c.Codigo, c.Serie, c.Numero.ToString(Cultura),
                c.Igv.ToString("0.00", Cultura), c.Total.ToString("0.00", Cultura),
                c.FechaEmision.ToString("yyyy-MM-dd", Cultura),
                sinDocumento ? "0" : c.ClienteTipoDoc, sinDocumento ? "-" : c.ClienteNumDoc) + "|";
        }

        public class Ejecuta : IRequest<ImpresionBoletaDto>
        {
            public long IdVenta { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, ImpresionBoletaDto>
        {
            private readonly ISunatRepository _repositorio;
            private readonly FirmadorXml _firmador;

            public Manejador(ISunatRepository repositorio, FirmadorXml firmador)
            {
                _repositorio = repositorio;
                _firmador = firmador;
            }

            public async Task<ImpresionBoletaDto> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                var c = await _repositorio.ObtenerComprobante(r.IdVenta)
                    ?? throw new SunatInvalidoException("La venta no existe o faltan los datos de la empresa");

                if (c.Codigo == "00")
                {
                    throw new SunatInvalidoException("La nota de venta no lleva representación SUNAT");
                }
                if (c.Codigo != "03")
                {
                    throw new SunatInvalidoException("Por ahora solo se imprime la boleta (03)");
                }
                if (c.Estado != "E")
                {
                    throw new SunatInvalidoException("El comprobante está anulado");
                }

                var hash = await _repositorio.ObtenerHashBoleta(c.IdVenta);
                if (string.IsNullOrEmpty(hash))
                {
                    var firmado = _firmador.Firmar(GeneradorXmlBoleta.Generar(c), c.Emisor.Ruc);
                    await _repositorio.GuardarFirmaBoleta(
                        c.IdVenta, GeneradorXmlBoleta.NombreArchivo(c), firmado.Hash,
                        Encoding.Latin1.GetString(firmado.Contenido));
                    // si otro pedido firmó primero, se devuelve el valor que quedó guardado
                    hash = await _repositorio.ObtenerHashBoleta(c.IdVenta) ?? firmado.Hash;
                }

                var sinDocumento = c.ClienteTipoDoc == "0" || string.IsNullOrWhiteSpace(c.ClienteNumDoc);
                var prefijoDoc = c.ClienteTipoDoc == "1" ? "DNI " : c.ClienteTipoDoc == "6" ? "RUC " : string.Empty;
                return new ImpresionBoletaDto
                {
                    Ruc = c.Emisor.Ruc,
                    RazonSocial = c.Emisor.RazonSocial,
                    NombreComercial = c.Emisor.NombreComercial,
                    Direccion = c.Emisor.Direccion,
                    Ubicacion = c.Emisor.Ubicacion,
                    Telefono = c.Emisor.Telefono,
                    Numero = $"{c.Serie}-{c.Numero:00000000}",
                    FechaEmision = c.FechaEmision.ToString("yyyy-MM-dd", Cultura),
                    HoraEmision = c.HoraEmision.ToString(@"hh\:mm\:ss", Cultura),
                    ClienteNombre = c.ClienteNombre,
                    ClienteDocumento = sinDocumento ? string.Empty : prefijoDoc + c.ClienteNumDoc,
                    Moneda = c.Moneda == "PEN" ? "S/" : c.Moneda,
                    Items = c.Items.Select(i => new ImpresionItemDto
                    {
                        Cantidad = i.Cantidad,
                        // categoría + descripción (ej. "polos manga corta rosado 2026"); solo en lo impreso
                        Descripcion = string.IsNullOrWhiteSpace(i.Categoria)
                            ? i.Descripcion
                            : $"{i.Categoria.Trim()} {i.Descripcion}",
                        PrecioUnitario = i.PrecioUnitario,
                        Importe = Math.Round(i.PrecioUnitario * i.Cantidad, 2, MidpointRounding.AwayFromZero)
                    }).ToList(),
                    OpGravadas = c.TotalGravado,
                    OpInafectas = c.TotalInafecto,
                    Igv = c.Igv,
                    Total = c.Total,
                    TotalEnLetras = MontoEnLetras.Convertir(c.Total, c.Moneda),
                    EsNuevoRus = c.Emisor.Regimen == "R",
                    QrTexto = TextoQr(c),
                    Hash = hash
                };
            }
        }
    }
}
