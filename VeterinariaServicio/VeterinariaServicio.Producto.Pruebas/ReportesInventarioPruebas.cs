using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Pruebas
{
    /// <summary>Reportes de inventario (Fase 2): armado de columnas, totales y validaciones.</summary>
    public class ReportesInventarioPruebas
    {
        private class RepositorioFalso : IReporteRepository
        {
            public List<object?[]> Filas { get; set; } = [];
            public char? Filtro { get; private set; }
            public char? Nivel { get; private set; }
            public int? Dias { get; private set; }
            public string? IdProducto { get; private set; }

            public Task<List<object?[]>> VentasPorProducto(DateTime desde, DateTime hasta, string? idCategoria, string? codUsuario) => Task.FromResult(Filas);
            public Task<List<object?[]>> VentasPorMedioPago(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> VentasPorPeriodo(DateTime desde, DateTime hasta, char agrupar) => Task.FromResult(Filas);
            public Task<List<object?[]>> VentasPorUsuario(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> VentasPorCliente(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> VentasPorCategoria(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> VentasAnuladas(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> MargenUtilidad(DateTime desde, DateTime hasta, char nivel) => Task.FromResult(Filas);
            public Task<List<object?[]>> CajaCierres(DateTime desde, DateTime hasta, string? codUsuario, bool soloDiferencias) => Task.FromResult(Filas);
            public Task<List<object?[]>> CajaPorMedio(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> CajaMensual(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> CajaDetalle(long idCaja) => Task.FromResult(Filas);
            public Task<List<object?[]>> CambiosPrenda(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> CajaMovimientos(DateTime desde, DateTime hasta, char? tipo, string? codTipoPago) => Task.FromResult(Filas);
            public Task<List<object?[]>> StockBajo(char filtro, string? idCategoria)
            {
                Filtro = filtro;
                return Task.FromResult(Filas);
            }
            public Task<List<object?[]>> StockValorizado(char nivel, string? idCategoria)
            {
                Nivel = nivel;
                return Task.FromResult(Filas);
            }
            public Task<List<object?[]>> SinMovimiento(int dias, DateTime hoy)
            {
                Dias = dias;
                return Task.FromResult(Filas);
            }
            public Task<List<object?[]>> MovimientosPorOrigen(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> Kardex(string idProducto, DateTime desde, DateTime hasta, string? idMaterial, string? idTalla)
            {
                IdProducto = idProducto;
                return Task.FromResult(Filas);
            }
            public Task<string?> NombreProducto(string idProducto) => Task.FromResult<string?>("Jean Slim");
            public Task<string?> NombreCategoria(string idCategoria) => Task.FromResult<string?>("Jeans");
            public Task<string> NombreUsuario(string dni) => Task.FromResult("Juan Araujo");
        }

        private static Task<ReporteTabla> Consultar(RepositorioFalso repo, string nombre, Action<ConsultaReporte.Ejecuta>? ajustar = null)
        {
            var e = new ConsultaReporte.Ejecuta { Nombre = nombre };
            ajustar?.Invoke(e);
            return new ConsultaReporte.Manejador(repo).Handle(e, CancellationToken.None);
        }

        private static void Fechas(ConsultaReporte.Ejecuta e)
        {
            e.Desde = new DateTime(2026, 11, 1);
            e.Hasta = new DateTime(2026, 11, 13);
        }

        [Fact]
        public async Task Los_reportes_de_stock_no_piden_fechas()
        {
            foreach (var nombre in new[] { "stock-bajo", "stock-valorizado", "sin-movimiento" })
            {
                var t = await Consultar(new RepositorioFalso(), nombre);
                Assert.Equal(nombre, t.Nombre);
            }
        }

        [Fact]
        public async Task Movimientos_y_kardex_si_piden_fechas()
        {
            await Assert.ThrowsAsync<ReporteInvalidoException>(() => Consultar(new RepositorioFalso(), "movimientos-por-origen"));
            await Assert.ThrowsAsync<ReporteInvalidoException>(() => Consultar(new RepositorioFalso(), "kardex", e => e.IdProducto = "P-1"));
        }

        [Fact]
        public async Task Stock_bajo_suma_faltante_y_cuenta_agotados()
        {
            var repo = new RepositorioFalso
            {
                Filas =
                [
                    new object?[] { "P-1", "Jean", "Jeans", "Denim", "30", 0, 5, 5, "Agotado" },
                    new object?[] { "P-2", "Polo", "Polos", "Algodón", "M", 2, 4, 2, "Bajo" },
                ]
            };

            var t = await Consultar(repo, "stock-bajo");

            Assert.Equal(9, t.Columnas.Count);
            Assert.Equal('T', repo.Filtro);
            Assert.Equal(7L, t.Totales![7]);
            Assert.Equal("1", t.Resumen.First(r => r.Etiqueta == "Agotados").Valor);
        }

        [Fact]
        public async Task Stock_bajo_rechaza_un_filtro_desconocido()
        {
            await Assert.ThrowsAsync<ReporteInvalidoException>(() => Consultar(new RepositorioFalso(), "stock-bajo", e => e.Filtro = "Z"));
        }

        [Fact]
        public async Task Stock_valorizado_por_producto_omite_material_y_talla()
        {
            var repo = new RepositorioFalso
            {
                Filas = [new object?[] { "P-1", "Jean", "Jeans", null, null, 10L, 200m, 500m, 300m, false }]
            };

            var t = await Consultar(repo, "stock-valorizado");

            Assert.Equal(8, t.Columnas.Count);
            Assert.Equal('P', repo.Nivel);
            Assert.Equal(10L, t.Totales![3]);
            Assert.Equal(300m, t.Totales[6]);
        }

        [Fact]
        public async Task Stock_valorizado_por_talla_agrega_columnas_y_avisa_sin_costo()
        {
            var repo = new RepositorioFalso
            {
                Filas = [new object?[] { "P-1", "Jean", "Jeans", "Denim", "30", 4L, 0m, 100m, 100m, true }]
            };

            var t = await Consultar(repo, "stock-valorizado", e => e.Nivel = "t");

            Assert.Equal(10, t.Columnas.Count);
            Assert.Equal("Sí", t.Filas[0][9]);
            Assert.Contains("no tienen precio de compra", t.Nota);
        }

        [Fact]
        public async Task Sin_movimiento_valida_los_dias_y_usa_60_por_defecto()
        {
            var repo = new RepositorioFalso();
            await Consultar(repo, "sin-movimiento");
            Assert.Equal(60, repo.Dias);

            await Assert.ThrowsAsync<ReporteInvalidoException>(() => Consultar(repo, "sin-movimiento", e => e.Dias = 0));
            await Assert.ThrowsAsync<ReporteInvalidoException>(() => Consultar(repo, "sin-movimiento", e => e.Dias = 4000));
        }

        [Fact]
        public async Task Sin_movimiento_deja_en_blanco_la_ultima_venta_si_nunca_se_vendio()
        {
            var repo = new RepositorioFalso
            {
                Filas =
                [
                    new object?[] { "P-1", "Jean", "Jeans", "Denim", "30", 3, 90m, new DateTime(2026, 9, 1), 74, false },
                    new object?[] { "P-2", "Polo", "Polos", "Algodón", "M", 5, 50m, new DateTime(2026, 10, 1), 44, true },
                ]
            };

            var t = await Consultar(repo, "sin-movimiento");

            Assert.NotNull(t.Filas[0][7]);
            Assert.Null(t.Filas[1][7]);
            Assert.Equal(140m, t.Totales![6]);
            Assert.Equal("1", t.Resumen.First(r => r.Etiqueta == "Nunca vendidos").Valor);
        }

        [Fact]
        public async Task Movimientos_por_origen_totaliza()
        {
            var repo = new RepositorioFalso
            {
                Filas =
                [
                    new object?[] { "VENTA", 3L, 0L, 8L },
                    new object?[] { "AJUSTE", 1L, 5L, 0L },
                ]
            };

            var t = await Consultar(repo, "movimientos-por-origen", Fechas);

            Assert.Equal(4L, t.Totales![1]);
            Assert.Equal(5L, t.Totales[2]);
            Assert.Equal(8L, t.Totales[3]);
        }

        [Fact]
        public async Task Kardex_exige_producto_y_pone_su_nombre_en_los_filtros()
        {
            await Assert.ThrowsAsync<ReporteInvalidoException>(() => Consultar(new RepositorioFalso(), "kardex", Fechas));

            var repo = new RepositorioFalso
            {
                Filas = [new object?[] { "Denim", "30", new DateTime(2026, 11, 2, 10, 0, 0), "Venta", "B001-1", 0, 2, 8, "Juan Araujo" }]
            };

            var t = await Consultar(repo, "kardex", e => { Fechas(e); e.IdProducto = " P-1 "; });

            Assert.Equal("P-1", repo.IdProducto);
            Assert.Contains("Jean Slim", t.Filtros);
            Assert.Equal(2L, t.Totales![6]);
        }
    }
}
