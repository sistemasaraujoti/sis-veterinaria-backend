using System.Globalization;
using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>
    /// Arma un reporte (columnas, filas, totales y resumen) a partir de su nombre y filtros.
    /// Nombres de la Fase 1 (Ventas y utilidad): ventas-por-producto, ventas-por-medio-pago, ventas-por-periodo,
    /// ventas-por-usuario, ventas-por-cliente, ventas-por-categoria, ventas-anuladas, margen-utilidad.
    /// Las fases siguientes agregan sus nombres aquí.
    /// </summary>
    public class ConsultaReporte
    {
        public class Ejecuta : IRequest<ReporteTabla>
        {
            public string Nombre { get; set; } = string.Empty;
            public DateTime? Desde { get; set; }
            public DateTime? Hasta { get; set; }

            /// <summary>Solo ventas-por-producto: categoría (opcional).</summary>
            public string? IdCategoria { get; set; }

            /// <summary>Solo ventas-por-producto: DNI del usuario que vendió (opcional).</summary>
            public string? CodUsuario { get; set; }

            /// <summary>Solo ventas-por-periodo: D = por día (por defecto), M = por mes.</summary>
            public string? Agrupar { get; set; }

            /// <summary>Solo margen-utilidad: P = por producto (por defecto), T = por producto y talla.</summary>
            public string? Nivel { get; set; }

            /// <summary>Solo stock-bajo: T todos (por defecto), A agotados, B bajos.</summary>
            public string? Filtro { get; set; }

            /// <summary>Solo sin-movimiento: días sin ventas (1 a 3650; por defecto 60).</summary>
            public int? Dias { get; set; }

            /// <summary>Solo kardex: código del producto (obligatorio), y material/talla opcionales.</summary>
            public string? IdProducto { get; set; }
            public string? IdMaterial { get; set; }
            public string? IdTalla { get; set; }

            /// <summary>Solo caja-cierres: true = solo cajas cerradas con diferencia (CodUsuario filtra por quien abrió o cerró).</summary>
            public bool SoloDiferencias { get; set; }

            /// <summary>Solo caja-movimientos: I ingresos, E egresos (vacío = ambos).</summary>
            public string? Tipo { get; set; }

            /// <summary>Solo caja-movimientos: código del medio de pago (vacío = todos).</summary>
            public string? CodTipoPago { get; set; }

            /// <summary>Solo caja-detalle: número de la caja (obligatorio).</summary>
            public long? IdCaja { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, ReporteTabla>
        {
            private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
            private readonly IReporteRepository _repositorio;

            public Manejador(IReporteRepository repositorio) => _repositorio = repositorio;

            public async Task<ReporteTabla> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                var nombre = (r.Nombre ?? string.Empty).Trim().ToLowerInvariant();
                if (!Nombres.Contains(nombre))
                {
                    throw new ReporteNoEncontradoException(nombre);
                }

                // Los reportes de stock son una foto de hoy y el detalle de caja es de una caja: no llevan fechas.
                if (SinFechas.Contains(nombre))
                {
                    return nombre switch
                    {
                        "stock-bajo" => await StockBajo(r),
                        "stock-valorizado" => await StockValorizado(r),
                        "caja-detalle" => await CajaDetalle(r),
                        _ => await SinMov(r),
                    };
                }

                if (r.Desde is null || r.Hasta is null)
                {
                    throw new ReporteInvalidoException("Indique las dos fechas del reporte");
                }

                var desde = r.Desde.Value.Date;
                var hasta = r.Hasta.Value.Date;
                if (desde > hasta)
                {
                    throw new ReporteInvalidoException("La fecha \"Desde\" no puede ser posterior a \"Hasta\"");
                }

                var rango = $"Del {desde.ToString("dd/MM/yyyy", Inv)} al {hasta.ToString("dd/MM/yyyy", Inv)}";

                return nombre switch
                {
                    "movimientos-por-origen" => MovimientosOrigen(await _repositorio.MovimientosPorOrigen(desde, hasta), rango),
                    "kardex" => await Kardex(r, desde, hasta, rango),
                    "ventas-por-producto" => await PorProducto(r, desde, hasta, rango),
                    "ventas-por-medio-pago" => PorMedioPago(await _repositorio.VentasPorMedioPago(desde, hasta), rango),
                    "ventas-por-periodo" => await PorPeriodo(r, desde, hasta, rango),
                    "ventas-por-usuario" => PorUsuario(await _repositorio.VentasPorUsuario(desde, hasta), rango),
                    "ventas-por-cliente" => PorCliente(await _repositorio.VentasPorCliente(desde, hasta), rango),
                    "ventas-por-categoria" => PorCategoria(await _repositorio.VentasPorCategoria(desde, hasta), rango),
                    "ventas-anuladas" => Anuladas(await _repositorio.VentasAnuladas(desde, hasta), rango),
                    "margen-utilidad" => await Margen(r, desde, hasta, rango),
                    "caja-cierres" => await CajaCierres(r, desde, hasta, rango),
                    "caja-por-medio" => CajaPorMedio(await _repositorio.CajaPorMedio(desde, hasta), rango),
                    "caja-movimientos" => await CajaMovimientos(r, desde, hasta, rango),
                    "caja-mensual" => CajaMensual(await _repositorio.CajaMensual(desde, hasta), rango),
                    "cambios-prenda" => CambiosPrenda(await _repositorio.CambiosPrenda(desde, hasta), rango),
                    _ => throw new ReporteNoEncontradoException(nombre),
                };
            }

            private static readonly HashSet<string> Nombres =
            [
                "ventas-por-producto", "ventas-por-medio-pago", "ventas-por-periodo", "ventas-por-usuario",
                "ventas-por-cliente", "ventas-por-categoria", "ventas-anuladas", "margen-utilidad",
                "stock-bajo", "stock-valorizado", "sin-movimiento", "movimientos-por-origen", "kardex",
                "caja-cierres", "caja-por-medio", "caja-movimientos", "caja-mensual", "caja-detalle", "cambios-prenda",
            ];

            /// <summary>Reportes sin rango de fechas: los de stock (foto de hoy) y el detalle de una caja.</summary>
            private static readonly HashSet<string> SinFechas = ["stock-bajo", "stock-valorizado", "sin-movimiento", "caja-detalle"];

            /// <summary>Fecha de hoy en Lima (UTC-5, sin horario de verano).</summary>
            private static DateTime HoyLima() => DateTime.UtcNow.AddHours(-5).Date;

            private static string? Limpio(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

            private static string Fecha(DateTime d) => d.ToString("dd/MM/yyyy", Inv);

            private const string NotaVigentes = "Solo incluye ventas vigentes; las ventas anuladas no se cuentan.";

            // ---------------------------------------------------------------------------------
            // Ayudas
            // ---------------------------------------------------------------------------------
            private static decimal Dec(object? v) => v is null ? 0m : Convert.ToDecimal(v, Inv);
            private static long Ent(object? v) => v is null ? 0L : Convert.ToInt64(v, Inv);
            private static decimal Suma(List<object?[]> filas, int col) => filas.Sum(f => Dec(f[col]));
            private static decimal Pct(decimal parte, decimal total) => total == 0m ? 0m : Math.Round(parte / total * 100m, 1);
            private static string Soles(decimal monto) => "S/ " + monto.ToString("#,##0.00", Inv);
            private static string Num(long n) => n.ToString("#,##0", Inv);

            private static ReporteTabla Nueva(string nombre, string titulo, string filtros) =>
                new() { Nombre = nombre, Titulo = titulo, Filtros = filtros };

            // ---------------------------------------------------------------------------------
            // 1) Ventas por producto, material y talla
            //    Filas: [0 id, 1 descripcion, 2 categoria, 3 material, 4 talla, 5 unidades, 6 total, 7 comprobantes]
            // ---------------------------------------------------------------------------------
            private async Task<ReporteTabla> PorProducto(Ejecuta r, DateTime desde, DateTime hasta, string rango)
            {
                var idCategoria = string.IsNullOrWhiteSpace(r.IdCategoria) ? null : r.IdCategoria.Trim();
                var codUsuario = string.IsNullOrWhiteSpace(r.CodUsuario) ? null : r.CodUsuario.Trim();
                var filas = await _repositorio.VentasPorProducto(desde, hasta, idCategoria, codUsuario);

                var filtros = rango;
                if (idCategoria is not null)
                    filtros += " · Categoría: " + (await _repositorio.NombreCategoria(idCategoria) ?? idCategoria);
                if (codUsuario is not null)
                    filtros += " · Usuario: " + await _repositorio.NombreUsuario(codUsuario);

                var total = Suma(filas, 7);
                var unidades = filas.Sum(f => Ent(f[6]));
                var cambios = filas.Where(EsCambio).Sum(f => Dec(f[7]));

                var t = Nueva("ventas-por-producto", "Ventas por producto y talla", filtros);
                t.Columnas =
                [
                    new("Código"), new("Producto"), new("Material"), new("Talla"), new("Medio Pago"),
                    new("Unidades", TipoColumna.Entero), new("Total S/", TipoColumna.Monto), new("% del total", TipoColumna.Porcentaje),
                ];
                t.Filas = filas.Select(f => new object?[]
                {
                    f[0], $"{f[2]} {f[1]}".Trim() + (EsCambio(f) ? " (Dif. cambio)" : ""), f[3], f[4], f[5],
                    Ent(f[6]), Dec(f[7]), Pct(Dec(f[7]), total),
                }).ToList();
                t.Totales = ["TOTAL", "", "", "", "", unidades, total, filas.Count == 0 ? 0m : 100m];
                t.Resumen =
                [
                    new("Total vendido", cambios > 0 ? $"{Soles(total)} (incl. {Soles(cambios)} por cambios)" : Soles(total)),
                    new("Unidades", Num(unidades)),
                    new("Productos (filas)", Num(filas.Count(f => !EsCambio(f)))),
                ];
                t.Nota = cambios > 0 ? NotaVigentes + NotaCambios : NotaVigentes;
                return t;
            }

            /// <summary>true si la fila es la diferencia cobrada en un cambio de prenda (columna 9 del reporte).</summary>
            private static bool EsCambio(object?[] f) => f.Length > 9 && f[9] is bool b && b;

            /// <summary>Valor de la columna de cambios (0 si la fila no la trae).</summary>
            private static decimal Cambios(object?[] f, int i) => f.Length > i ? Dec(f[i]) : 0m;

            private const string NotaColumnasCambios =
                " Ventas boletas = lo declarado a SUNAT; Dif. cambios = lo cobrado de más en cambios de prenda (sin comprobante); Total cobrado = ambos.";

            private const string NotaCambios =
                " Incluye diferencias cobradas por cambios de prenda (sin comprobante; no van a SUNAT).";

            // ---------------------------------------------------------------------------------
            // 2) Ventas por medio de pago.  Filas: [0 cod, 1 medio, 2 comprobantes, 3 total]
            // ---------------------------------------------------------------------------------
            private static ReporteTabla PorMedioPago(List<object?[]> filas, string rango)
            {
                var boletas = Suma(filas, 3);
                var cambios = filas.Sum(f => Cambios(f, 4));
                var cobrado = boletas + cambios;
                var comprobantes = filas.Sum(f => Ent(f[2]));

                var t = Nueva("ventas-por-medio-pago", "Ventas por medio de pago", rango);
                t.Columnas =
                [
                    new("Medio de pago"), new("Comprobantes", TipoColumna.Entero),
                    new("Ventas boletas S/", TipoColumna.Monto), new("Dif. cambios S/", TipoColumna.Monto),
                    new("Total cobrado S/", TipoColumna.Monto), new("% del total", TipoColumna.Porcentaje),
                ];
                t.Filas = filas.Select(f => new object?[]
                {
                    f[1], Ent(f[2]), Dec(f[3]), Cambios(f, 4), Dec(f[3]) + Cambios(f, 4), Pct(Dec(f[3]) + Cambios(f, 4), cobrado),
                }).ToList();
                t.Totales = ["TOTAL", comprobantes, boletas, cambios, cobrado, filas.Count == 0 ? 0m : 100m];
                t.Resumen = [new("Total cobrado", Soles(cobrado)), new("Comprobantes", Num(comprobantes))];
                t.Nota = NotaVigentes + NotaColumnasCambios;
                return t;
            }

            // ---------------------------------------------------------------------------------
            // 3) Ventas por dia o mes.  Filas: [0 periodo, 1 comprobantes, 2 unidades, 3 total]
            // ---------------------------------------------------------------------------------
            private async Task<ReporteTabla> PorPeriodo(Ejecuta r, DateTime desde, DateTime hasta, string rango)
            {
                var agrupar = string.IsNullOrWhiteSpace(r.Agrupar) ? 'D' : char.ToUpperInvariant(r.Agrupar.Trim()[0]);
                if (agrupar != 'D' && agrupar != 'M')
                {
                    throw new ReporteInvalidoException("Agrupar por día (D) o por mes (M)");
                }

                var filas = await _repositorio.VentasPorPeriodo(desde, hasta, agrupar);
                var boletas = Suma(filas, 3);
                var cambios = filas.Sum(f => Cambios(f, 4));
                var total = boletas + cambios;
                var comprobantes = filas.Sum(f => Ent(f[1]));
                var unidades = filas.Sum(f => Ent(f[2]));
                var porMes = agrupar == 'M';

                var t = Nueva("ventas-por-periodo", porMes ? "Ventas por mes" : "Ventas por día", rango);
                t.Columnas =
                [
                    porMes ? new("Mes") : new ColumnaReporte("Fecha", TipoColumna.Fecha),
                    new("Comprobantes", TipoColumna.Entero), new("Unidades", TipoColumna.Entero),
                    new("Ventas boletas S/", TipoColumna.Monto), new("Dif. cambios S/", TipoColumna.Monto),
                    new("Total cobrado S/", TipoColumna.Monto), new("Promedio por comprobante S/", TipoColumna.Monto),
                ];
                t.Filas = filas.Select(f => new object?[]
                {
                    porMes ? Convert.ToDateTime(f[0], Inv).ToString("MM/yyyy", Inv) : f[0],
                    Ent(f[1]), Ent(f[2]), Dec(f[3]), Cambios(f, 4), Dec(f[3]) + Cambios(f, 4),
                    Ent(f[1]) == 0 ? 0m : Math.Round(Dec(f[3]) / Ent(f[1]), 2),
                }).ToList();
                t.Totales = ["TOTAL", comprobantes, unidades, boletas, cambios, total, comprobantes == 0 ? 0m : Math.Round(boletas / comprobantes, 2)];
                t.Resumen =
                [
                    new("Total cobrado", Soles(total)),
                    new("Comprobantes", Num(comprobantes)),
                    new(porMes ? "Meses con ventas" : "Días con ventas", Num(filas.Count)),
                ];
                t.Nota = NotaVigentes + " Solo salen los periodos con ventas o cambios." + NotaColumnasCambios + " Los cambios cuentan en el día (o mes) en que se hicieron.";
                return t;
            }

            // ---------------------------------------------------------------------------------
            // 4) Ventas por usuario.  Filas: [0 cod, 1 usuario, 2 comprobantes, 3 unidades, 4 total]
            // ---------------------------------------------------------------------------------
            private static ReporteTabla PorUsuario(List<object?[]> filas, string rango)
            {
                var boletas = Suma(filas, 4);
                var cambios = filas.Sum(f => Cambios(f, 5));
                var total = boletas + cambios;
                var comprobantes = filas.Sum(f => Ent(f[2]));
                var unidades = filas.Sum(f => Ent(f[3]));

                var t = Nueva("ventas-por-usuario", "Ventas por usuario", rango);
                t.Columnas =
                [
                    new("Usuario"), new("Comprobantes", TipoColumna.Entero), new("Unidades", TipoColumna.Entero),
                    new("Ventas boletas S/", TipoColumna.Monto), new("Dif. cambios S/", TipoColumna.Monto),
                    new("Total cobrado S/", TipoColumna.Monto), new("% del total", TipoColumna.Porcentaje),
                ];
                t.Filas = filas.Select(f => new object?[]
                {
                    f[1], Ent(f[2]), Ent(f[3]), Dec(f[4]), Cambios(f, 5), Dec(f[4]) + Cambios(f, 5), Pct(Dec(f[4]) + Cambios(f, 5), total),
                }).ToList();
                t.Totales = ["TOTAL", comprobantes, unidades, boletas, cambios, total, filas.Count == 0 ? 0m : 100m];
                t.Resumen = [new("Total cobrado", Soles(total)), new("Comprobantes", Num(comprobantes)), new("Usuarios", Num(filas.Count))];
                t.Nota = NotaVigentes + NotaColumnasCambios + " El cambio cuenta al usuario que lo registró.";
                return t;
            }

            // ---------------------------------------------------------------------------------
            // 5) Ventas por cliente.  Filas: [0 idcliente, 1 numdoc, 2 cliente, 3 comprobantes, 4 total, 5 ultima compra]
            // ---------------------------------------------------------------------------------
            private static ReporteTabla PorCliente(List<object?[]> filas, string rango)
            {
                var total = Suma(filas, 4);
                var comprobantes = filas.Sum(f => Ent(f[3]));

                var t = Nueva("ventas-por-cliente", "Ventas por cliente", rango);
                t.Columnas =
                [
                    new("Documento"), new("Cliente"), new("Comprobantes", TipoColumna.Entero),
                    new("Total S/", TipoColumna.Monto), new("Última compra", TipoColumna.Fecha),
                ];
                t.Filas = filas.Select(f => new object?[] { f[1], f[2], Ent(f[3]), Dec(f[4]), f[5] }).ToList();
                t.Totales = ["TOTAL", "", comprobantes, total, null];
                t.Resumen = [new("Total vendido", Soles(total)), new("Clientes", Num(filas.Count)), new("Comprobantes", Num(comprobantes))];
                t.Nota = NotaVigentes;
                return t;
            }

            // ---------------------------------------------------------------------------------
            // 6) Ventas por categoria y material.  Filas: [0 categoria, 1 material, 2 unidades, 3 total, 4 comprobantes]
            // ---------------------------------------------------------------------------------
            private static ReporteTabla PorCategoria(List<object?[]> filas, string rango)
            {
                var total = Suma(filas, 3);
                var unidades = filas.Sum(f => Ent(f[2]));

                var t = Nueva("ventas-por-categoria", "Ventas por categoría y material", rango);
                t.Columnas =
                [
                    new("Categoría"), new("Material"), new("Unidades", TipoColumna.Entero),
                    new("Total S/", TipoColumna.Monto), new("% del total", TipoColumna.Porcentaje),
                ];
                t.Filas = filas.Select(f => new object?[] { f[0], f[1], Ent(f[2]), Dec(f[3]), Pct(Dec(f[3]), total) }).ToList();
                t.Totales = ["TOTAL", "", unidades, total, filas.Count == 0 ? 0m : 100m];
                t.Resumen = [new("Total vendido", Soles(total)), new("Unidades", Num(unidades)), new("Filas", Num(filas.Count))];
                t.Nota = NotaVigentes;
                return t;
            }

            // ---------------------------------------------------------------------------------
            // 7) Ventas anuladas.  Filas: [0 idventa, 1 comprobante, 2 emision, 3 cliente, 4 total, 5 fecha anulacion, 6 usuario, 7 motivo]
            // ---------------------------------------------------------------------------------
            private static ReporteTabla Anuladas(List<object?[]> filas, string rango)
            {
                var total = Suma(filas, 4);

                var t = Nueva("ventas-anuladas", "Ventas anuladas", rango);
                t.Columnas =
                [
                    new("Comprobante"), new("Emisión", TipoColumna.Fecha), new("Cliente"), new("Total S/", TipoColumna.Monto),
                    new("Anulada el", TipoColumna.FechaHora), new("Anulada por"), new("Motivo"),
                ];
                t.Filas = filas.Select(f => new object?[] { f[1], f[2], f[3], Dec(f[4]), f[5], f[6], f[7] }).ToList();
                t.Totales = ["TOTAL", null, "", total, null, "", ""];
                t.Resumen = [new("Ventas anuladas", Num(filas.Count)), new("Monto anulado", Soles(total))];
                t.Nota = "Por fecha de emisión del comprobante. Estas ventas NO están incluidas en los demás reportes.";
                return t;
            }

            // ---------------------------------------------------------------------------------
            // 8) Margen y utilidad.  Filas: [0 id, 1 descripcion, 2 talla, 3 unidades, 4 venta, 5 costo, 6 utilidad, 7 margen %, 8 sin costo]
            // ---------------------------------------------------------------------------------
            private async Task<ReporteTabla> Margen(Ejecuta r, DateTime desde, DateTime hasta, string rango)
            {
                var nivel = string.IsNullOrWhiteSpace(r.Nivel) ? 'P' : char.ToUpperInvariant(r.Nivel.Trim()[0]);
                if (nivel != 'P' && nivel != 'T')
                {
                    throw new ReporteInvalidoException("Nivel del reporte: producto (P) o producto y talla (T)");
                }

                var filas = await _repositorio.MargenUtilidad(desde, hasta, nivel);
                var conTalla = nivel == 'T';
                var venta = Suma(filas, 4);
                var costo = Suma(filas, 5);
                var utilidad = Suma(filas, 6);
                var unidades = filas.Sum(f => Ent(f[3]));
                var sinCosto = filas.Count(f => f[8] is true);

                var columnas = new List<ColumnaReporte> { new("Código"), new("Producto") };
                if (conTalla) columnas.Add(new("Talla"));
                columnas.AddRange(
                [
                    new("Unidades", TipoColumna.Entero), new("Venta S/", TipoColumna.Monto), new("Costo S/", TipoColumna.Monto),
                    new("Utilidad S/", TipoColumna.Monto), new("Margen", TipoColumna.Porcentaje), new("Sin P. compra"),
                ]);

                var t = Nueva("margen-utilidad", conTalla ? "Margen y utilidad por producto y talla" : "Margen y utilidad por producto", rango);
                t.Columnas = columnas;
                t.Filas = filas.Select(f =>
                {
                    var categoria = f.Length > 9 ? f[9]?.ToString() : null;
                    var celdas = new List<object?> { f[0], $"{categoria} {f[1]}".Trim() };
                    if (conTalla) celdas.Add(f[2]);
                    celdas.AddRange([Ent(f[3]), Dec(f[4]), Dec(f[5]), Dec(f[6]), Dec(f[7]), f[8] is true ? "Sí" : ""]);
                    return celdas.ToArray();
                }).ToList();

                var totales = new List<object?> { "TOTAL", "" };
                if (conTalla) totales.Add("");
                totales.AddRange([unidades, venta, costo, utilidad, Pct(utilidad, venta), ""]);
                t.Totales = totales.ToArray();

                t.Resumen =
                [
                    new("Venta (sin IGV)", Soles(venta)),
                    new("Costo", Soles(costo)),
                    new("Utilidad", Soles(utilidad)),
                    new("Margen", Pct(utilidad, venta).ToString("0.0", Inv) + " %"),
                ];
                t.Nota = "Costo = precio de compra ACTUAL de cada producto (el sistema no guarda el costo al vender); " +
                         "si ese precio cambió, el margen de ventas antiguas se mueve." +
                         (sinCosto > 0
                             ? $" Atención: {sinCosto} producto(s) no tienen precio de compra (marcados \"Sí\"); su utilidad está inflada."
                             : string.Empty);
                return t;
            }

            // =================================================================================
            // INVENTARIO (Fase 2)
            // =================================================================================

            // ---------------------------------------------------------------------------------
            // 9) Stock bajo o agotado.
            //    Filas: [0 id, 1 descripcion, 2 categoria, 3 material, 4 talla, 5 stock, 6 minimo, 7 faltante, 8 situacion]
            // ---------------------------------------------------------------------------------
            private async Task<ReporteTabla> StockBajo(Ejecuta r)
            {
                var filtro = string.IsNullOrWhiteSpace(r.Filtro) ? 'T' : char.ToUpperInvariant(r.Filtro.Trim()[0]);
                if (filtro != 'T' && filtro != 'A' && filtro != 'B')
                {
                    throw new ReporteInvalidoException("Filtro de stock: todos (T), agotados (A) o bajos (B)");
                }

                var idCategoria = Limpio(r.IdCategoria);
                var filas = await _repositorio.StockBajo(filtro, idCategoria);

                var filtros = "Situación: " + (filtro == 'A' ? "solo agotados" : filtro == 'B' ? "solo stock bajo" : "agotados y bajos");
                if (idCategoria is not null)
                    filtros += " · Categoría: " + (await _repositorio.NombreCategoria(idCategoria) ?? idCategoria);
                filtros += " · Al " + Fecha(HoyLima());

                var faltante = filas.Sum(f => Ent(f[7]));
                var agotados = filas.Count(f => Ent(f[5]) == 0);

                var t = Nueva("stock-bajo", "Stock bajo o agotado", filtros);
                t.Columnas =
                [
                    new("Código"), new("Producto"), new("Categoría"), new("Material"), new("Talla"),
                    new("Stock", TipoColumna.Entero), new("Mínimo", TipoColumna.Entero), new("Faltante", TipoColumna.Entero), new("Situación"),
                ];
                t.Filas = filas.Select(f => new object?[] { f[0], f[1], f[2], f[3], f[4], Ent(f[5]), Ent(f[6]), Ent(f[7]), f[8] }).ToList();
                t.Totales = ["TOTAL", "", "", "", "", filas.Sum(f => Ent(f[5])), filas.Sum(f => Ent(f[6])), faltante, ""];
                t.Resumen =
                [
                    new("Filas en alerta", Num(filas.Count)),
                    new("Agotados", Num(agotados)),
                    new("Unidades faltantes", Num(faltante)),
                ];
                t.Nota = "Foto del stock de hoy. Solo productos habilitados con stock menor o igual al mínimo.";
                return t;
            }

            // ---------------------------------------------------------------------------------
            // 10) Stock valorizado.
            //     Filas: [0 id, 1 descripcion, 2 categoria, 3 material, 4 talla, 5 unidades, 6 valor costo, 7 valor venta, 8 utilidad, 9 sin costo]
            // ---------------------------------------------------------------------------------
            private async Task<ReporteTabla> StockValorizado(Ejecuta r)
            {
                var nivel = string.IsNullOrWhiteSpace(r.Nivel) ? 'P' : char.ToUpperInvariant(r.Nivel.Trim()[0]);
                if (nivel != 'P' && nivel != 'T')
                {
                    throw new ReporteInvalidoException("Nivel del reporte: producto (P) o producto, material y talla (T)");
                }

                var idCategoria = Limpio(r.IdCategoria);
                var filas = await _repositorio.StockValorizado(nivel, idCategoria);
                var detalle = nivel == 'T';

                var filtros = detalle ? "Por producto, material y talla" : "Por producto";
                if (idCategoria is not null)
                    filtros += " · Categoría: " + (await _repositorio.NombreCategoria(idCategoria) ?? idCategoria);
                filtros += " · Al " + Fecha(HoyLima());

                var unidades = filas.Sum(f => Ent(f[5]));
                var costo = Suma(filas, 6);
                var venta = Suma(filas, 7);
                var utilidad = Suma(filas, 8);
                var sinCosto = filas.Count(f => f[9] is true);

                var columnas = new List<ColumnaReporte> { new("Código"), new("Producto"), new("Categoría") };
                if (detalle) columnas.AddRange([new("Material"), new("Talla")]);
                columnas.AddRange(
                [
                    new("Unidades", TipoColumna.Entero), new("Valor a costo S/", TipoColumna.Monto),
                    new("Valor a venta S/", TipoColumna.Monto), new("Utilidad potencial S/", TipoColumna.Monto), new("Sin P. compra"),
                ]);

                var t = Nueva("stock-valorizado", detalle ? "Stock valorizado por producto, material y talla" : "Stock valorizado por producto", filtros);
                t.Columnas = columnas;
                t.Filas = filas.Select(f =>
                {
                    var celdas = new List<object?> { f[0], f[1], f[2] };
                    if (detalle) celdas.AddRange([f[3], f[4]]);
                    celdas.AddRange([Ent(f[5]), Dec(f[6]), Dec(f[7]), Dec(f[8]), f[9] is true ? "Sí" : ""]);
                    return celdas.ToArray();
                }).ToList();

                var totales = new List<object?> { "TOTAL", "", "" };
                if (detalle) totales.AddRange(["", ""]);
                totales.AddRange([unidades, costo, venta, utilidad, ""]);
                t.Totales = totales.ToArray();

                t.Resumen =
                [
                    new("Unidades en stock", Num(unidades)),
                    new("Valor a costo", Soles(costo)),
                    new("Valor a venta", Soles(venta)),
                    new("Utilidad potencial", Soles(utilidad)),
                ];
                t.Nota = "Foto del stock de hoy (solo productos con stock). Costo = precio de compra actual; venta = precio de venta actual." +
                         (sinCosto > 0
                             ? $" Atención: {sinCosto} fila(s) no tienen precio de compra (marcadas \"Sí\"); su utilidad potencial está inflada."
                             : string.Empty);
                return t;
            }

            // ---------------------------------------------------------------------------------
            // 11) Sin ventas hace X días.
            //     Filas: [0 id, 1 descripcion, 2 categoria, 3 material, 4 talla, 5 stock, 6 valor costo, 7 ultima venta, 8 dias, 9 nunca vendido]
            // ---------------------------------------------------------------------------------
            private async Task<ReporteTabla> SinMov(Ejecuta r)
            {
                var dias = r.Dias ?? 60;
                if (dias < 1 || dias > 3650)
                {
                    throw new ReporteInvalidoException("Los días sin ventas deben estar entre 1 y 3650");
                }

                var hoy = HoyLima();
                var filas = await _repositorio.SinMovimiento(dias, hoy);
                var unidades = filas.Sum(f => Ent(f[5]));
                var costo = Suma(filas, 6);
                var nunca = filas.Count(f => f[9] is true);

                var t = Nueva("sin-movimiento", "Productos sin ventas", $"Sin ventas hace {dias} día(s) o más · Al {Fecha(hoy)}");
                t.Columnas =
                [
                    new("Código"), new("Producto"), new("Categoría"), new("Material"), new("Talla"),
                    new("Stock", TipoColumna.Entero), new("Valor a costo S/", TipoColumna.Monto),
                    new("Última venta", TipoColumna.Fecha), new("Días sin vender", TipoColumna.Entero),
                ];
                t.Filas = filas.Select(f => new object?[]
                {
                    f[0], f[1], f[2], f[3], f[4], Ent(f[5]), Dec(f[6]), f[9] is true ? null : f[7], Ent(f[8]),
                }).ToList();
                t.Totales = ["TOTAL", "", "", "", "", unidades, costo, null, null];
                t.Resumen =
                [
                    new("Filas paradas", Num(filas.Count)),
                    new("Unidades paradas", Num(unidades)),
                    new("Capital inmovilizado (costo)", Soles(costo)),
                    new("Nunca vendidos", Num(nunca)),
                ];
                t.Nota = "Solo productos con stock. Una venta es una salida por venta o por cambio de prenda. " +
                         "Si nunca se vendió, los días se cuentan desde su primera entrada (la última venta sale en blanco).";
                return t;
            }

            // ---------------------------------------------------------------------------------
            // 12) Movimientos por origen.  Filas: [0 origen, 1 movimientos, 2 entradas, 3 salidas]
            // ---------------------------------------------------------------------------------
            private static ReporteTabla MovimientosOrigen(List<object?[]> filas, string rango)
            {
                var movimientos = filas.Sum(f => Ent(f[1]));
                var entradas = filas.Sum(f => Ent(f[2]));
                var salidas = filas.Sum(f => Ent(f[3]));

                var t = Nueva("movimientos-por-origen", "Movimientos de stock por origen", rango);
                t.Columnas =
                [
                    new("Origen"), new("Movimientos", TipoColumna.Entero),
                    new("Unidades que entraron", TipoColumna.Entero), new("Unidades que salieron", TipoColumna.Entero),
                ];
                t.Filas = filas.Select(f => new object?[] { f[0], Ent(f[1]), Ent(f[2]), Ent(f[3]) }).ToList();
                t.Totales = ["TOTAL", movimientos, entradas, salidas];
                t.Resumen =
                [
                    new("Movimientos", Num(movimientos)),
                    new("Unidades entradas", Num(entradas)),
                    new("Unidades salidas", Num(salidas)),
                ];
                t.Nota = "El sistema no guarda proveedor en las entradas; aquí se agrupa por el origen del movimiento.";
                return t;
            }

            // ---------------------------------------------------------------------------------
            // 13) Kardex de un producto.
            //     Filas: [0 material, 1 talla, 2 fecha, 3 concepto, 4 referencia, 5 entrada, 6 salida, 7 saldo, 8 usuario]
            // ---------------------------------------------------------------------------------
            private async Task<ReporteTabla> Kardex(Ejecuta r, DateTime desde, DateTime hasta, string rango)
            {
                var idProducto = Limpio(r.IdProducto)
                    ?? throw new ReporteInvalidoException("Indique el código del producto");
                var idMaterial = Limpio(r.IdMaterial);
                var idTalla = Limpio(r.IdTalla);

                var filas = await _repositorio.Kardex(idProducto, desde, hasta, idMaterial, idTalla);
                var nombre = await _repositorio.NombreProducto(idProducto) ?? idProducto;
                var entradas = filas.Sum(f => Ent(f[5]));
                var salidas = filas.Sum(f => Ent(f[6]));

                var t = Nueva("kardex", "Kardex de producto", $"Producto: {idProducto} · {nombre} · {rango}");
                t.Columnas =
                [
                    new("Material"), new("Talla"), new("Fecha", TipoColumna.FechaHora), new("Concepto"), new("Referencia"),
                    new("Entrada", TipoColumna.Entero), new("Salida", TipoColumna.Entero), new("Saldo", TipoColumna.Entero), new("Usuario"),
                ];
                t.Filas = filas.Select(f => new object?[] { f[0], f[1], f[2], f[3], f[4], Ent(f[5]), Ent(f[6]), Ent(f[7]), f[8] }).ToList();
                t.Totales = ["TOTAL", "", null, "", "", entradas, salidas, null, ""];
                t.Resumen =
                [
                    new("Movimientos", Num(filas.Count)),
                    new("Unidades entradas", Num(entradas)),
                    new("Unidades salidas", Num(salidas)),
                ];
                t.Nota = "Ordenado por material y talla; el saldo es el stock luego de cada movimiento.";
                return t;
            }

            // ---------------------------------------------------------------------------------
            // 14) Cierres de caja.
            //     Filas: [0 idcaja, 1 estado, 2 apertura, 3 cierre, 4 abrio, 5 cerro, 6 inicial, 7 esperado, 8 contado, 9 diferencia, 10 observacion]
            // ---------------------------------------------------------------------------------
            private async Task<ReporteTabla> CajaCierres(Ejecuta r, DateTime desde, DateTime hasta, string rango)
            {
                var codUsuario = Limpio(r.CodUsuario);
                var filas = await _repositorio.CajaCierres(desde, hasta, codUsuario, r.SoloDiferencias);

                var filtros = rango;
                if (codUsuario is not null)
                    filtros += " · Usuario: " + await _repositorio.NombreUsuario(codUsuario);
                if (r.SoloDiferencias)
                    filtros += " · Solo cajas con diferencia";

                var cerradas = filas.Where(f => f[9] is not null).ToList();
                var difTotal = cerradas.Sum(f => Dec(f[9]));
                var sobrantes = cerradas.Where(f => Dec(f[9]) > 0).Sum(f => Dec(f[9]));
                var faltantes = cerradas.Where(f => Dec(f[9]) < 0).Sum(f => Dec(f[9]));
                var conDiferencia = cerradas.Count(f => Dec(f[9]) != 0m);

                var t = Nueva("caja-cierres", "Cierres de caja", filtros);
                t.Columnas =
                [
                    new("Caja"), new("Estado"), new("Apertura", TipoColumna.FechaHora), new("Cierre", TipoColumna.FechaHora),
                    new("Abrió"), new("Cerró"), new("Inicial S/", TipoColumna.Monto), new("Esperado S/", TipoColumna.Monto),
                    new("Contado S/", TipoColumna.Monto), new("Diferencia S/", TipoColumna.Monto), new("Observación"),
                ];
                t.Filas = filas.Select(f => new object?[]
                {
                    "N° " + f[0], f[1], f[2], f[3], f[4], f[5], Dec(f[6]),
                    f[7] is null ? null : Dec(f[7]), f[8] is null ? null : Dec(f[8]), f[9] is null ? null : Dec(f[9]), f[10],
                }).ToList();
                t.Totales = ["TOTAL", "", null, null, "", "", Suma(filas, 6), cerradas.Sum(f => Dec(f[7])), cerradas.Sum(f => Dec(f[8])), difTotal, ""];
                t.Resumen =
                [
                    new("Cajas", Num(filas.Count)),
                    new("Con diferencia", Num(conDiferencia)),
                    new("Sobrante", Soles(sobrantes)),
                    new("Faltante", Soles(Math.Abs(faltantes))),
                ];
                t.Nota = "Por fecha de apertura de la caja. Diferencia = contado - esperado (negativo = faltó dinero). Las cajas abiertas aún no tienen cierre.";
                return t;
            }

            // ---------------------------------------------------------------------------------
            // 15) Caja por medio de pago.  Filas: [0 cod, 1 medio, 2 ventas (cantidad), 3 ventas S/, 4 ingresos, 5 egresos, 6 neto]
            // ---------------------------------------------------------------------------------
            private static ReporteTabla CajaPorMedio(List<object?[]> filas, string rango)
            {
                var ventas = Suma(filas, 3);
                var ingresos = Suma(filas, 4);
                var egresos = Suma(filas, 5);
                var neto = Suma(filas, 6);

                var t = Nueva("caja-por-medio", "Caja por medio de pago", rango);
                t.Columnas =
                [
                    new("Medio de pago"), new("Ventas", TipoColumna.Entero), new("Ventas S/", TipoColumna.Monto),
                    new("Ingresos S/", TipoColumna.Monto), new("Egresos S/", TipoColumna.Monto), new("Neto S/", TipoColumna.Monto),
                ];
                t.Filas = filas.Select(f => new object?[] { f[1], Ent(f[2]), Dec(f[3]), Dec(f[4]), Dec(f[5]), Dec(f[6]) }).ToList();
                t.Totales = ["TOTAL", filas.Sum(f => Ent(f[2])), ventas, ingresos, egresos, neto];
                t.Resumen = [new("Ventas", Soles(ventas)), new("Ingresos", Soles(ingresos)), new("Egresos", Soles(egresos)), new("Neto", Soles(neto))];
                t.Nota = "Cajas abiertas en el rango (por fecha de apertura). Ventas incluye la diferencia cobrada en cambios de prenda. Neto = ventas + ingresos - egresos.";
                return t;
            }

            // ---------------------------------------------------------------------------------
            // 16) Ingresos y egresos de caja.  Filas: [0 idcaja, 1 fecha, 2 tipo, 3 concepto, 4 medio, 5 monto, 6 usuario, 7 medio corregido]
            // ---------------------------------------------------------------------------------
            private async Task<ReporteTabla> CajaMovimientos(Ejecuta r, DateTime desde, DateTime hasta, string rango)
            {
                char? tipo = null;
                var tipoTxt = Limpio(r.Tipo);
                if (tipoTxt is not null)
                {
                    var c = char.ToUpperInvariant(tipoTxt[0]);
                    if (c != 'I' && c != 'E')
                    {
                        throw new ReporteInvalidoException("Tipo de movimiento: ingreso (I) o egreso (E)");
                    }
                    tipo = c;
                }
                var medio = Limpio(r.CodTipoPago);
                var filas = await _repositorio.CajaMovimientos(desde, hasta, tipo, medio);

                var filtros = rango;
                if (tipo is not null)
                    filtros += tipo == 'I' ? " · Solo ingresos" : " · Solo egresos";
                if (medio is not null)
                    filtros += " · Medio: " + (filas.Count > 0 ? filas[0][4] : medio);

                var ingresos = filas.Where(f => (f[2] as string) == "Ingreso").Sum(f => Dec(f[5]));
                var egresos = filas.Where(f => (f[2] as string) == "Egreso").Sum(f => Dec(f[5]));

                var t = Nueva("caja-movimientos", "Ingresos y egresos de caja", filtros);
                t.Columnas =
                [
                    new("Caja"), new("Fecha", TipoColumna.FechaHora), new("Tipo"), new("Concepto"), new("Medio"),
                    new("Monto S/", TipoColumna.Monto), new("Usuario"), new("Medio corregido"),
                ];
                t.Filas = filas.Select(f => new object?[] { "N° " + f[0], f[1], f[2], f[3], f[4], Dec(f[5]), f[6], f[7] }).ToList();
                t.Totales = ["TOTAL", null, "", "", "", ingresos - egresos, "", ""];
                t.Resumen = [new("Ingresos", Soles(ingresos)), new("Egresos", Soles(egresos)), new("Movimientos", Num(filas.Count))];
                t.Nota = "Solo movimientos vigentes (los anulados no se muestran). Por fecha de apertura de la caja. El total es ingresos - egresos.";
                return t;
            }

            // ---------------------------------------------------------------------------------
            // 17) Resumen mensual de caja.
            //     Filas: [0 periodo AAAA-MM, 1 cajas, 2 ventas, 3 ingresos, 4 egresos, 5 neto, 6 con diferencia, 7 diferencia]
            // ---------------------------------------------------------------------------------
            private static ReporteTabla CajaMensual(List<object?[]> filas, string rango)
            {
                var ventas = Suma(filas, 2);
                var ingresos = Suma(filas, 3);
                var egresos = Suma(filas, 4);
                var neto = Suma(filas, 5);
                var cajas = filas.Sum(f => Ent(f[1]));
                var conDif = filas.Sum(f => Ent(f[6]));
                var dif = Suma(filas, 7);

                var t = Nueva("caja-mensual", "Resumen mensual de caja", rango);
                t.Columnas =
                [
                    new("Mes"), new("Cajas", TipoColumna.Entero), new("Ventas S/", TipoColumna.Monto),
                    new("Ingresos S/", TipoColumna.Monto), new("Egresos S/", TipoColumna.Monto), new("Neto S/", TipoColumna.Monto),
                    new("Con diferencia", TipoColumna.Entero), new("Diferencia S/", TipoColumna.Monto),
                ];
                t.Filas = filas.Select(f => new object?[]
                {
                    MesLegible(f[0] as string), Ent(f[1]), Dec(f[2]), Dec(f[3]), Dec(f[4]), Dec(f[5]), Ent(f[6]), Dec(f[7]),
                }).ToList();
                t.Totales = ["TOTAL", cajas, ventas, ingresos, egresos, neto, conDif, dif];
                t.Resumen = [new("Cajas", Num(cajas)), new("Ventas", Soles(ventas)), new("Neto", Soles(neto)), new("Diferencia acumulada", Soles(dif))];
                t.Nota = "Cada caja cuenta en el mes de su apertura. Ingresos y egresos incluyen todos los medios de pago. Neto = ventas + ingresos - egresos. La diferencia suma solo las cajas cerradas.";
                return t;
            }

            /// <summary>"2026-11" -> "11/2026".</summary>
            private static string MesLegible(string? periodo)
            {
                if (periodo is { Length: 7 } && periodo[4] == '-')
                {
                    return $"{periodo[5..]}/{periodo[..4]}";
                }
                return periodo ?? string.Empty;
            }

            // ---------------------------------------------------------------------------------
            // 18) Detalle de una caja (imprimible).  Filas: [0 seccion, 1 concepto, 2 cantidad, 3 monto]
            // ---------------------------------------------------------------------------------
            private async Task<ReporteTabla> CajaDetalle(Ejecuta r)
            {
                if (r.IdCaja is null or <= 0)
                {
                    throw new ReporteInvalidoException("Indique la caja del reporte");
                }

                var filas = await _repositorio.CajaDetalle(r.IdCaja.Value);

                decimal MontoDe(string seccion) => filas.Where(f => (f[0] as string) == seccion).Sum(f => f[3] is null ? 0m : Dec(f[3]));
                var diferencia = filas.FirstOrDefault(f => (f[1] as string)?.StartsWith("Diferencia", StringComparison.Ordinal) == true);

                var t = Nueva("caja-detalle", $"Detalle de caja N° {r.IdCaja}", $"Caja N° {r.IdCaja}");
                t.Columnas =
                [
                    new("Sección"), new("Concepto"), new("Cantidad", TipoColumna.Entero), new("Monto S/", TipoColumna.Monto),
                ];
                t.Filas = filas.Select(f => new object?[] { f[0], f[1], f[2] is null ? null : Ent(f[2]), f[3] is null ? null : Dec(f[3]) }).ToList();
                t.Totales = null;
                t.Resumen =
                [
                    new("Ventas", Soles(MontoDe("Ventas"))),
                    new("Ingresos", Soles(MontoDe("Ingresos"))),
                    new("Egresos", Soles(MontoDe("Egresos"))),
                ];
                if (diferencia?[3] is not null)
                {
                    t.Resumen.Add(new("Diferencia", Soles(Dec(diferencia[3]))));
                }
                t.Nota = "Ventas incluye la diferencia cobrada en cambios de prenda. El efectivo esperado solo cuenta el efectivo; Yape, Plin, tarjeta y transferencia no están en el cajón.";
                return t;
            }

            // ---------------------------------------------------------------------------------
            // 19) Cambios de prenda.
            //     Filas: [0 fecha, 1 comprobante, 2 devuelve, 3 entrega, 4 cantidad, 5 diferencia, 6 medio, 7 usuario, 8 motivo]
            // ---------------------------------------------------------------------------------
            private static ReporteTabla CambiosPrenda(List<object?[]> filas, string rango)
            {
                var unidades = filas.Sum(f => Ent(f[4]));
                var dif = Suma(filas, 5);

                var t = Nueva("cambios-prenda", "Cambios de prenda", rango);
                t.Columnas =
                [
                    new("Fecha", TipoColumna.FechaHora), new("Comprobante"), new("Prenda que vuelve"), new("Prenda que se lleva"),
                    new("Cant.", TipoColumna.Entero), new("Diferencia S/", TipoColumna.Monto), new("Medio"), new("Usuario"), new("Motivo"),
                ];
                t.Filas = filas.Select(f => new object?[] { f[0], f[1], f[2], f[3], Ent(f[4]), Dec(f[5]), f[6], f[7], f[8] }).ToList();
                // La primera columna es una fecha: la etiqueta TOTAL va en Comprobante (columna de texto).
                t.Totales = [null, "TOTAL", "", "", unidades, dif, "", "", ""];
                t.Resumen = [new("Cambios", Num(filas.Count)), new("Unidades", Num(unidades)), new("Diferencia cobrada", Soles(dif))];
                t.Nota = "Por fecha del cambio (no de la venta original). El comprobante no se modifica. La diferencia cobrada entra a la caja abierta, en el medio indicado.";
                return t;
            }
        }
    }
}
