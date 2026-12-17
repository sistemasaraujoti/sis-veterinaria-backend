using Npgsql;
using NpgsqlTypes;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Infraestructura
{
    public class CajaRepository : ICajaRepository
    {
        private readonly ConexionFactory _conexionFactory;

        public CajaRepository(ConexionFactory conexionFactory)
        {
            _conexionFactory = conexionFactory;
        }

        // Misma regla de hora que en el resto de Producto (UTC-5, Kind = Unspecified).
        private static DateTime Ahora() =>
            DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-5), DateTimeKind.Unspecified);

        private static object Valor(string? texto) => (object?)texto ?? DBNull.Value;

        private static string? Texto(NpgsqlDataReader lector, string columna)
        {
            var i = lector.GetOrdinal(columna);
            return lector.IsDBNull(i) ? null : lector.GetString(i).Trim();
        }

        public async Task<long> Abrir(decimal montoInicial, string codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT fn_caja_abrir(@p_monto_inicial, @p_codusuario, @p_fecha)", conexion);
            comando.Parameters.Add("p_monto_inicial", NpgsqlDbType.Numeric).Value = montoInicial;
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = codUsuario;
            comando.Parameters.Add("p_fecha", NpgsqlDbType.Timestamp).Value = Ahora();

            try
            {
                return (long)(await comando.ExecuteScalarAsync())!;
            }
            catch (PostgresException ex) when (ex.SqlState == "U0015")
            {
                throw new CajaInvalidaException(ex.MessageText);
            }
        }

        public async Task<CajaActualDto> ObtenerActual()
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            var actual = new CajaActualDto();

            long idCaja;
            DateTime apertura;
            string usuarioApertura;
            await using (var comando = new NpgsqlCommand(
                "SELECT idcaja, fecha_apertura, usuario_apertura FROM fn_caja_abierta()", conexion))
            await using (var lector = await comando.ExecuteReaderAsync())
            {
                if (!await lector.ReadAsync())
                {
                    return actual;
                }
                idCaja = lector.GetInt64(0);
                apertura = lector.GetDateTime(1);
                usuarioApertura = lector.GetString(2).Trim();
            }

            await using (var comando = new NpgsqlCommand("SELECT * FROM fn_caja_resumen(@p_idcaja)", conexion))
            {
                comando.Parameters.Add("p_idcaja", NpgsqlDbType.Bigint).Value = idCaja;
                await using var lector = await comando.ExecuteReaderAsync();
                await lector.ReadAsync();

                actual.Resumen = new CajaResumenDto
                {
                    IdCaja = idCaja,
                    Estado = lector.GetString(lector.GetOrdinal("estado")).Trim(),
                    FechaApertura = apertura,
                    UsuarioApertura = usuarioApertura,
                    MontoInicial = lector.GetDecimal(lector.GetOrdinal("monto_inicial")),
                    VentasEfectivo = lector.GetDecimal(lector.GetOrdinal("ventas_efectivo")),
                    TotalVentas = lector.GetDecimal(lector.GetOrdinal("total_ventas")),
                    CantidadVentas = lector.GetInt64(lector.GetOrdinal("cantidad_ventas")),
                    Ingresos = lector.GetDecimal(lector.GetOrdinal("ingresos")),
                    Egresos = lector.GetDecimal(lector.GetOrdinal("egresos")),
                    EfectivoEsperado = lector.GetDecimal(lector.GetOrdinal("efectivo_esperado")),
                    AnuladasCantidad = lector.GetInt64(lector.GetOrdinal("anuladas_cantidad")),
                    AnuladasMonto = lector.GetDecimal(lector.GetOrdinal("anuladas_monto")),
                    DevolucionesCantidad = lector.GetInt64(lector.GetOrdinal("devoluciones_cantidad")),
                    DevolucionesMonto = lector.GetDecimal(lector.GetOrdinal("devoluciones_monto")),
                    DevolucionesEfectivo = lector.GetDecimal(lector.GetOrdinal("devoluciones_efectivo")),
                    CambiosCantidad = lector.GetInt64(lector.GetOrdinal("cambios_cantidad")),
                    CambiosMonto = lector.GetDecimal(lector.GetOrdinal("cambios_monto")),
                    IngresosDigital = lector.GetDecimal(lector.GetOrdinal("ingresos_digital")),
                    EgresosDigital = lector.GetDecimal(lector.GetOrdinal("egresos_digital"))
                };
            }

            actual.VentasPorMedio = await LeerVentasPorMedio(conexion, idCaja);
            actual.Movimientos = await LeerMovimientos(conexion, idCaja);
            actual.Devoluciones = await LeerDevoluciones(conexion, idCaja);

            actual.Abierta = true;
            return actual;
        }

        public async Task<long> RegistrarMovimiento(string tipo, decimal monto, string concepto, string codUsuario, string codTipoPago)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT fn_caja_movimiento_registrar(@p_tipo, @p_monto, @p_concepto, @p_codusuario, @p_fecha, @p_codtipopago)", conexion);
            comando.Parameters.Add("p_tipo", NpgsqlDbType.Char).Value = tipo;
            comando.Parameters.Add("p_monto", NpgsqlDbType.Numeric).Value = monto;
            comando.Parameters.Add("p_concepto", NpgsqlDbType.Varchar).Value = concepto;
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = codUsuario;
            comando.Parameters.Add("p_fecha", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codtipopago", NpgsqlDbType.Char).Value = codTipoPago;

            try
            {
                return (long)(await comando.ExecuteScalarAsync())!;
            }
            catch (PostgresException ex) when (ex.SqlState == "U0015")
            {
                throw new CajaInvalidaException(ex.MessageText);
            }
        }

        public async Task CambiarMedioMovimiento(long idMovimiento, string codTipoPago, string codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT fn_caja_movimiento_cambiar_medio(@p_idmovimiento, @p_codtipopago, @p_codusuario, @p_fecha)", conexion);
            comando.Parameters.Add("p_idmovimiento", NpgsqlDbType.Bigint).Value = idMovimiento;
            comando.Parameters.Add("p_codtipopago", NpgsqlDbType.Char).Value = codTipoPago;
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = codUsuario;
            comando.Parameters.Add("p_fecha", NpgsqlDbType.Timestamp).Value = Ahora();

            try
            {
                await comando.ExecuteNonQueryAsync();
            }
            catch (PostgresException ex) when (ex.SqlState == "U0015")
            {
                throw new CajaInvalidaException(ex.MessageText);
            }
        }

        public async Task AnularMovimiento(long idMovimiento, string motivo, string codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT fn_caja_movimiento_anular(@p_idmovimiento, @p_motivo, @p_codusuario, @p_fecha)", conexion);
            comando.Parameters.Add("p_idmovimiento", NpgsqlDbType.Bigint).Value = idMovimiento;
            comando.Parameters.Add("p_motivo", NpgsqlDbType.Varchar).Value = motivo;
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = codUsuario;
            comando.Parameters.Add("p_fecha", NpgsqlDbType.Timestamp).Value = Ahora();

            try
            {
                await comando.ExecuteNonQueryAsync();
            }
            catch (PostgresException ex) when (ex.SqlState == "U0015")
            {
                throw new CajaInvalidaException(ex.MessageText);
            }
        }

        public async Task<CajaCierreDto> Cerrar(long idCaja, decimal efectivoContado, string? observacion, string codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT * FROM fn_caja_cerrar(@p_idcaja, @p_efectivo_contado, @p_observacion, @p_codusuario, @p_fecha)",
                conexion);
            comando.Parameters.Add("p_idcaja", NpgsqlDbType.Bigint).Value = idCaja;
            comando.Parameters.Add("p_efectivo_contado", NpgsqlDbType.Numeric).Value = efectivoContado;
            comando.Parameters.Add("p_observacion", NpgsqlDbType.Varchar).Value = Valor(observacion);
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = codUsuario;
            comando.Parameters.Add("p_fecha", NpgsqlDbType.Timestamp).Value = Ahora();

            try
            {
                await using var lector = await comando.ExecuteReaderAsync();
                await lector.ReadAsync();

                return new CajaCierreDto
                {
                    EfectivoEsperado = lector.GetDecimal(lector.GetOrdinal("efectivo_esperado")),
                    EfectivoContado = lector.GetDecimal(lector.GetOrdinal("efectivo_contado")),
                    Diferencia = lector.GetDecimal(lector.GetOrdinal("diferencia"))
                };
            }
            catch (PostgresException ex) when (ex.SqlState == "U0015")
            {
                throw new CajaInvalidaException(ex.MessageText);
            }
        }

        public async Task<List<CajaHistorialDto>> Listar(DateTime desde, DateTime hasta)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand("SELECT * FROM fn_caja_listar(@p_desde, @p_hasta)", conexion);
            comando.Parameters.Add("p_desde", NpgsqlDbType.Date).Value = DateOnly.FromDateTime(desde);
            comando.Parameters.Add("p_hasta", NpgsqlDbType.Date).Value = DateOnly.FromDateTime(hasta);

            var lista = new List<CajaHistorialDto>();
            await using var lector = await comando.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                var colCierre = lector.GetOrdinal("fecha_cierre");
                var colContado = lector.GetOrdinal("efectivo_contado");
                var colDif = lector.GetOrdinal("diferencia");

                lista.Add(new CajaHistorialDto
                {
                    IdCaja = lector.GetInt64(lector.GetOrdinal("idcaja")),
                    Estado = lector.GetString(lector.GetOrdinal("estado")).Trim(),
                    FechaApertura = lector.GetDateTime(lector.GetOrdinal("fecha_apertura")),
                    UsuarioApertura = lector.GetString(lector.GetOrdinal("usuario_apertura")).Trim(),
                    MontoInicial = lector.GetDecimal(lector.GetOrdinal("monto_inicial")),
                    FechaCierre = lector.IsDBNull(colCierre) ? null : lector.GetDateTime(colCierre),
                    UsuarioCierre = Texto(lector, "usuario_cierre"),
                    TotalVentas = lector.GetDecimal(lector.GetOrdinal("total_ventas")),
                    VentasEfectivo = lector.GetDecimal(lector.GetOrdinal("ventas_efectivo")),
                    Ingresos = lector.GetDecimal(lector.GetOrdinal("ingresos")),
                    Egresos = lector.GetDecimal(lector.GetOrdinal("egresos")),
                    EfectivoEsperado = lector.GetDecimal(lector.GetOrdinal("efectivo_esperado")),
                    EfectivoContado = lector.IsDBNull(colContado) ? null : lector.GetDecimal(colContado),
                    Diferencia = lector.IsDBNull(colDif) ? null : lector.GetDecimal(colDif),
                    ObservacionCierre = Texto(lector, "observacion_cierre"),
                    AnuladasCantidad = lector.GetInt64(lector.GetOrdinal("anuladas_cantidad")),
                    AnuladasMonto = lector.GetDecimal(lector.GetOrdinal("anuladas_monto")),
                    DevolucionesCantidad = lector.GetInt64(lector.GetOrdinal("devoluciones_cantidad")),
                    DevolucionesMonto = lector.GetDecimal(lector.GetOrdinal("devoluciones_monto"))
                });
            }
            return lista;
        }

        public async Task<List<CajaVentaMedioPagoDto>> ListarVentasPorMedio(long idCaja)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();
            return await LeerVentasPorMedio(conexion, idCaja);
        }

        public async Task<List<CajaMovimientoDto>> ListarMovimientos(long idCaja)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();
            return await LeerMovimientos(conexion, idCaja);
        }

        public async Task<CajaDetalleDto> ObtenerDetalle(long idCaja)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            return new CajaDetalleDto
            {
                VentasPorMedio = await LeerVentasPorMedio(conexion, idCaja),
                Movimientos = await LeerMovimientos(conexion, idCaja),
                Devoluciones = await LeerDevoluciones(conexion, idCaja)
            };
        }

        private static async Task<List<CajaVentaMedioPagoDto>> LeerVentasPorMedio(NpgsqlConnection conexion, long idCaja)
        {
            await using var comando = new NpgsqlCommand("SELECT * FROM fn_caja_ventas_por_medio(@p_idcaja)", conexion);
            comando.Parameters.Add("p_idcaja", NpgsqlDbType.Bigint).Value = idCaja;

            var lista = new List<CajaVentaMedioPagoDto>();
            await using var lector = await comando.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                lista.Add(new CajaVentaMedioPagoDto
                {
                    CodTipoPago = lector.GetString(lector.GetOrdinal("codtipopago")).Trim(),
                    Descripcion = lector.GetString(lector.GetOrdinal("descripcion")).Trim(),
                    Cantidad = lector.GetInt64(lector.GetOrdinal("cantidad")),
                    Total = lector.GetDecimal(lector.GetOrdinal("total")),
                    Ingresos = lector.GetDecimal(lector.GetOrdinal("ingresos")),
                    Egresos = lector.GetDecimal(lector.GetOrdinal("egresos"))
                });
            }
            return lista;
        }

        private static async Task<List<CajaMovimientoDto>> LeerMovimientos(NpgsqlConnection conexion, long idCaja)
        {
            await using var comando = new NpgsqlCommand("SELECT * FROM fn_caja_movimientos(@p_idcaja)", conexion);
            comando.Parameters.Add("p_idcaja", NpgsqlDbType.Bigint).Value = idCaja;

            var lista = new List<CajaMovimientoDto>();
            await using var lector = await comando.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                lista.Add(new CajaMovimientoDto
                {
                    IdMovimiento = lector.GetInt64(lector.GetOrdinal("idmovimiento")),
                    Tipo = lector.GetString(lector.GetOrdinal("tipo")).Trim(),
                    Monto = lector.GetDecimal(lector.GetOrdinal("monto")),
                    Concepto = lector.GetString(lector.GetOrdinal("concepto")).Trim(),
                    Fecha = lector.GetDateTime(lector.GetOrdinal("fecha")),
                    CodUsuario = lector.GetString(lector.GetOrdinal("codusuario")).Trim(),
                    Estado = lector.GetString(lector.GetOrdinal("estado")).Trim(),
                    MotivoAnulacion = Texto(lector, "motivo_anulacion"),
                    CodTipoPago = lector.GetString(lector.GetOrdinal("codtipopago")).Trim(),
                    MedioDescripcion = lector.GetString(lector.GetOrdinal("medio_descripcion")).Trim(),
                    MedioCorregido = lector.GetBoolean(lector.GetOrdinal("medio_corregido"))
                });
            }
            return lista;
        }

        private static async Task<List<CajaDevolucionDto>> LeerDevoluciones(NpgsqlConnection conexion, long idCaja)
        {
            await using var comando = new NpgsqlCommand("SELECT * FROM fn_caja_devoluciones(@p_idcaja)", conexion);
            comando.Parameters.Add("p_idcaja", NpgsqlDbType.Bigint).Value = idCaja;

            var lista = new List<CajaDevolucionDto>();
            await using var lector = await comando.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                lista.Add(new CajaDevolucionDto
                {
                    IdVenta = lector.GetInt64(lector.GetOrdinal("idventa")),
                    Comprobante = lector.GetString(lector.GetOrdinal("comprobante")).Trim(),
                    ClienteNombre = lector.GetString(lector.GetOrdinal("cliente_nombre")).Trim(),
                    CodTipoPago = lector.GetString(lector.GetOrdinal("codtipopago")).Trim(),
                    Descripcion = lector.GetString(lector.GetOrdinal("descripcion")).Trim(),
                    Total = lector.GetDecimal(lector.GetOrdinal("total")),
                    FechaRegistro = lector.GetDateTime(lector.GetOrdinal("fecharegistro")),
                    FechaAnulacion = lector.GetDateTime(lector.GetOrdinal("fecha_anulacion")),
                    UsuarioAnulacion = Texto(lector, "usuario_anulacion"),
                    MotivoAnulacion = Texto(lector, "motivo_anulacion"),
                    DespuesCierre = lector.GetBoolean(lector.GetOrdinal("despues_cierre"))
                });
            }
            return lista;
        }
    }
}
