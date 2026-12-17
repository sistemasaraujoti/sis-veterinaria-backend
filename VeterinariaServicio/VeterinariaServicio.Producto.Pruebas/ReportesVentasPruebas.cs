using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Pruebas
{
    /// <summary>Reportes de ventas y utilidad (Fase 1): armado de columnas, totales, filtros y archivos Excel/PDF.</summary>
    public class ReportesVentasPruebas
    {
        private class RepositorioFalso : IReporteRepository
        {
            public List<object?[]> Filas { get; set; } = [];
            public (string? Categoria, string? Usuario)? FiltrosProducto { get; private set; }
            public char? Agrupar { get; private set; }
            public char? Nivel { get; private set; }

            public Task<List<object?[]>> VentasPorProducto(DateTime desde, DateTime hasta, string? idCategoria, string? codUsuario)
            {
                FiltrosProducto = (idCategoria, codUsuario);
                return Task.FromResult(Filas);
            }
            public Task<List<object?[]>> VentasPorMedioPago(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> VentasPorPeriodo(DateTime desde, DateTime hasta, char agrupar)
            {
                Agrupar = agrupar;
                return Task.FromResult(Filas);
            }
            public Task<List<object?[]>> VentasPorUsuario(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> VentasPorCliente(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> VentasPorCategoria(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> VentasAnuladas(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> CajaCierres(DateTime desde, DateTime hasta, string? codUsuario, bool soloDiferencias) => Task.FromResult(Filas);
            public Task<List<object?[]>> CajaPorMedio(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> CajaMensual(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> CajaDetalle(long idCaja) => Task.FromResult(Filas);
            public Task<List<object?[]>> CambiosPrenda(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> CajaMovimientos(DateTime desde, DateTime hasta, char? tipo, string? codTipoPago) => Task.FromResult(Filas);
            public Task<List<object?[]>> MargenUtilidad(DateTime desde, DateTime hasta, char nivel)
            {
                Nivel = nivel;
                return Task.FromResult(Filas);
            }
            public Task<List<object?[]>> StockBajo(char filtro, string? idCategoria) => Task.FromResult(Filas);
            public Task<List<object?[]>> StockValorizado(char nivel, string? idCategoria) => Task.FromResult(Filas);
            public Task<List<object?[]>> SinMovimiento(int dias, DateTime hoy) => Task.FromResult(Filas);
            public Task<List<object?[]>> MovimientosPorOrigen(DateTime desde, DateTime hasta) => Task.FromResult(Filas);
            public Task<List<object?[]>> Kardex(string idProducto, DateTime desde, DateTime hasta, string? idMaterial, string? idTalla) => Task.FromResult(Filas);
            public Task<string?> NombreProducto(string idProducto) => Task.FromResult<string?>("Jean Slim");
            public Task<string?> NombreCategoria(string idCategoria) => Task.FromResult<string?>("Polos");
            public Task<string> NombreUsuario(string dni) => Task.FromResult("Juan Araujo");
        }

        private static ConsultaReporte.Ejecuta Pide(string nombre, Action<ConsultaReporte.Ejecuta>? ajustar = null)
        {
            var e = new ConsultaReporte.Ejecuta { Nombre = nombre, Desde = new DateTime(2026, 11, 1), Hasta = new DateTime(2026, 11, 13) };
            ajustar?.Invoke(e);
            return e;
        }

        private static Task<ReporteTabla> Consultar(RepositorioFalso repo, ConsultaReporte.Ejecuta e) =>
            new ConsultaReporte.Manejador(repo).Handle(e, CancellationToken.None);

        // ---- Validaciones comunes ----
        [Fact]
        public async Task Un_reporte_que_no_existe_da_no_encontrado()
        {
            await Assert.ThrowsAsync<ReporteNoEncontradoException>(() => Consultar(new RepositorioFalso(), Pide("inventado")));
        }

        [Fact]
        public async Task Sin_fechas_es_invalido()
        {
            var e = Pide("ventas-por-medio-pago", x => x.Hasta = null);
            await Assert.ThrowsAsync<ReporteInvalidoException>(() => Consultar(new RepositorioFalso(), e));
        }

        [Fact]
        public async Task Desde_mayor_que_hasta_es_invalido()
        {
            var e = Pide("ventas-por-medio-pago", x => { x.Desde = new DateTime(2026, 11, 10); x.Hasta = new DateTime(2026, 11, 1); });
            await Assert.ThrowsAsync<ReporteInvalidoException>(() => Consultar(new RepositorioFalso(), e));
        }

        // ---- Ventas por producto ----
        [Fact]
        public async Task Por_producto_calcula_totales_y_porcentajes()
        {
            var repo = new RepositorioFalso
            {
                Filas =
                [
                    new object?[] { "P-1", "Jean", "Jeans", "Denim", "30", "Efectivo", 6L, 300m, 4L },
                    new object?[] { "P-2", "Polo", "Polos", "Algodón", "M", "Yape", 14L, 100m, 5L },
                ]
            };

            var t = await Consultar(repo, Pide("ventas-por-producto"));

            Assert.Equal(8, t.Columnas.Count);
            Assert.Equal("Jeans Jean", t.Filas[0][1]);
            Assert.Equal(2, t.Filas.Count);
            Assert.Equal(75.0m, t.Filas[0][7]);   // 300 de 400
            Assert.Equal(25.0m, t.Filas[1][7]);
            Assert.Equal(20L, t.Totales![5]);
            Assert.Equal(400m, t.Totales![6]);
            Assert.Equal("Del 01/11/2026 al 13/11/2026", t.Filtros);
            Assert.All(t.Filas, f => Assert.Equal(t.Columnas.Count, f.Length));
            Assert.Equal(t.Columnas.Count, t.Totales!.Length);
        }

        [Fact]
        public async Task Por_producto_pasa_los_filtros_y_los_escribe_en_el_texto()
        {
            var repo = new RepositorioFalso();
            var t = await Consultar(repo, Pide("ventas-por-producto", x => { x.IdCategoria = " 001 "; x.CodUsuario = "12345678"; }));

            Assert.Equal(("001", "12345678"), repo.FiltrosProducto);
            Assert.Contains("Categoría: Polos", t.Filtros);
            Assert.Contains("Usuario: Juan Araujo", t.Filtros);
        }

        [Fact]
        public async Task Sin_ventas_el_reporte_sale_vacio_con_totales_en_cero()
        {
            var t = await Consultar(new RepositorioFalso(), Pide("ventas-por-producto"));

            Assert.Empty(t.Filas);
            Assert.Equal(0m, t.Totales![6]);
            Assert.Equal(0m, t.Totales![7]);
        }

        // ---- Otros reportes ----
        [Fact]
        public async Task Por_medio_de_pago_suma_comprobantes_y_total()
        {
            var repo = new RepositorioFalso
            {
                Filas = [new object?[] { "01", "Efectivo", 3L, 90m }, new object?[] { "02", "Yape", 1L, 30m }]
            };

            var t = await Consultar(repo, Pide("ventas-por-medio-pago"));

            Assert.Equal(4L, t.Totales![1]);
            Assert.Equal(120m, t.Totales![2]);
            Assert.Equal(0m, t.Totales![3]);
            Assert.Equal(120m, t.Totales![4]);
            Assert.Equal(75.0m, t.Filas[0][5]);
        }

        [Fact]
        public async Task Por_medio_de_pago_muestra_aparte_la_diferencia_de_los_cambios()
        {
            var repo = new RepositorioFalso
            {
                Filas = [new object?[] { "01", "Efectivo", 3L, 90m, 0m }, new object?[] { "02", "Yape", 1L, 21m, 9m }]
            };

            var t = await Consultar(repo, Pide("ventas-por-medio-pago"));

            Assert.Equal(111m, t.Totales![2]);   // boletas
            Assert.Equal(9m, t.Totales![3]);     // cambios
            Assert.Equal(120m, t.Totales![4]);   // total cobrado
            Assert.Equal(30m, t.Filas[1][4]);    // yape = 21 + 9
        }

        [Fact]
        public async Task Por_producto_marca_la_fila_de_diferencia_de_cambio_con_cero_unidades()
        {
            var repo = new RepositorioFalso
            {
                Filas =
                [
                    new object?[] { "P-1", "Jean", "Jeans", "Denim", "30", "Efectivo", 6L, 300m, 4L, false },
                    new object?[] { "P-2", "Polo", "Polos", "Algodón", "M", "Yape", 0L, 9m, 0L, true },
                ]
            };

            var t = await Consultar(repo, Pide("ventas-por-producto"));

            Assert.Equal(309m, t.Totales![6]);
            Assert.Equal(6L, t.Totales![5]);
            Assert.Equal("Polos Polo (Dif. cambio)", t.Filas[1][1]);
            Assert.Equal(0L, t.Filas[1][5]);
            Assert.Equal("Productos (filas)", t.Resumen![2].Etiqueta);
            Assert.Equal("1", t.Resumen![2].Valor);
        }

        [Fact]
        public async Task Por_periodo_agrupa_por_dia_por_defecto_y_por_mes_si_se_pide()
        {
            var repo = new RepositorioFalso { Filas = [new object?[] { new DateTime(2026, 11, 1), 2L, 5L, 100m }] };

            var porDia = await Consultar(repo, Pide("ventas-por-periodo"));
            Assert.Equal('D', repo.Agrupar);
            Assert.Equal(TipoColumna.Fecha, porDia.Columnas[0].Tipo);
            Assert.Equal(50m, porDia.Filas[0][6]);   // promedio por comprobante

            var porMes = await Consultar(repo, Pide("ventas-por-periodo", x => x.Agrupar = "m"));
            Assert.Equal('M', repo.Agrupar);
            Assert.Equal("Mes", porMes.Columnas[0].Titulo);
            Assert.Equal("11/2026", porMes.Filas[0][0]);
        }

        [Fact]
        public async Task Por_periodo_rechaza_una_agrupacion_desconocida()
        {
            await Assert.ThrowsAsync<ReporteInvalidoException>(
                () => Consultar(new RepositorioFalso(), Pide("ventas-por-periodo", x => x.Agrupar = "X")));
        }

        [Fact]
        public async Task Margen_por_producto_no_muestra_talla_y_por_talla_si()
        {
            var repo = new RepositorioFalso
            {
                Filas = [new object?[] { "P-1", "Jean", "30", 2L, 200m, 120m, 80m, 40.0m, false }]
            };

            var porProducto = await Consultar(repo, Pide("margen-utilidad"));
            Assert.Equal('P', repo.Nivel);
            Assert.DoesNotContain(porProducto.Columnas, c => c.Titulo == "Talla");
            Assert.Equal(porProducto.Columnas.Count, porProducto.Filas[0].Length);
            Assert.Equal(porProducto.Columnas.Count, porProducto.Totales!.Length);

            var porTalla = await Consultar(repo, Pide("margen-utilidad", x => x.Nivel = "t"));
            Assert.Equal('T', repo.Nivel);
            Assert.Contains(porTalla.Columnas, c => c.Titulo == "Talla");
            Assert.Equal(porTalla.Columnas.Count, porTalla.Filas[0].Length);
            Assert.Equal(porTalla.Columnas.Count, porTalla.Totales!.Length);
        }

        [Fact]
        public async Task Margen_total_calcula_utilidad_y_porcentaje()
        {
            var repo = new RepositorioFalso
            {
                Filas =
                [
                    new object?[] { "P-1", "Jean", "", 2L, 200m, 120m, 80m, 40.0m, false },
                    new object?[] { "P-2", "Polo", "", 1L, 50m, 0m, 50m, 100.0m, true },
                ]
            };

            var t = await Consultar(repo, Pide("margen-utilidad"));

            // columnas: Código, Producto, Unidades, Venta, Costo, Utilidad, Margen, Sin P. compra
            Assert.Equal(250m, t.Totales![3]);
            Assert.Equal(120m, t.Totales![4]);
            Assert.Equal(130m, t.Totales![5]);
            Assert.Equal(52.0m, t.Totales![6]);
            Assert.Equal("Sí", t.Filas[1][7]);
            Assert.Contains("1 producto(s) no tienen precio de compra", t.Nota);
        }

        [Fact]
        public async Task Anuladas_deja_claro_que_no_estan_en_los_demas_reportes()
        {
            var repo = new RepositorioFalso
            {
                Filas = [new object?[] { 5L, "B001-00000005", new DateTime(2026, 11, 2), "Cliente", 40m, new DateTime(2026, 11, 2, 15, 30, 0), "Juan Araujo", "Error de digitación" }]
            };

            var t = await Consultar(repo, Pide("ventas-anuladas"));

            Assert.Equal(40m, t.Totales![3]);
            Assert.Contains("NO están incluidas", t.Nota);
            Assert.Equal(t.Columnas.Count, t.Filas[0].Length);
        }

        // ---- Archivos ----
        private static ReporteTabla TablaDeEjemplo() => new()
        {
            Nombre = "ventas-por-medio-pago",
            Titulo = "Ventas por medio de pago",
            Filtros = "Del 01/11/2026 al 13/11/2026",
            Columnas = [new("Medio de pago"), new("Comprobantes", TipoColumna.Entero), new("Total S/", TipoColumna.Monto), new("%", TipoColumna.Porcentaje)],
            Filas = [new object?[] { "Efectivo", 3L, 90m, 75.0m }, new object?[] { "Yape", 1L, 30m, 25.0m }],
            Totales = ["TOTAL", 4L, 120m, 100m],
            Resumen = [new("Total vendido", "S/ 120.00")],
            Nota = "Solo ventas vigentes.",
        };

        [Fact]
        public void El_pdf_se_genera_con_y_sin_filas_y_sin_logo()
        {
            var encabezado = new EncabezadoReporte("Mi Empresa", "10123456789", "Gamarra", null);

            var conFilas = ReportePdf.Generar(TablaDeEjemplo(), encabezado, "Juan Araujo");
            Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(conFilas, 0, 4));

            var vacia = TablaDeEjemplo();
            vacia.Filas = [];
            vacia.Totales = null;
            var sinFilas = ReportePdf.Generar(vacia, encabezado, "-");
            Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(sinFilas, 0, 4));
        }

        [Fact]
        public void El_pdf_con_muchas_columnas_sale_apaisado_sin_error()
        {
            var t = new ReporteTabla
            {
                Titulo = "Ancho",
                Filtros = "",
                Columnas = Enumerable.Range(1, 9).Select(i => new ColumnaReporte("C" + i)).ToList(),
                Filas = [Enumerable.Range(1, 9).Select(i => (object?)("v" + i)).ToArray()],
            };

            var pdf = ReportePdf.Generar(t, new EncabezadoReporte("E", "", "", null), "-");
            Assert.True(pdf.Length > 500);
        }

        [Fact]
        public void El_formato_de_pdf_coincide_con_el_del_excel()
        {
            Assert.Equal("1,284.50", ReportePdf.Formatear(TipoColumna.Monto, 1284.5m));
            Assert.Equal("1,234", ReportePdf.Formatear(TipoColumna.Entero, 1234L));
            Assert.Equal("12.5 %", ReportePdf.Formatear(TipoColumna.Porcentaje, 12.5m));
            Assert.Equal("05/11/2026", ReportePdf.Formatear(TipoColumna.Fecha, new DateTime(2026, 11, 5)));
            Assert.Equal("05/11/2026 15:30", ReportePdf.Formatear(TipoColumna.FechaHora, new DateTime(2026, 11, 5, 15, 30, 0)));
            Assert.Equal("", ReportePdf.Formatear(TipoColumna.Monto, null));
        }

        [Fact]
        public void El_excel_de_una_tabla_trae_la_nota_y_los_totales()
        {
            var bytes = ReporteExcel.Generar(TablaDeEjemplo());
            using var libro = new ClosedXML.Excel.XLWorkbook(new MemoryStream(bytes));
            var hoja = libro.Worksheet(1);

            Assert.Equal("Ventas por medio de pago", hoja.Cell(1, 1).GetString());
            Assert.Equal("Efectivo", hoja.Cell(6, 1).GetString());
            Assert.Equal("TOTAL", hoja.Cell(8, 1).GetString());
            Assert.Equal(75.0m, hoja.Cell(6, 4).GetValue<decimal>());
            Assert.Equal("Solo ventas vigentes.", hoja.Cell(10, 1).GetString());
        }

        // ---- Exportar (caso de uso) ----
        private class EmpresaFalsa : IEmpresaRepository
        {
            public Task<VeterinariaServicio.Producto.Dominio.Models.Empresa?> Obtener() =>
                Task.FromResult<VeterinariaServicio.Producto.Dominio.Models.Empresa?>(
                    new() { RazonSocial = "Razón S.A.", NombreComercial = "Mi Stand", Ruc = "10123456789", Direccion = "Gamarra" });
            public Task Guardar(VeterinariaServicio.Producto.Dominio.Models.Empresa empresa, string? codUsuario) => throw new NotSupportedException();
            public Task<int> GuardarLogo(byte[] logo, string tipoContenido, string? codUsuario) => throw new NotSupportedException();
            public Task<int> EliminarLogo(string? codUsuario) => throw new NotSupportedException();
            public Task<VeterinariaServicio.Producto.Dominio.Models.LogoEmpresa?> ObtenerLogo() => Task.FromResult<VeterinariaServicio.Producto.Dominio.Models.LogoEmpresa?>(null);
        }

        private class MediadorFalso : MediatR.IMediator
        {
            private readonly RepositorioFalso _repo;
            public MediadorFalso(RepositorioFalso repo) => _repo = repo;

            public Task<TResponse> Send<TResponse>(MediatR.IRequest<TResponse> request, CancellationToken cancellationToken = default)
            {
                var tarea = new ConsultaReporte.Manejador(_repo).Handle((ConsultaReporte.Ejecuta)(object)request, cancellationToken);
                return (Task<TResponse>)(object)tarea;
            }
            public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : MediatR.IRequest => throw new NotSupportedException();
            public Task<object?> Send(object request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
            public IAsyncEnumerable<TResponse> CreateStream<TResponse>(MediatR.IStreamRequest<TResponse> request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
            public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
            public Task Publish(object notification, CancellationToken cancellationToken = default) => throw new NotSupportedException();
            public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default) where TNotification : MediatR.INotification => throw new NotSupportedException();
        }

        private static Task<ArchivoReporte> Exportar(string formato)
        {
            var repo = new RepositorioFalso { Filas = [new object?[] { "01", "Efectivo", 3L, 90m }] };
            var manejador = new ExportarReporte.Manejador(new MediadorFalso(repo), new EmpresaFalsa(), repo);
            return manejador.Handle(
                new ExportarReporte.Ejecuta { Consulta = Pide("ventas-por-medio-pago"), Formato = formato, EmitidoPor = "12345678" },
                CancellationToken.None);
        }

        [Fact]
        public async Task Exportar_xlsx_devuelve_un_zip_con_nombre_de_archivo()
        {
            var a = await Exportar("XLSX");
            Assert.Equal("PK", System.Text.Encoding.ASCII.GetString(a.Contenido, 0, 2));
            Assert.Equal("ventas-por-medio-pago_20261101_20261113.xlsx", a.NombreArchivo);
            Assert.Equal(ReporteExcel.TipoContenido, a.TipoContenido);
        }

        [Fact]
        public async Task Exportar_pdf_devuelve_un_pdf()
        {
            var a = await Exportar("pdf");
            Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(a.Contenido, 0, 4));
            Assert.EndsWith(".pdf", a.NombreArchivo);
        }

        [Fact]
        public async Task Exportar_con_un_formato_desconocido_es_invalido()
        {
            await Assert.ThrowsAsync<ReporteInvalidoException>(() => Exportar("docx"));
        }
    }
}
