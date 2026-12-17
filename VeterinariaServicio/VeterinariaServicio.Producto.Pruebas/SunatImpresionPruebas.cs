using VeterinariaServicio.Producto.Aplicacion;

namespace VeterinariaServicio.Producto.Pruebas
{
    /// <summary>Representación impresa de la boleta: QR, hash firmado una sola vez y datos para dibujarla.</summary>
    public class SunatImpresionPruebas
    {
        private static (SunatDescargasPruebas.RepositorioFalso Repo, ObtenerImpresionBoleta.Manejador Manejador) Armar()
        {
            var repo = new SunatDescargasPruebas.RepositorioFalso();
            var boleta = SunatXmlPruebas.BoletaRus();
            boleta.IdVenta = 3;
            boleta.Numero = 3;
            boleta.Emisor.Regimen = "R";
            boleta.Emisor.Direccion = "Av. Ejemplo 123";
            repo.Comprobantes[3] = boleta;

            var opciones = new SunatOpciones { CarpetaCertificados = Path.Combine(Path.GetTempPath(), "cert-imp-" + Guid.NewGuid().ToString("N")) };
            return (repo, new ObtenerImpresionBoleta.Manejador(repo, new FirmadorXml(opciones)));
        }

        [Fact]
        public async Task El_QR_lleva_los_campos_de_SUNAT_separados_por_barras()
        {
            var (_, manejador) = Armar();

            var r = await manejador.Handle(new ObtenerImpresionBoleta.Ejecuta { IdVenta = 3 }, default);

            // RUC|tipo|serie|número|IGV|total|fecha|tipo doc. cliente|n.º doc. cliente|
            Assert.Equal("10123456789|03|B001|3|0.00|71.00|2026-10-23|0|-|", r.QrTexto);
        }

        [Fact]
        public async Task El_QR_usa_el_documento_del_cliente_identificado()
        {
            var (repo, manejador) = Armar();
            repo.Comprobantes[3].ClienteTipoDoc = "1";
            repo.Comprobantes[3].ClienteNumDoc = "72496271";

            var r = await manejador.Handle(new ObtenerImpresionBoleta.Ejecuta { IdVenta = 3 }, default);

            Assert.EndsWith("|1|72496271|", r.QrTexto);
            Assert.Equal("DNI 72496271", r.ClienteDocumento);
        }

        [Fact]
        public async Task La_boleta_se_firma_una_sola_vez_y_el_hash_se_reutiliza()
        {
            var (repo, manejador) = Armar();

            var primera = await manejador.Handle(new ObtenerImpresionBoleta.Ejecuta { IdVenta = 3 }, default);
            var segunda = await manejador.Handle(new ObtenerImpresionBoleta.Ejecuta { IdVenta = 3 }, default);

            Assert.NotEmpty(primera.Hash);
            Assert.Equal(primera.Hash, segunda.Hash);
            Assert.Equal(1, repo.VecesGuardada);
        }

        [Fact]
        public async Task Si_ya_hay_hash_guardado_no_se_vuelve_a_firmar()
        {
            var (repo, manejador) = Armar();
            repo.Hashes[3] = "HASH-GUARDADO";

            var r = await manejador.Handle(new ObtenerImpresionBoleta.Ejecuta { IdVenta = 3 }, default);

            Assert.Equal("HASH-GUARDADO", r.Hash);
            Assert.Equal(0, repo.VecesGuardada);
        }

        [Fact]
        public async Task Arma_los_datos_para_dibujar_la_boleta()
        {
            var (_, manejador) = Armar();

            var r = await manejador.Handle(new ObtenerImpresionBoleta.Ejecuta { IdVenta = 3 }, default);

            Assert.Equal("B001-00000003", r.Numero);
            Assert.Equal("S/", r.Moneda);
            Assert.Equal("SON SETENTA Y UNO CON 00/100 SOLES", r.TotalEnLetras);
            Assert.True(r.EsNuevoRus);
            Assert.Equal(71.00m, r.OpInafectas);
            var item = Assert.Single(r.Items);
            Assert.Equal(71.00m, item.Importe); // 2 x 35.50
            Assert.Equal("10:30:05", r.HoraEmision);
            Assert.Equal(string.Empty, r.ClienteDocumento); // CLIENTES VARIOS
        }

        [Fact]
        public async Task Rechaza_nota_de_venta_anulada_y_venta_inexistente()
        {
            var (repo, manejador) = Armar();
            repo.Comprobantes[10] = SunatXmlPruebas.BoletaRus();
            repo.Comprobantes[10].Codigo = "00";
            repo.Comprobantes[11] = SunatXmlPruebas.BoletaRus();
            repo.Comprobantes[11].Estado = "A";

            foreach (var id in new long[] { 10, 11, 99 })
            {
                await Assert.ThrowsAsync<SunatInvalidoException>(() =>
                    manejador.Handle(new ObtenerImpresionBoleta.Ejecuta { IdVenta = id }, default));
            }
        }
    }
}
