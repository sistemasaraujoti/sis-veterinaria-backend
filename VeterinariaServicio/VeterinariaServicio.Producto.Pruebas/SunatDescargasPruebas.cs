using System.Text;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Pruebas
{
    /// <summary>Descarga del XML firmado y del CDR, con un repositorio en memoria.</summary>
    public class SunatDescargasPruebas
    {
        internal class RepositorioFalso : ISunatRepository
        {
            public Dictionary<long, ArchivosResumenSunatDto> Resumenes { get; } = new();
            public Dictionary<long, long> ResumenDeBoleta { get; } = new();

            public Task<ArchivosResumenSunatDto?> ObtenerArchivosResumen(long idResumen) =>
                Task.FromResult(Resumenes.GetValueOrDefault(idResumen));

            public Task<long?> ObtenerIdResumenDeBoleta(long idVenta) =>
                Task.FromResult(ResumenDeBoleta.TryGetValue(idVenta, out var id) ? (long?)id : null);

            public List<BoletaSunatDto> Boletas { get; } = new();
            public (DateTime, DateTime)? RangoPedido { get; private set; }

            public Task<List<BoletaSunatDto>> ListarBoletas(DateTime desde, DateTime hasta)
            {
                RangoPedido = (desde, hasta);
                return Task.FromResult(Boletas);
            }

            public Dictionary<long, ComprobanteSunatDto> Comprobantes { get; } = new();
            public Dictionary<long, string> Hashes { get; } = new();
            public int VecesGuardada { get; private set; }

            public Task<ComprobanteSunatDto?> ObtenerComprobante(long idVenta) =>
                Task.FromResult(Comprobantes.GetValueOrDefault(idVenta));

            public Task<string?> ObtenerHashBoleta(long idVenta) =>
                Task.FromResult(Hashes.TryGetValue(idVenta, out var h) ? h : null);

            public Task GuardarFirmaBoleta(long idVenta, string nombreArchivo, string hash, string xmlFirmado)
            {
                VecesGuardada++;
                Hashes.TryAdd(idVenta, hash); // igual que el SQL: no pisa una firma ya guardada
                return Task.CompletedTask;
            }
            public Task<ResumenDiarioDto?> ObtenerResumenDiario(DateTime f, IReadOnlyCollection<long>? i = null, bool s = false) => throw new NotImplementedException();
            public Task<int> SiguienteCorrelativoResumen(DateTime f) => throw new NotImplementedException();
            public Task<long> CrearResumen(ResumenDiarioDto r, string n, string x) => throw new NotImplementedException();
            public Task MarcarResumenEnviado(long i, string t, IReadOnlyCollection<long> v) => throw new NotImplementedException();
            public Task MarcarResumenError(long i, string m) => throw new NotImplementedException();
            public Task<ResumenSunatDto?> ObtenerResumen(long i) => throw new NotImplementedException();
            public Task GuardarResultadoResumen(long i, string e, string? c, string? m, byte[]? cdr) => throw new NotImplementedException();
            public Task<EstadoBajaDto?> ObtenerEstadoBaja(long i) => throw new NotImplementedException();
            public Task MarcarBajaEnviada(long i, string t, long v, string m, string u) => throw new NotImplementedException();
        }

        private static (RepositorioFalso Repo, byte[] Cdr) ConResumenAceptado()
        {
            var repo = new RepositorioFalso();
            var cdr = CdrSunat.Comprimir("R-10123456781-RC-20261023-3.xml", Encoding.UTF8.GetBytes("<ok/>"));
            repo.Resumenes[4] = new ArchivosResumenSunatDto
            {
                NombreArchivo = "10123456781-RC-20261023-3",
                Estado = "E",
                XmlFirmado = Encoding.Latin1.GetString(GeneradorXmlResumen.Generar(SunatXmlPruebas.ResumenRus())),
                Cdr = cdr
            };
            repo.ResumenDeBoleta[3] = 4;
            return (repo, cdr);
        }

        [Fact]
        public async Task El_XML_se_devuelve_con_los_mismos_bytes_que_se_firmaron()
        {
            var (repo, _) = ConResumenAceptado();
            var original = GeneradorXmlResumen.Generar(SunatXmlPruebas.ResumenRus()); // incluye la Ñ de la razón social

            var r = await new DescargarXmlResumenSunat.Manejador(repo)
                .Handle(new DescargarXmlResumenSunat.Ejecuta { IdResumen = 4 }, default);

            Assert.Equal("10123456781-RC-20261023-3.xml", r.NombreArchivo);
            Assert.Equal(original, r.Contenido);
        }

        [Fact]
        public async Task El_CDR_se_pide_por_resumen_o_por_boleta()
        {
            var (repo, cdr) = ConResumenAceptado();
            var manejador = new DescargarCdrSunat.Manejador(repo);

            var porResumen = await manejador.Handle(new DescargarCdrSunat.Ejecuta { IdResumen = 4 }, default);
            var porBoleta = await manejador.Handle(new DescargarCdrSunat.Ejecuta { IdVenta = 3 }, default);

            Assert.Equal("R-10123456781-RC-20261023-3.zip", porResumen.NombreArchivo);
            Assert.Equal(cdr, porResumen.Contenido);
            Assert.Equal(cdr, porBoleta.Contenido);
        }

        [Fact]
        public async Task Boleta_que_no_esta_en_ningun_resumen_da_mensaje_claro()
        {
            var (repo, _) = ConResumenAceptado();

            var ex = await Assert.ThrowsAsync<SunatInvalidoException>(() =>
                new DescargarCdrSunat.Manejador(repo).Handle(new DescargarCdrSunat.Ejecuta { IdVenta = 99 }, default));

            Assert.Contains("ningún resumen", ex.Message);
        }

        [Fact]
        public async Task Resumen_en_proceso_no_tiene_CDR_todavia()
        {
            var (repo, _) = ConResumenAceptado();
            repo.Resumenes[4].Estado = "T";
            repo.Resumenes[4].Cdr = null;

            var ex = await Assert.ThrowsAsync<SunatInvalidoException>(() =>
                new DescargarCdrSunat.Manejador(repo).Handle(new DescargarCdrSunat.Ejecuta { IdResumen = 4 }, default));

            Assert.Contains("consúltalo primero", ex.Message);
        }

        [Fact]
        public async Task Resumen_inexistente_se_informa_en_XML_y_en_CDR()
        {
            var repo = new RepositorioFalso();

            await Assert.ThrowsAsync<SunatInvalidoException>(() =>
                new DescargarXmlResumenSunat.Manejador(repo).Handle(new DescargarXmlResumenSunat.Ejecuta { IdResumen = 1 }, default));
            await Assert.ThrowsAsync<SunatInvalidoException>(() =>
                new DescargarCdrSunat.Manejador(repo).Handle(new DescargarCdrSunat.Ejecuta { IdResumen = 1 }, default));
        }

        [Fact]
        public async Task El_listado_pide_el_rango_sin_hora_al_repositorio()
        {
            var repo = new RepositorioFalso();
            repo.Boletas.Add(new BoletaSunatDto { IdVenta = 3, Serie = "B001", Numero = 3, Estado = "E" });

            var lista = await new ListarBoletasSunat.Manejador(repo).Handle(new ListarBoletasSunat.Ejecuta
            {
                Desde = new DateTime(2026, 10, 1, 15, 30, 0), Hasta = new DateTime(2026, 10, 23, 8, 0, 0)
            }, default);

            Assert.Single(lista);
            Assert.Equal((new DateTime(2026, 10, 1), new DateTime(2026, 10, 23)), repo.RangoPedido);
        }

        [Theory]
        [InlineData("2026-10-23", "2026-10-01")]   // desde > hasta
        [InlineData("2025-01-01", "2026-10-23")]   // más de 366 días
        public async Task El_listado_rechaza_rangos_invalidos(string desde, string hasta)
        {
            var repo = new RepositorioFalso();

            await Assert.ThrowsAsync<SunatInvalidoException>(() =>
                new ListarBoletasSunat.Manejador(repo).Handle(new ListarBoletasSunat.Ejecuta
                {
                    Desde = DateTime.Parse(desde), Hasta = DateTime.Parse(hasta)
                }, default));
            Assert.Null(repo.RangoPedido);
        }
    }
}
