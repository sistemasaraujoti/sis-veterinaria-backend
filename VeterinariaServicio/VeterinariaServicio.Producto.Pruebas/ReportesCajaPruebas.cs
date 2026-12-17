using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Pruebas
{
    /// <summary>Reportes de caja (Fase 3): armado de columnas, totales, validaciones y exportación.</summary>
    public class ReportesCajaPruebas
    {
        private class RepositorioFalso : IReporteRepository
        {
            public List<object?[]> Filas { get; set; } = [];
            public string? CodUsuario { get; private set; }
            public bool SoloDiferencias { get; private set; }
            public char? Tipo { get; private set; }
            public string? Medio { get; private set; }

            public Task<List<object?[]>> VentasPorProducto(DateTime desde, DateTime hasta, string? idCategoria, string? codUsuario) => Task.FromResult(Filas);
            public Task<List<object?[]>> VentasPorMedioPago(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> VentasPorPeriodo(DateTime desde, DateTime hasta, char agrupar) => Task.FromResult(Filas);
            public Task<List<object?[]>> VentasPorUsuario(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> VentasPorCliente(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> VentasPorCategoria(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> VentasAnuladas(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> MargenUtilidad(DateTime desde, DateTime hasta, char nivel) => Task.FromResult(Filas);
            public Task<List<object?[]>> StockBajo(char filtro, string? idCategoria) => Task.FromResult(Filas);
            public Task<List<object?[]>> StockValorizado(char nivel, string? idCategoria) => Task.FromResult(Filas);
            public Task<List<object?[]>> SinMovimiento(int dias, DateTime hoy) => Task.FromResult(Filas);
            public Task<List<object?[]>> MovimientosPorOrigen(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> Kardex(string idProducto, DateTime desde, DateTime hasta, string? idMaterial, string? idTalla) => Task.FromResult(Filas);
            public Task<List<object?[]>> CajaCierres(DateTime desde, DateTime hasta, string? codUsuario, bool soloDiferencias)
            {
                CodUsuario = codUsuario;
                SoloDiferencias = soloDiferencias;
                return Task.FromResult(Filas);
            }
            public Task<List<object?[]>> CajaPorMedio(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> CajaMensual(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> CajaDetalle(long idCaja) => Task.FromResult(Filas);
            public Task<List<object?[]>> CambiosPrenda(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> CajaMovimientos(DateTime desde, DateTime hasta, char? tipo, string? codTipoPago)
            {
                Tipo = tipo;
                Medio = codTipoPago;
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
            e.Hasta = new DateTime(2026, 11, 19);
        }

        // [0 idcaja, 1 estado, 2 apertura, 3 cierre, 4 abrio, 5 cerro, 6 inicial, 7 esperado, 8 contado, 9 diferencia, 10 observacion]
        private static List<object?[]> CierresDePrueba() =>
        [
            new object?[] { 1L, "Cerrada", new DateTime(2026, 11, 5, 9, 0, 0), new DateTime(2026, 11, 5, 20, 0, 0), "Juan Araujo", "Juan Araujo", 100m, 500m, 490m, -10m, "Falto vuelto" },
            new object?[] { 2L, "Cerrada", new DateTime(2026, 11, 6, 9, 0, 0), new DateTime(2026, 11, 6, 20, 0, 0), "Juan Araujo", "Juan Araujo", 100m, 300m, 305m, 5m, "" },
            new object?[] { 3L, "Abierta", new DateTime(2026, 11, 19, 9, 0, 0), null, "Juan Araujo", null, 100m, null, null, null, "" },
        ];

        [Fact]
        public async Task Los_reportes_de_caja_piden_fechas()
        {
            foreach (var nombre in new[] { "caja-cierres", "caja-por-medio", "caja-movimientos", "caja-mensual", "cambios-prenda" })
            {
                await Assert.ThrowsAsync<ReporteInvalidoException>(() => Consultar(new RepositorioFalso(), nombre));
            }
        }

        [Fact]
        public async Task Mensual_suma_los_meses_y_muestra_el_mes_legible()
        {
            // [0 periodo, 1 cajas, 2 ventas, 3 ingresos, 4 egresos, 5 neto, 6 con diferencia, 7 diferencia]
            var repo = new RepositorioFalso
            {
                Filas =
                [
                    new object?[] { "2026-10", 20L, 5000m, 100m, 50m, 5050m, 2L, -15m },
                    new object?[] { "2026-11", 10L, 3000m, 0m, 20m, 2980m, 1L, 5m },
                ],
            };
            var t = await Consultar(repo, "caja-mensual", Fechas);

            Assert.Equal(8, t.Columnas.Count);
            Assert.All(t.Filas, f => Assert.Equal(t.Columnas.Count, f.Length));
            Assert.Equal("10/2026", t.Filas[0][0]);
            Assert.Equal(30L, t.Totales![1]);
            Assert.Equal(8000m, t.Totales[2]);
            Assert.Equal(8030m, t.Totales[5]);
            Assert.Equal(3L, t.Totales[6]);
            Assert.Equal(-10m, t.Totales[7]);
        }

        [Fact]
        public async Task Detalle_no_pide_fechas_pero_si_la_caja()
        {
            await Assert.ThrowsAsync<ReporteInvalidoException>(() => Consultar(new RepositorioFalso(), "caja-detalle"));
            await Assert.ThrowsAsync<ReporteInvalidoException>(() => Consultar(new RepositorioFalso(), "caja-detalle", e => e.IdCaja = 0));
        }

        [Fact]
        public async Task Detalle_arma_el_resumen_y_la_diferencia()
        {
            // [0 seccion, 1 concepto, 2 cantidad, 3 monto]
            var repo = new RepositorioFalso
            {
                Filas =
                [
                    new object?[] { "Caja", "Abierta el 05/11/2026 09:00 por Juan Araujo", null, null },
                    new object?[] { "Caja", "Monto inicial", null, 100m },
                    new object?[] { "Ventas", "EFECTIVO", 8L, 800m },
                    new object?[] { "Ventas", "YAPE", 2L, 150m },
                    new object?[] { "Ingresos", "EFECTIVO", null, 20m },
                    new object?[] { "Egresos", "EFECTIVO", null, 30m },
                    new object?[] { "Cierre", "Efectivo esperado", null, 890m },
                    new object?[] { "Cierre", "Efectivo contado", null, 880m },
                    new object?[] { "Cierre", "Diferencia (contado - esperado)", null, -10m },
                ],
            };
            var t = await Consultar(repo, "caja-detalle", e => e.IdCaja = 7);

            Assert.Equal("caja-detalle", t.Nombre);
            Assert.Contains("7", t.Titulo);
            Assert.Equal(4, t.Columnas.Count);
            Assert.All(t.Filas, f => Assert.Equal(t.Columnas.Count, f.Length));
            Assert.Null(t.Totales);
            Assert.Null(t.Filas[0][3]);
            Assert.Contains(t.Resumen, x => x.Etiqueta == "Ventas" && x.Valor == "S/ 950.00");
            Assert.Contains(t.Resumen, x => x.Etiqueta == "Ingresos" && x.Valor == "S/ 20.00");
            Assert.Contains(t.Resumen, x => x.Etiqueta == "Egresos" && x.Valor == "S/ 30.00");
            Assert.Contains(t.Resumen, x => x.Etiqueta == "Diferencia" && x.Valor == "S/ -10.00");
        }

        [Fact]
        public async Task Cambios_de_prenda_suma_unidades_y_diferencia()
        {
            // [0 fecha, 1 comprobante, 2 devuelve, 3 entrega, 4 cantidad, 5 diferencia, 6 medio, 7 usuario, 8 motivo]
            var repo = new RepositorioFalso
            {
                Filas =
                [
                    new object?[] { new DateTime(2026, 11, 6, 15, 0, 0), "B001-00000003", "polos rosado - ALGODON - M", "polos rosado - ALGODON - L", 1, 0m, "", "Juan Araujo", "Talla" },
                    new object?[] { new DateTime(2026, 11, 7, 11, 0, 0), "B001-00000004", "jeans slim - DENIM - 30", "jeans recto - DENIM - 30", 2, 20m, "YAPE", "Juan Araujo", "Cambio de modelo" },
                ],
            };
            var t = await Consultar(repo, "cambios-prenda", Fechas);

            Assert.Equal(9, t.Columnas.Count);
            Assert.All(t.Filas, f => Assert.Equal(t.Columnas.Count, f.Length));
            Assert.Equal(3L, t.Totales![4]);
            Assert.Equal(20m, t.Totales[5]);
            Assert.Contains(t.Resumen, x => x.Etiqueta == "Cambios" && x.Valor == "2");
            Assert.Contains(t.Resumen, x => x.Etiqueta == "Diferencia cobrada" && x.Valor == "S/ 20.00");
        }

        [Fact]
        public async Task Cierres_suma_solo_las_cajas_cerradas_y_separa_sobrante_y_faltante()
        {
            var repo = new RepositorioFalso { Filas = CierresDePrueba() };
            var t = await Consultar(repo, "caja-cierres", Fechas);

            Assert.Equal("caja-cierres", t.Nombre);
            Assert.Equal(11, t.Columnas.Count);
            Assert.Equal(3, t.Filas.Count);
            Assert.All(t.Filas, f => Assert.Equal(t.Columnas.Count, f.Length));
            Assert.Equal(t.Columnas.Count, t.Totales!.Length);

            // Totales: inicial de las 3 cajas; esperado/contado/diferencia solo de las cerradas.
            Assert.Equal(300m, t.Totales![6]);
            Assert.Equal(800m, t.Totales[7]);
            Assert.Equal(795m, t.Totales[8]);
            Assert.Equal(-5m, t.Totales[9]);

            // La caja abierta no tiene esperado/contado/diferencia.
            Assert.Null(t.Filas[2][7]);
            Assert.Null(t.Filas[2][9]);

            Assert.Contains(t.Resumen, x => x.Etiqueta == "Con diferencia" && x.Valor == "2");
            Assert.Contains(t.Resumen, x => x.Etiqueta == "Sobrante" && x.Valor == "S/ 5.00");
            Assert.Contains(t.Resumen, x => x.Etiqueta == "Faltante" && x.Valor == "S/ 10.00");
        }

        [Fact]
        public async Task Cierres_pasa_los_filtros_y_los_muestra()
        {
            var repo = new RepositorioFalso { Filas = CierresDePrueba() };
            var t = await Consultar(repo, "caja-cierres", e =>
            {
                Fechas(e);
                e.CodUsuario = " 12345678 ";
                e.SoloDiferencias = true;
            });

            Assert.Equal("12345678", repo.CodUsuario);
            Assert.True(repo.SoloDiferencias);
            Assert.Contains("Usuario: Juan Araujo", t.Filtros);
            Assert.Contains("Solo cajas con diferencia", t.Filtros);
        }

        [Fact]
        public async Task Cierres_sin_cajas_da_totales_en_cero()
        {
            var t = await Consultar(new RepositorioFalso(), "caja-cierres", Fechas);
            Assert.Empty(t.Filas);
            Assert.Equal(0m, t.Totales![9]);
        }

        [Fact]
        public async Task Por_medio_suma_ventas_ingresos_egresos_y_neto()
        {
            // [0 cod, 1 medio, 2 ventas (cant), 3 ventas S/, 4 ingresos, 5 egresos, 6 neto]
            var repo = new RepositorioFalso
            {
                Filas =
                [
                    new object?[] { "01", "EFECTIVO", 10L, 1000m, 50m, 30m, 1020m },
                    new object?[] { "02", "YAPE", 4L, 200m, 0m, 0m, 200m },
                ],
            };
            var t = await Consultar(repo, "caja-por-medio", Fechas);

            Assert.Equal(6, t.Columnas.Count);
            Assert.Equal(2, t.Filas.Count);
            Assert.Equal(14L, t.Totales![1]);
            Assert.Equal(1200m, t.Totales[2]);
            Assert.Equal(50m, t.Totales[3]);
            Assert.Equal(30m, t.Totales[4]);
            Assert.Equal(1220m, t.Totales[5]);
            Assert.Contains(t.Resumen, x => x.Etiqueta == "Neto" && x.Valor == "S/ 1,220.00");
        }

        [Fact]
        public async Task Movimientos_total_es_ingresos_menos_egresos()
        {
            // [0 idcaja, 1 fecha, 2 tipo, 3 concepto, 4 medio, 5 monto, 6 usuario, 7 medio corregido]
            var repo = new RepositorioFalso
            {
                Filas =
                [
                    new object?[] { 1L, new DateTime(2026, 11, 5, 10, 0, 0), "Ingreso", "Sencillo", "EFECTIVO", 50m, "Juan Araujo", "" },
                    new object?[] { 1L, new DateTime(2026, 11, 5, 12, 0, 0), "Egreso", "Flete", "YAPE", 30m, "Juan Araujo", "Si" },
                ],
            };
            var t = await Consultar(repo, "caja-movimientos", Fechas);

            Assert.Equal(8, t.Columnas.Count);
            Assert.All(t.Filas, f => Assert.Equal(t.Columnas.Count, f.Length));
            Assert.Equal(20m, t.Totales![5]);
            Assert.Contains(t.Resumen, x => x.Etiqueta == "Ingresos" && x.Valor == "S/ 50.00");
            Assert.Contains(t.Resumen, x => x.Etiqueta == "Egresos" && x.Valor == "S/ 30.00");
        }

        [Fact]
        public async Task Movimientos_pasa_tipo_y_medio_y_valida_el_tipo()
        {
            var repo = new RepositorioFalso();
            var t = await Consultar(repo, "caja-movimientos", e =>
            {
                Fechas(e);
                e.Tipo = "e";
                e.CodTipoPago = "02";
            });
            Assert.Equal('E', repo.Tipo);
            Assert.Equal("02", repo.Medio);
            Assert.Contains("Solo egresos", t.Filtros);

            await Assert.ThrowsAsync<ReporteInvalidoException>(() => Consultar(new RepositorioFalso(), "caja-movimientos", e =>
            {
                Fechas(e);
                e.Tipo = "X";
            }));
        }

        [Fact]
        public async Task Los_tres_reportes_generan_excel_y_pdf()
        {
            var repo = new RepositorioFalso { Filas = CierresDePrueba() };
            var cierres = await Consultar(repo, "caja-cierres", Fechas);
            var encabezado = new EncabezadoReporte("Mi Stand", "10123456789", "Gamarra", null);

            Assert.True(ReporteExcel.Generar(cierres).Length > 0);
            Assert.True(ReportePdf.Generar(cierres, encabezado, "Juan Araujo").Length > 0);

            var medio = await Consultar(new RepositorioFalso { Filas = [new object?[] { "01", "EFECTIVO", 1L, 10m, 0m, 0m, 10m }] }, "caja-por-medio", Fechas);
            Assert.True(ReporteExcel.Generar(medio).Length > 0);
            Assert.True(ReportePdf.Generar(medio, encabezado, "Juan Araujo").Length > 0);

            var movs = await Consultar(new RepositorioFalso(), "caja-movimientos", Fechas);
            Assert.True(ReporteExcel.Generar(movs).Length > 0);
            Assert.True(ReportePdf.Generar(movs, encabezado, "Juan Araujo").Length > 0);

            // El detalle no tiene fila de totales: Excel y PDF deben salir igual.
            var detalle = await Consultar(
                new RepositorioFalso { Filas = [new object?[] { "Caja", "Monto inicial", null, 100m }, new object?[] { "Caja", "Abierta", null, null }] },
                "caja-detalle", e => e.IdCaja = 1);
            Assert.True(ReporteExcel.Generar(detalle).Length > 0);
            Assert.True(ReportePdf.Generar(detalle, encabezado, "Juan Araujo").Length > 0);

            var mensual = await Consultar(new RepositorioFalso(), "caja-mensual", Fechas);
            Assert.True(ReportePdf.Generar(mensual, encabezado, "-").Length > 0);

            var cambios = await Consultar(new RepositorioFalso(), "cambios-prenda", Fechas);
            Assert.True(ReporteExcel.Generar(cambios).Length > 0);
            Assert.True(ReportePdf.Generar(cambios, encabezado, "-").Length > 0);
        }
    }
}
