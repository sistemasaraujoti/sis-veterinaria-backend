using System.Text.Json;
using Npgsql;
using NpgsqlTypes;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Infraestructura
{
    public class VentaRepository : IVentaRepository
    {
        private readonly ConexionFactory _conexionFactory;

        public VentaRepository(ConexionFactory conexionFactory)
        {
            _conexionFactory = conexionFactory;
        }

        // Misma regla de hora que en el resto de Producto (UTC-5, Kind = Unspecified).
        private static DateTime Ahora() =>
            DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-5), DateTimeKind.Unspecified);

        private static object Valor(string? texto) => (object?)texto ?? DBNull.Value;

        public async Task<VentaRegistradaDto> Registrar(string codigo, string serie, DateTime fechaEmision,
            long idCliente, string codTipoPago, decimal? montoRecibido, string? observacion, string? codUsuario,
            List<VentaItemDto> items)
        {
            var itemsJson = JsonSerializer.Serialize(items.Select(i => new
            {
                idproducto = i.IdProducto,
                idmaterial = i.IdMaterial,
                idtalla = i.IdTalla,
                cantidad = i.Cantidad,
                precio = i.Precio
            }));

            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                @"SELECT * FROM fn_registrar_venta(@p_codigo, @p_serie, @p_fecha_emision, @p_idcliente,
                         @p_codtipopago, @p_monto_recibido, @p_observacion, @p_fecharegistro, @p_codusuario,
                         @p_items)", conexion);
            comando.Parameters.Add("p_codigo", NpgsqlDbType.Varchar).Value = codigo;
            comando.Parameters.Add("p_serie", NpgsqlDbType.Varchar).Value = serie;
            comando.Parameters.Add("p_fecha_emision", NpgsqlDbType.Date).Value = DateOnly.FromDateTime(fechaEmision);
            comando.Parameters.Add("p_idcliente", NpgsqlDbType.Bigint).Value = idCliente;
            comando.Parameters.Add("p_codtipopago", NpgsqlDbType.Varchar).Value = codTipoPago;
            comando.Parameters.Add("p_monto_recibido", NpgsqlDbType.Numeric).Value = (object?)montoRecibido ?? DBNull.Value;
            comando.Parameters.Add("p_observacion", NpgsqlDbType.Varchar).Value = Valor(observacion);
            comando.Parameters.Add("p_fecharegistro", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = Valor(codUsuario);
            comando.Parameters.Add("p_items", NpgsqlDbType.Jsonb).Value = itemsJson;

            try
            {
                await using var lector = await comando.ExecuteReaderAsync();
                await lector.ReadAsync();

                var colVuelto = lector.GetOrdinal("out_vuelto");
                return new VentaRegistradaDto
                {
                    IdVenta = lector.GetInt64(lector.GetOrdinal("out_idventa")),
                    Codigo = lector.GetString(lector.GetOrdinal("out_codigo")).Trim(),
                    Serie = lector.GetString(lector.GetOrdinal("out_serie")).Trim(),
                    Numero = lector.GetInt32(lector.GetOrdinal("out_numero")),
                    Total = lector.GetDecimal(lector.GetOrdinal("out_total")),
                    Vuelto = lector.IsDBNull(colVuelto) ? null : lector.GetDecimal(colVuelto)
                };
            }
            catch (PostgresException ex) when (ex.SqlState == "U0014")
            {
                throw new VentaInvalidaException(ex.MessageText);
            }
            catch (PostgresException ex) when (ex.SqlState == "U0013")
            {
                throw new ComprobanteSerieInvalidaException(ex.MessageText);
            }
        }

        public async Task<TopeRusDto> ObtenerVentasDelMes(DateTime fecha)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                @"SELECT e.regimen, COALESCE(e.categoria_rus, 1) AS categoria,
                         COALESCE((SELECT SUM(v.total)
                                     FROM documento_venta_cabecera v
                                    WHERE v.estado = 'E'
                                      AND v.fecha_emision >= date_trunc('month', @p_fecha::date)::date
                                      AND v.fecha_emision <  (date_trunc('month', @p_fecha::date) + interval '1 month')::date), 0) AS acumulado
                    FROM empresa e
                   WHERE e.idempresa = 1", conexion);
            comando.Parameters.Add("p_fecha", NpgsqlDbType.Date).Value = DateOnly.FromDateTime(fecha);

            var tope = new TopeRusDto { Mes = fecha.ToString("yyyy-MM") };
            await using var lector = await comando.ExecuteReaderAsync();
            if (await lector.ReadAsync())
            {
                tope.Aplica = lector.GetString(lector.GetOrdinal("regimen")).Trim() == "R";
                tope.Categoria = lector.GetInt16(lector.GetOrdinal("categoria"));
                tope.Acumulado = lector.GetDecimal(lector.GetOrdinal("acumulado"));
            }
            return tope;
        }

        public async Task<VentaAnuladaDto> Anular(long idVenta, string motivo, string codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT * FROM fn_anular_venta(@p_idventa, @p_motivo, @p_codusuario, @p_fecha)", conexion);
            comando.Parameters.Add("p_idventa", NpgsqlDbType.Bigint).Value = idVenta;
            comando.Parameters.Add("p_motivo", NpgsqlDbType.Varchar).Value = motivo;
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = codUsuario;
            comando.Parameters.Add("p_fecha", NpgsqlDbType.Timestamp).Value = Ahora();

            try
            {
                await using var lector = await comando.ExecuteReaderAsync();
                await lector.ReadAsync();

                return new VentaAnuladaDto
                {
                    IdVenta = lector.GetInt64(lector.GetOrdinal("out_idventa")),
                    Codigo = lector.GetString(lector.GetOrdinal("out_codigo")).Trim(),
                    Serie = lector.GetString(lector.GetOrdinal("out_serie")).Trim(),
                    Numero = lector.GetInt32(lector.GetOrdinal("out_numero")),
                    Total = lector.GetDecimal(lector.GetOrdinal("out_total"))
                };
            }
            catch (PostgresException ex) when (ex.SqlState == "U0014")
            {
                throw new VentaInvalidaException(ex.MessageText);
            }
        }
    }
}
