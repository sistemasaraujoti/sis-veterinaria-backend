using Npgsql;
using NpgsqlTypes;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Infraestructura
{
    /// <summary>
    /// Consultas del Dashboard. Mismas reglas que los reportes de Ventas (J02): solo ventas vigentes (estado 'E')
    /// y la diferencia cobrada en cambios de prenda suma al total cobrado (no tiene comprobante).
    /// </summary>
    public class DashboardRepository : IDashboardRepository
    {
        private const int MaxPrendas = 5;
        private readonly ConexionFactory _conexionFactory;

        public DashboardRepository(ConexionFactory conexionFactory)
        {
            _conexionFactory = conexionFactory;
        }

        // Misma regla de hora que en el resto de Producto (UTC-5).
        private static DateTime Ahora() => DateTime.UtcNow.AddHours(-5);

        private static NpgsqlParameter Fecha(string nombre, DateTime d) =>
            new(nombre, NpgsqlDbType.Date) { Value = DateOnly.FromDateTime(d) };

        private static NpgsqlParameter Usuario(string? cod) =>
            new("p_usuario", NpgsqlDbType.Varchar) { Value = (object?)cod ?? DBNull.Value };

        public async Task<string?> ObtenerPerfil(string codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var cmd = new NpgsqlCommand(
                "SELECT btrim(u.codperfil::text) FROM usuario u WHERE btrim(u.dni::text) = btrim(@p_dni) AND u.estado = '1' LIMIT 1",
                conexion);
            cmd.Parameters.Add(new NpgsqlParameter("p_dni", NpgsqlDbType.Varchar) { Value = codUsuario });
            var r = await cmd.ExecuteScalarAsync();
            return r is null or DBNull ? null : Convert.ToString(r);
        }

        public async Task<DashboardDto> Obtener(int? anio, string? codUsuario, string periodoUsuario, int mesOffset)
        {
            var hoy = Ahora().Date;
            var ayer = hoy.AddDays(-1);
            var mesIni = new DateTime(hoy.Year, hoy.Month, 1);
            var anioPedido = anio is >= 2000 and <= 2100 ? anio.Value : hoy.Year;

            var dto = new DashboardDto
            {
                Fecha = hoy.ToString("yyyy-MM-dd"),
                Anio = anioPedido,
                PeriodoUsuario = periodoUsuario
            };

            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await TarjetasAsync(conexion, dto, hoy, ayer, mesIni, codUsuario);
            if (codUsuario is null) dto.Tope = await TopeAsync(conexion, mesIni);
            await PorMesAsync(conexion, dto, anioPedido, codUsuario);
            await PorDiaAsync(conexion, dto, hoy, mesOffset, codUsuario);
            await PrendasAsync(conexion, dto, mesIni, hoy, codUsuario);
            if (codUsuario is null) await PorUsuarioAsync(conexion, dto, hoy, mesIni, periodoUsuario);
            return dto;
        }

        // ---------- tarjetas: hoy, ayer y mes (boletas + diferencia de cambios) ----------
        private static async Task TarjetasAsync(NpgsqlConnection cx, DashboardDto dto, DateTime hoy, DateTime ayer,
            DateTime mesIni, string? cod)
        {
            await using (var cmd = new NpgsqlCommand(
                @"SELECT COALESCE(SUM(v.total) FILTER (WHERE v.fecha_emision = @p_hoy), 0)  AS hoy_total,
                         COUNT(*)              FILTER (WHERE v.fecha_emision = @p_hoy)       AS hoy_boletas,
                         COALESCE(SUM(v.total) FILTER (WHERE v.fecha_emision = @p_ayer), 0) AS ayer_total,
                         COALESCE(SUM(v.total) FILTER (WHERE v.fecha_emision >= @p_mes), 0) AS mes_total,
                         COUNT(*)              FILTER (WHERE v.fecha_emision >= @p_mes)     AS mes_boletas,
                         COALESCE(SUM(u.unidades) FILTER (WHERE v.fecha_emision = @p_hoy), 0)  AS hoy_unid,
                         COALESCE(SUM(u.unidades) FILTER (WHERE v.fecha_emision = @p_ayer), 0) AS ayer_unid
                    FROM documento_venta_cabecera v
                    LEFT JOIN LATERAL (SELECT SUM(d.cantidad) AS unidades
                                         FROM documento_venta_detalle d WHERE d.idventa = v.idventa) u ON TRUE
                   WHERE v.estado = 'E'
                     AND v.fecha_emision BETWEEN LEAST(@p_ayer, @p_mes) AND @p_hoy
                     AND (@p_usuario::varchar IS NULL OR v.codusuario = @p_usuario)", cx))
            {
                cmd.Parameters.Add(Fecha("p_hoy", hoy));
                cmd.Parameters.Add(Fecha("p_ayer", ayer));
                cmd.Parameters.Add(Fecha("p_mes", mesIni));
                cmd.Parameters.Add(Usuario(cod));
                await using var l = await cmd.ExecuteReaderAsync();
                if (await l.ReadAsync())
                {
                    dto.VentasHoy = l.GetDecimal(0);
                    dto.BoletasHoy = l.GetInt64(1);
                    dto.VentasAyer = l.GetDecimal(2);
                    dto.VentasMes = l.GetDecimal(3);
                    dto.BoletasMes = l.GetInt64(4);
                    dto.UnidadesHoy = Convert.ToInt64(l.GetValue(5));
                    dto.UnidadesAyer = Convert.ToInt64(l.GetValue(6));
                }
            }

            // Diferencia cobrada en cambios de prenda: hoy, ayer y mes.
            await using (var cmd = new NpgsqlCommand(
                @"SELECT COALESCE(SUM(c.diferencia) FILTER (WHERE c.fecha >= @p_hoy), 0),
                         COALESCE(SUM(c.diferencia) FILTER (WHERE c.fecha >= @p_ayer AND c.fecha < @p_hoy), 0),
                         COALESCE(SUM(c.diferencia) FILTER (WHERE c.fecha >= @p_mes), 0)
                    FROM venta_cambio c
                   WHERE c.diferencia > 0
                     AND c.fecha >= LEAST(@p_ayer, @p_mes) AND c.fecha < (@p_hoy::date + 1)
                     AND (@p_usuario::varchar IS NULL OR c.codusuario = @p_usuario)", cx))
            {
                cmd.Parameters.Add(Fecha("p_hoy", hoy));
                cmd.Parameters.Add(Fecha("p_ayer", ayer));
                cmd.Parameters.Add(Fecha("p_mes", mesIni));
                cmd.Parameters.Add(Usuario(cod));
                await using var l = await cmd.ExecuteReaderAsync();
                if (await l.ReadAsync())
                {
                    dto.VentasHoy += l.GetDecimal(0);
                    dto.VentasAyer += l.GetDecimal(1);
                    dto.VentasMes += l.GetDecimal(2);
                }
            }

            dto.TicketPromedioHoy = dto.BoletasHoy > 0 ? Math.Round(dto.VentasHoy / dto.BoletasHoy, 2) : 0m;
        }

        // ---------- tope del Nuevo RUS (misma cifra del aviso de Generar Venta) ----------
        private static async Task<DashboardTopeDto> TopeAsync(NpgsqlConnection cx, DateTime mesIni)
        {
            await using var cmd = new NpgsqlCommand(
                @"SELECT e.regimen, COALESCE(e.categoria_rus, 1) AS categoria,
                         COALESCE((SELECT SUM(v.total) FROM documento_venta_cabecera v
                                    WHERE v.estado = 'E'
                                      AND v.fecha_emision >= @p_mes
                                      AND v.fecha_emision <  (@p_mes::date + interval '1 month')::date), 0) AS acumulado
                    FROM empresa e WHERE e.idempresa = 1", cx);
            cmd.Parameters.Add(Fecha("p_mes", mesIni));
            var tope = new DashboardTopeDto();
            await using var l = await cmd.ExecuteReaderAsync();
            if (await l.ReadAsync())
            {
                tope.Aplica = l.GetString(0).Trim() == "R";
                tope.Categoria = l.GetInt16(1);
                tope.Acumulado = l.GetDecimal(2);
                tope.Tope = tope.Categoria == 2 ? ConsultaTopeRus.TopeCategoria2 : ConsultaTopeRus.TopeCategoria1;
            }
            return tope;
        }

        // ---------- ventas por mes: el año pedido y el anterior ----------
        private static async Task PorMesAsync(NpgsqlConnection cx, DashboardDto dto, int anio, string? cod)
        {
            var actual = new decimal[12];
            var anterior = new decimal[12];

            await using var cmd = new NpgsqlCommand(
                @"SELECT x.anio, x.mes, SUM(x.monto)
                    FROM (SELECT EXTRACT(YEAR FROM v.fecha_emision)::int AS anio, EXTRACT(MONTH FROM v.fecha_emision)::int AS mes, v.total AS monto
                            FROM documento_venta_cabecera v
                           WHERE v.estado = 'E'
                             AND v.fecha_emision >= make_date(@p_anio - 1, 1, 1) AND v.fecha_emision < make_date(@p_anio + 1, 1, 1)
                             AND (@p_usuario::varchar IS NULL OR v.codusuario = @p_usuario)
                          UNION ALL
                          SELECT EXTRACT(YEAR FROM c.fecha)::int, EXTRACT(MONTH FROM c.fecha)::int, c.diferencia
                            FROM venta_cambio c
                           WHERE c.diferencia > 0
                             AND c.fecha >= make_date(@p_anio - 1, 1, 1) AND c.fecha < make_date(@p_anio + 1, 1, 1)
                             AND (@p_usuario::varchar IS NULL OR c.codusuario = @p_usuario)) x
                   GROUP BY x.anio, x.mes", cx);
            cmd.Parameters.Add(new NpgsqlParameter("p_anio", NpgsqlDbType.Integer) { Value = anio });
            cmd.Parameters.Add(Usuario(cod));
            await using var l = await cmd.ExecuteReaderAsync();
            while (await l.ReadAsync())
            {
                var a = l.GetInt32(0);
                var m = l.GetInt32(1) - 1;
                if (m is < 0 or > 11) continue;
                if (a == anio) actual[m] = l.GetDecimal(2);
                else if (a == anio - 1) anterior[m] = l.GetDecimal(2);
            }
            dto.VentasPorMes = actual.ToList();
            dto.VentasPorMesAnterior = anterior.ToList();
        }

        // ---------- ventas por día de un mes ----------
        private static async Task PorDiaAsync(NpgsqlConnection cx, DashboardDto dto, DateTime hoy, int offset, string? cod)
        {
            var mes = new DateTime(hoy.Year, hoy.Month, 1).AddMonths(offset);
            var dias = offset == 0 ? hoy.Day : DateTime.DaysInMonth(mes.Year, mes.Month);
            var valores = new decimal[dias];
            dto.MesDias = mes.ToString("yyyy-MM");

            await using var cmd = new NpgsqlCommand(
                @"SELECT x.dia, SUM(x.monto)
                    FROM (SELECT v.fecha_emision AS dia, v.total AS monto
                            FROM documento_venta_cabecera v
                           WHERE v.estado = 'E'
                             AND v.fecha_emision >= @p_mes AND v.fecha_emision < (@p_mes::date + interval '1 month')::date
                             AND (@p_usuario::varchar IS NULL OR v.codusuario = @p_usuario)
                          UNION ALL
                          SELECT c.fecha::date, c.diferencia
                            FROM venta_cambio c
                           WHERE c.diferencia > 0
                             AND c.fecha >= @p_mes AND c.fecha < (@p_mes::date + interval '1 month')::date
                             AND (@p_usuario::varchar IS NULL OR c.codusuario = @p_usuario)) x
                   GROUP BY x.dia", cx);
            cmd.Parameters.Add(Fecha("p_mes", mes));
            cmd.Parameters.Add(Usuario(cod));
            await using var l = await cmd.ExecuteReaderAsync();
            while (await l.ReadAsync())
            {
                var d = l.GetFieldValue<DateOnly>(0).Day - 1;
                if (d >= 0 && d < dias) valores[d] = l.GetDecimal(1);
            }
            dto.VentasPorDia = valores.ToList();
        }

        // ---------- prendas más vendidas del mes (top 5 + "Otras prendas") ----------
        private static async Task PrendasAsync(NpgsqlConnection cx, DashboardDto dto, DateTime mesIni, DateTime hoy, string? cod)
        {
            await using var cmd = new NpgsqlCommand(
                @"SELECT btrim(concat_ws(' ', cat.descripcion, d.descripcion)) AS nombre, SUM(d.cantidad) AS unidades
                    FROM documento_venta_detalle d
                    JOIN documento_venta_cabecera v ON v.idventa = d.idventa
                    LEFT JOIN categorias cat ON cat.idcategoria = d.idcategoria
                   WHERE v.estado = 'E'
                     AND v.fecha_emision >= @p_mes AND v.fecha_emision <= @p_hoy
                     AND (@p_usuario::varchar IS NULL OR v.codusuario = @p_usuario)
                   GROUP BY 1
                   ORDER BY 2 DESC, 1", cx);
            cmd.Parameters.Add(Fecha("p_mes", mesIni));
            cmd.Parameters.Add(Fecha("p_hoy", hoy));
            cmd.Parameters.Add(Usuario(cod));

            var todas = new List<DashboardPrendaDto>();
            await using (var l = await cmd.ExecuteReaderAsync())
            {
                while (await l.ReadAsync())
                    todas.Add(new DashboardPrendaDto { Nombre = l.GetString(0), Unidades = Convert.ToInt64(l.GetValue(1)) });
            }

            dto.Prendas = todas.Take(MaxPrendas).ToList();
            var resto = todas.Skip(MaxPrendas).Sum(p => p.Unidades);
            if (resto > 0) dto.Prendas.Add(new DashboardPrendaDto { Nombre = "Otras prendas", Unidades = resto });
        }

        // ---------- ventas por usuario (solo administrador) ----------
        private static async Task PorUsuarioAsync(NpgsqlConnection cx, DashboardDto dto, DateTime hoy, DateTime mesIni, string periodo)
        {
            DateTime desde, hasta;
            switch (periodo)
            {
                case "H": desde = hoy; hasta = hoy; break;
                case "A": desde = mesIni.AddMonths(-1); hasta = mesIni.AddDays(-1); break;
                default: desde = mesIni; hasta = hoy; break;
            }

            await using var cmd = new NpgsqlCommand(
                @"SELECT COALESCE(x.cod, '') AS cod,
                         CASE WHEN x.cod IS NULL THEN '(sin usuario)' ELSE fn_usuario_nombre_corto(x.cod) END AS nombre,
                         SUM(x.monto) AS total
                    FROM (SELECT v.codusuario AS cod, v.total AS monto
                            FROM documento_venta_cabecera v
                           WHERE v.estado = 'E' AND v.fecha_emision BETWEEN @p_desde AND @p_hasta
                          UNION ALL
                          SELECT c.codusuario, c.diferencia
                            FROM venta_cambio c
                           WHERE c.diferencia > 0 AND c.fecha >= @p_desde AND c.fecha < (@p_hasta::date + 1)) x
                   GROUP BY x.cod
                   ORDER BY 3 DESC, 2", cx);
            cmd.Parameters.Add(Fecha("p_desde", desde));
            cmd.Parameters.Add(Fecha("p_hasta", hasta));

            var lista = new List<DashboardUsuarioDto>();
            await using var l = await cmd.ExecuteReaderAsync();
            while (await l.ReadAsync())
                lista.Add(new DashboardUsuarioDto { CodUsuario = l.GetString(0).Trim(), Nombre = l.GetString(1).Trim(), Total = l.GetDecimal(2) });

            dto.PorUsuario = lista;
            dto.TotalPorUsuario = lista.Sum(u => u.Total);
        }
    }
}
