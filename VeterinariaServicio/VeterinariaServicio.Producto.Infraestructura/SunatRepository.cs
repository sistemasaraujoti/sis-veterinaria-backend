using Npgsql;
using NpgsqlTypes;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Infraestructura
{
    public class SunatRepository : ISunatRepository
    {
        private readonly ConexionFactory _conexionFactory;

        public SunatRepository(ConexionFactory conexionFactory)
        {
            _conexionFactory = conexionFactory;
        }

        // Misma regla de hora que en el resto de Producto (UTC-5).
        private static DateTime Ahora() => DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-5), DateTimeKind.Unspecified);

        private static string? Texto(NpgsqlDataReader l, string columna)
        {
            var i = l.GetOrdinal(columna);
            return l.IsDBNull(i) ? null : l.GetString(i).Trim();
        }

        private static EmisorSunatDto LeerEmisor(NpgsqlDataReader l) => new()
        {
            Ruc = Texto(l, "ruc")!,
            RazonSocial = Texto(l, "razonsocial")!,
            NombreComercial = Texto(l, "nombrecomercial"),
            Direccion = Texto(l, "direccion") ?? string.Empty,
            Telefono = Texto(l, "telefono"),
            Ubicacion = string.Join(" - ", new[] { Texto(l, "distrito"), Texto(l, "provincia"), Texto(l, "departamento") }
                .Where(t => !string.IsNullOrWhiteSpace(t))),
            Regimen = Texto(l, "regimen") ?? "G"
        };

        public async Task<ComprobanteSunatDto?> ObtenerComprobante(long idVenta)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            ComprobanteSunatDto comprobante;

            await using (var cabecera = new NpgsqlCommand(
                @"SELECT v.idventa, v.codigo, v.serie, v.numero, v.fecha_emision, v.fecharegistro,
                         v.moneda, v.igv_porcentaje, v.total_gravado, v.total_inafecto, v.igv, v.total, v.estado,
                         v.cliente_tipodoc, v.cliente_numdoc, v.cliente_nombre,
                         e.ruc, e.razonsocial, e.nombrecomercial, e.direccion, e.telefono, e.distrito, e.provincia,
                         e.departamento, e.regimen
                    FROM documento_venta_cabecera v
                    CROSS JOIN empresa e
                   WHERE v.idventa = @p_idventa AND e.idempresa = 1", conexion))
            {
                cabecera.Parameters.Add("p_idventa", NpgsqlDbType.Bigint).Value = idVenta;
                await using var l = await cabecera.ExecuteReaderAsync();
                if (!await l.ReadAsync())
                {
                    return null;
                }

                // La hora sale de fecharegistro (la fecha de emisión es solo un día).
                var colRegistro = l.GetOrdinal("fecharegistro");
                var hora = l.IsDBNull(colRegistro) ? TimeSpan.Zero : l.GetDateTime(colRegistro).TimeOfDay;

                comprobante = new ComprobanteSunatDto
                {
                    IdVenta = l.GetInt64(l.GetOrdinal("idventa")),
                    Codigo = Texto(l, "codigo")!,
                    Serie = Texto(l, "serie")!,
                    Numero = l.GetInt32(l.GetOrdinal("numero")),
                    FechaEmision = l.GetFieldValue<DateOnly>(l.GetOrdinal("fecha_emision")).ToDateTime(TimeOnly.MinValue),
                    HoraEmision = new TimeSpan(hora.Hours, hora.Minutes, hora.Seconds),
                    Moneda = Texto(l, "moneda")!,
                    IgvPorcentaje = l.GetDecimal(l.GetOrdinal("igv_porcentaje")),
                    TotalGravado = l.GetDecimal(l.GetOrdinal("total_gravado")),
                    TotalInafecto = l.GetDecimal(l.GetOrdinal("total_inafecto")),
                    Igv = l.GetDecimal(l.GetOrdinal("igv")),
                    Total = l.GetDecimal(l.GetOrdinal("total")),
                    Estado = Texto(l, "estado")!,
                    ClienteTipoDoc = Texto(l, "cliente_tipodoc")!,
                    ClienteNumDoc = Texto(l, "cliente_numdoc")!,
                    ClienteNombre = Texto(l, "cliente_nombre")!,
                    Emisor = LeerEmisor(l)
                };
            }

            await using (var detalle = new NpgsqlCommand(
                @"SELECT d.item, d.idproducto, d.descripcion, d.cantidad, d.precio_unitario, d.valor_unitario,
                         d.valor_venta, d.igv, d.afectacion_igv, c.descripcion AS categoria
                    FROM documento_venta_detalle d
                    LEFT JOIN categorias c ON c.idcategoria = d.idcategoria
                   WHERE d.idventa = @p_idventa
                   ORDER BY d.item", conexion))
            {
                detalle.Parameters.Add("p_idventa", NpgsqlDbType.Bigint).Value = idVenta;
                await using var l = await detalle.ExecuteReaderAsync();
                while (await l.ReadAsync())
                {
                    comprobante.Items.Add(new ComprobanteSunatItemDto
                    {
                        Item = l.GetInt16(l.GetOrdinal("item")),
                        IdProducto = Texto(l, "idproducto")!,
                        Descripcion = Texto(l, "descripcion")!,
                        Categoria = Texto(l, "categoria") ?? string.Empty,
                        Cantidad = l.GetInt32(l.GetOrdinal("cantidad")),
                        PrecioUnitario = l.GetDecimal(l.GetOrdinal("precio_unitario")),
                        ValorUnitario = l.GetDecimal(l.GetOrdinal("valor_unitario")),
                        ValorVenta = l.GetDecimal(l.GetOrdinal("valor_venta")),
                        Igv = l.GetDecimal(l.GetOrdinal("igv")),
                        AfectacionIgv = Texto(l, "afectacion_igv") ?? string.Empty
                    });
                }
            }

            return comprobante;
        }

        public async Task<ResumenDiarioDto?> ObtenerResumenDiario(DateTime fechaEmision, IReadOnlyCollection<long>? idVentas = null, bool soloPendientes = false)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            ResumenDiarioDto resumen;

            await using (var empresa = new NpgsqlCommand(
                "SELECT ruc, razonsocial, nombrecomercial, direccion, telefono, distrito, provincia, departamento, regimen, codmoneda FROM empresa WHERE idempresa = 1", conexion))
            {
                await using var l = await empresa.ExecuteReaderAsync();
                if (!await l.ReadAsync())
                {
                    return null;
                }
                resumen = new ResumenDiarioDto
                {
                    Emisor = LeerEmisor(l),
                    Moneda = Texto(l, "codmoneda")!,
                    FechaEmision = fechaEmision.Date,
                    FechaGeneracion = Ahora().Date
                };
            }

            await using (var boletas = new NpgsqlCommand(
                @"SELECT v.idventa, v.serie, v.numero, v.cliente_tipodoc, v.cliente_numdoc,
                         v.total, v.total_gravado, v.total_inafecto, v.igv, v.igv_porcentaje
                    FROM documento_venta_cabecera v
                    LEFT JOIN documento_sunat ds ON ds.idventa = v.idventa
                   WHERE v.codigo = '03' AND v.estado = 'E' AND v.fecha_emision = @p_fecha
                     AND (@p_ids::bigint[] IS NULL OR v.idventa = ANY(@p_ids))
                     AND (NOT @p_pendientes OR ds.estado IN ('P', 'R', 'X'))
                   ORDER BY v.serie, v.numero", conexion))
            {
                boletas.Parameters.Add("p_fecha", NpgsqlDbType.Date).Value = DateOnly.FromDateTime(fechaEmision);
                boletas.Parameters.Add("p_ids", NpgsqlDbType.Array | NpgsqlDbType.Bigint).Value =
                    idVentas is { Count: > 0 } ? idVentas.ToArray() : DBNull.Value;
                boletas.Parameters.Add("p_pendientes", NpgsqlDbType.Boolean).Value = soloPendientes;
                await using var l = await boletas.ExecuteReaderAsync();
                while (await l.ReadAsync())
                {
                    resumen.Boletas.Add(new ResumenBoletaDto
                    {
                        IdVenta = l.GetInt64(l.GetOrdinal("idventa")),
                        Serie = Texto(l, "serie")!,
                        Numero = l.GetInt32(l.GetOrdinal("numero")),
                        ClienteTipoDoc = Texto(l, "cliente_tipodoc")!,
                        ClienteNumDoc = Texto(l, "cliente_numdoc")!,
                        Total = l.GetDecimal(l.GetOrdinal("total")),
                        TotalGravado = l.GetDecimal(l.GetOrdinal("total_gravado")),
                        TotalInafecto = l.GetDecimal(l.GetOrdinal("total_inafecto")),
                        Igv = l.GetDecimal(l.GetOrdinal("igv")),
                        IgvPorcentaje = l.GetDecimal(l.GetOrdinal("igv_porcentaje"))
                    });
                }
            }

            return resumen;
        }

        public async Task<int> SiguienteCorrelativoResumen(DateTime fechaGeneracion)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                "SELECT COALESCE(MAX(correlativo), 0) + 1 FROM resumen_sunat WHERE fecha_generacion = @p_fecha", conexion);
            cmd.Parameters.Add("p_fecha", NpgsqlDbType.Date).Value = DateOnly.FromDateTime(fechaGeneracion);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        public async Task<long> CrearResumen(ResumenDiarioDto resumen, string nombreArchivo, string xmlFirmado)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                @"INSERT INTO resumen_sunat
                    (fecha_generacion, correlativo, fecha_referencia, estado, nombre_archivo, cantidad, xml_firmado,
                     mensaje_respuesta, tipo)
                  VALUES (@p_generacion, @p_correlativo, @p_referencia, 'X', @p_nombre, @p_cantidad, @p_xml,
                          'Aun no se envia a SUNAT', @p_tipo)
                  RETURNING idresumen", conexion);
            cmd.Parameters.Add("p_tipo", NpgsqlDbType.Char).Value = resumen.EsBaja ? "B" : "A";
            cmd.Parameters.Add("p_generacion", NpgsqlDbType.Date).Value = DateOnly.FromDateTime(resumen.FechaGeneracion);
            cmd.Parameters.Add("p_correlativo", NpgsqlDbType.Integer).Value = resumen.Correlativo;
            cmd.Parameters.Add("p_referencia", NpgsqlDbType.Date).Value = DateOnly.FromDateTime(resumen.FechaEmision);
            cmd.Parameters.Add("p_nombre", NpgsqlDbType.Varchar).Value = nombreArchivo;
            cmd.Parameters.Add("p_cantidad", NpgsqlDbType.Integer).Value = resumen.Boletas.Count;
            cmd.Parameters.Add("p_xml", NpgsqlDbType.Text).Value = xmlFirmado;
            return Convert.ToInt64(await cmd.ExecuteScalarAsync());
        }

        public async Task MarcarResumenEnviado(long idResumen, string ticket, IReadOnlyCollection<long> idVentas)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();
            await using var tx = await conexion.BeginTransactionAsync();

            await using (var cmd = new NpgsqlCommand(
                @"UPDATE resumen_sunat
                     SET estado = 'T', ticket = @p_ticket, mensaje_respuesta = 'Enviado, falta consultar el ticket',
                         fecha_envio = @p_ahora, fechamodificacion = @p_ahora
                   WHERE idresumen = @p_id", conexion, tx))
            {
                cmd.Parameters.Add("p_ticket", NpgsqlDbType.Varchar).Value = ticket;
                cmd.Parameters.Add("p_ahora", NpgsqlDbType.Timestamp).Value = Ahora();
                cmd.Parameters.Add("p_id", NpgsqlDbType.Bigint).Value = idResumen;
                await cmd.ExecuteNonQueryAsync();
            }

            await using (var cmd = new NpgsqlCommand(
                @"UPDATE documento_sunat
                     SET estado = 'T', idresumen = @p_id, intentos = intentos + 1,
                         fecha_envio = @p_ahora, fechamodificacion = @p_ahora
                   WHERE idventa = ANY(@p_ids)", conexion, tx))
            {
                cmd.Parameters.Add("p_id", NpgsqlDbType.Bigint).Value = idResumen;
                cmd.Parameters.Add("p_ahora", NpgsqlDbType.Timestamp).Value = Ahora();
                cmd.Parameters.Add("p_ids", NpgsqlDbType.Array | NpgsqlDbType.Bigint).Value = idVentas.ToArray();
                await cmd.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
        }

        public async Task MarcarResumenError(long idResumen, string mensaje)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                @"UPDATE resumen_sunat
                     SET estado = 'X', mensaje_respuesta = @p_mensaje, fechamodificacion = @p_ahora
                   WHERE idresumen = @p_id", conexion);
            cmd.Parameters.Add("p_mensaje", NpgsqlDbType.Varchar).Value = Recortar(mensaje, 500);
            cmd.Parameters.Add("p_ahora", NpgsqlDbType.Timestamp).Value = Ahora();
            cmd.Parameters.Add("p_id", NpgsqlDbType.Bigint).Value = idResumen;
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<ResumenSunatDto?> ObtenerResumen(long idResumen)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                @"SELECT idresumen, (SELECT ruc FROM empresa WHERE idempresa = 1) AS ruc, nombre_archivo, cantidad, ticket,
                         estado, codigo_respuesta, mensaje_respuesta, tipo
                    FROM resumen_sunat WHERE idresumen = @p_id", conexion);
            cmd.Parameters.Add("p_id", NpgsqlDbType.Bigint).Value = idResumen;
            await using var l = await cmd.ExecuteReaderAsync();
            if (!await l.ReadAsync())
            {
                return null;
            }
            return new ResumenSunatDto
            {
                IdResumen = l.GetInt64(l.GetOrdinal("idresumen")),
                Ruc = Texto(l, "ruc") ?? string.Empty,
                NombreArchivo = Texto(l, "nombre_archivo")!,
                Cantidad = l.GetInt32(l.GetOrdinal("cantidad")),
                Ticket = Texto(l, "ticket"),
                Estado = Texto(l, "estado")!,
                CodigoRespuesta = Texto(l, "codigo_respuesta"),
                MensajeRespuesta = Texto(l, "mensaje_respuesta"),
                Tipo = Texto(l, "tipo") ?? "A"
            };
        }

        public async Task GuardarResultadoResumen(long idResumen, string estado, string? codigo, string? mensaje, byte[]? cdr)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();
            await using var tx = await conexion.BeginTransactionAsync();

            string tipo;
            await using (var cmd = new NpgsqlCommand(
                @"UPDATE resumen_sunat
                     SET estado = @p_estado, codigo_respuesta = @p_codigo, mensaje_respuesta = @p_mensaje,
                         cdr_zip = @p_cdr, fecha_consulta = @p_ahora, fechamodificacion = @p_ahora
                   WHERE idresumen = @p_id
                   RETURNING tipo", conexion, tx))
            {
                Parametros(cmd, idResumen, estado, codigo, mensaje, cdr);
                tipo = ((string?)await cmd.ExecuteScalarAsync())?.Trim() ?? "A";
            }

            if (tipo == "B")
            {
                await GuardarResultadoBaja(conexion, tx, idResumen, estado, codigo, mensaje);
                await tx.CommitAsync();
                return;
            }

            await using (var cmd = new NpgsqlCommand(
                @"UPDATE documento_sunat
                     SET estado = @p_estado, codigo_respuesta = @p_codigo, mensaje_respuesta = @p_mensaje,
                         cdr_zip = @p_cdr, fechamodificacion = @p_ahora
                   WHERE idresumen = @p_id", conexion, tx))
            {
                Parametros(cmd, idResumen, estado, codigo, mensaje, cdr);
                await cmd.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
        }

        /// <summary>
        /// Respuesta de SUNAT a una baja: deja baja_estado E o R en la boleta (su estado E no cambia). Si la aceptó,
        /// anula la venta en la MISMA transacción (devuelve el stock con el motivo y el usuario guardados al pedirla).
        /// </summary>
        private static async Task GuardarResultadoBaja(
            NpgsqlConnection conexion, NpgsqlTransaction tx, long idResumen, string estado, string? codigo, string? mensaje)
        {
            var ahora = Ahora();
            var ventas = new List<(long IdVenta, string Motivo, string Usuario)>();

            await using (var cmd = new NpgsqlCommand(
                @"UPDATE documento_sunat
                     SET baja_estado = @p_estado, baja_codigo = @p_codigo, baja_mensaje = @p_mensaje,
                         fechamodificacion = @p_ahora
                   WHERE idresumen_baja = @p_id
                   RETURNING idventa, baja_motivo, baja_usuario", conexion, tx))
            {
                cmd.Parameters.Add("p_estado", NpgsqlDbType.Char).Value = estado;
                cmd.Parameters.Add("p_codigo", NpgsqlDbType.Varchar).Value = (object?)codigo ?? DBNull.Value;
                cmd.Parameters.Add("p_mensaje", NpgsqlDbType.Varchar).Value =
                    mensaje is null ? DBNull.Value : Recortar(mensaje, 500);
                cmd.Parameters.Add("p_ahora", NpgsqlDbType.Timestamp).Value = ahora;
                cmd.Parameters.Add("p_id", NpgsqlDbType.Bigint).Value = idResumen;
                await using var l = await cmd.ExecuteReaderAsync();
                while (await l.ReadAsync())
                {
                    ventas.Add((l.GetInt64(0), Texto(l, "baja_motivo") ?? "Baja ante SUNAT", Texto(l, "baja_usuario") ?? string.Empty));
                }
            }

            if (estado != "E")
            {
                return;
            }

            foreach (var v in ventas)
            {
                await using var anular = new NpgsqlCommand("SELECT * FROM fn_anular_venta(@p_id, @p_motivo, @p_usuario, @p_fecha)", conexion, tx);
                anular.Parameters.Add("p_id", NpgsqlDbType.Bigint).Value = v.IdVenta;
                anular.Parameters.Add("p_motivo", NpgsqlDbType.Varchar).Value = v.Motivo;
                anular.Parameters.Add("p_usuario", NpgsqlDbType.Varchar).Value = v.Usuario;
                anular.Parameters.Add("p_fecha", NpgsqlDbType.Timestamp).Value = ahora;
                await anular.ExecuteNonQueryAsync();
            }
        }

        public async Task<EstadoBajaDto?> ObtenerEstadoBaja(long idVenta)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                @"SELECT v.codigo, v.fecha_emision, v.estado AS estado_venta, ds.estado, ds.baja_estado,
                         EXISTS (SELECT 1 FROM venta_cambio c WHERE c.idventa = v.idventa) AS tiene_cambios
                    FROM documento_venta_cabecera v
                    LEFT JOIN documento_sunat ds ON ds.idventa = v.idventa
                   WHERE v.idventa = @p_id", conexion);
            cmd.Parameters.Add("p_id", NpgsqlDbType.Bigint).Value = idVenta;
            await using var l = await cmd.ExecuteReaderAsync();
            if (!await l.ReadAsync())
            {
                return null;
            }
            return new EstadoBajaDto
            {
                Codigo = Texto(l, "codigo")!,
                FechaEmision = l.GetFieldValue<DateOnly>(l.GetOrdinal("fecha_emision")).ToDateTime(TimeOnly.MinValue),
                EstadoVenta = Texto(l, "estado_venta")!,
                EstadoSunat = Texto(l, "estado"),
                BajaEstado = Texto(l, "baja_estado"),
                TieneCambios = l.GetBoolean(l.GetOrdinal("tiene_cambios"))
            };
        }

        public async Task MarcarBajaEnviada(long idResumen, string ticket, long idVenta, string motivo, string codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();
            await using var tx = await conexion.BeginTransactionAsync();
            var ahora = Ahora();

            await using (var cmd = new NpgsqlCommand(
                @"UPDATE resumen_sunat
                     SET estado = 'T', ticket = @p_ticket, mensaje_respuesta = 'Baja enviada, falta consultar el ticket',
                         fecha_envio = @p_ahora, fechamodificacion = @p_ahora
                   WHERE idresumen = @p_id", conexion, tx))
            {
                cmd.Parameters.Add("p_ticket", NpgsqlDbType.Varchar).Value = ticket;
                cmd.Parameters.Add("p_ahora", NpgsqlDbType.Timestamp).Value = ahora;
                cmd.Parameters.Add("p_id", NpgsqlDbType.Bigint).Value = idResumen;
                await cmd.ExecuteNonQueryAsync();
            }

            await using (var cmd = new NpgsqlCommand(
                @"UPDATE documento_sunat
                     SET baja_estado = 'T', idresumen_baja = @p_id, baja_motivo = @p_motivo, baja_usuario = @p_usuario,
                         baja_codigo = NULL, baja_mensaje = 'Baja enviada, falta consultar el ticket',
                         fechamodificacion = @p_ahora
                   WHERE idventa = @p_idventa", conexion, tx))
            {
                cmd.Parameters.Add("p_id", NpgsqlDbType.Bigint).Value = idResumen;
                cmd.Parameters.Add("p_motivo", NpgsqlDbType.Varchar).Value = Recortar(motivo, 250);
                cmd.Parameters.Add("p_usuario", NpgsqlDbType.Varchar).Value = Recortar(codUsuario, 20);
                cmd.Parameters.Add("p_ahora", NpgsqlDbType.Timestamp).Value = ahora;
                cmd.Parameters.Add("p_idventa", NpgsqlDbType.Bigint).Value = idVenta;
                await cmd.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
        }

        public async Task<string?> ObtenerHashBoleta(long idVenta)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                "SELECT hash_firma FROM documento_sunat WHERE idventa = @p_id", conexion);
            cmd.Parameters.Add("p_id", NpgsqlDbType.Bigint).Value = idVenta;
            var valor = await cmd.ExecuteScalarAsync();
            return valor is null or DBNull ? null : ((string)valor).Trim();
        }

        public async Task GuardarFirmaBoleta(long idVenta, string nombreArchivo, string hash, string xmlFirmado)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                @"UPDATE documento_sunat
                     SET nombre_archivo = @p_nombre, hash_firma = @p_hash, xml_firmado = @p_xml,
                         fechamodificacion = @p_ahora
                   WHERE idventa = @p_id AND hash_firma IS NULL", conexion);
            cmd.Parameters.Add("p_nombre", NpgsqlDbType.Varchar).Value = nombreArchivo;
            cmd.Parameters.Add("p_hash", NpgsqlDbType.Varchar).Value = hash;
            cmd.Parameters.Add("p_xml", NpgsqlDbType.Text).Value = xmlFirmado;
            cmd.Parameters.Add("p_ahora", NpgsqlDbType.Timestamp).Value = Ahora();
            cmd.Parameters.Add("p_id", NpgsqlDbType.Bigint).Value = idVenta;
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<List<BoletaSunatDto>> ListarBoletas(DateTime desde, DateTime hasta)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                @"SELECT v.idventa, v.codigo, v.serie, v.numero, v.fecha_emision, v.estado AS estado_venta,
                         v.cliente_nombre, v.cliente_tipodoc, v.cliente_numdoc, v.total,
                         ds.estado, ds.idresumen, rs.fecha_generacion, rs.correlativo, rs.ticket,
                         ds.codigo_respuesta, ds.mensaje_respuesta, ds.fecha_envio,
                         ds.baja_estado, ds.idresumen_baja, ds.baja_mensaje,
                         rb.fecha_generacion AS fecha_baja, rb.correlativo AS correlativo_baja, rb.ticket AS ticket_baja
                    FROM documento_sunat ds
                    JOIN documento_venta_cabecera v ON v.idventa = ds.idventa
                    LEFT JOIN resumen_sunat rs ON rs.idresumen = ds.idresumen
                    LEFT JOIN resumen_sunat rb ON rb.idresumen = ds.idresumen_baja
                   WHERE v.fecha_emision BETWEEN @p_desde AND @p_hasta
                   ORDER BY v.fecha_emision DESC, v.serie, v.numero DESC
                   LIMIT 1000", conexion);
            cmd.Parameters.Add("p_desde", NpgsqlDbType.Date).Value = DateOnly.FromDateTime(desde);
            cmd.Parameters.Add("p_hasta", NpgsqlDbType.Date).Value = DateOnly.FromDateTime(hasta);

            var lista = new List<BoletaSunatDto>();
            await using var l = await cmd.ExecuteReaderAsync();
            while (await l.ReadAsync())
            {
                var colResumen = l.GetOrdinal("idresumen");
                var colEnvio = l.GetOrdinal("fecha_envio");
                var tieneResumen = !l.IsDBNull(colResumen);
                var colBaja = l.GetOrdinal("idresumen_baja");
                var tieneBaja = !l.IsDBNull(colBaja);
                lista.Add(new BoletaSunatDto
                {
                    IdVenta = l.GetInt64(l.GetOrdinal("idventa")),
                    Codigo = Texto(l, "codigo")!,
                    Serie = Texto(l, "serie")!,
                    Numero = l.GetInt32(l.GetOrdinal("numero")),
                    FechaEmision = l.GetFieldValue<DateOnly>(l.GetOrdinal("fecha_emision")).ToString("yyyy-MM-dd"),
                    ClienteNombre = Texto(l, "cliente_nombre") ?? string.Empty,
                    ClienteTipoDoc = Texto(l, "cliente_tipodoc") ?? string.Empty,
                    ClienteNumDoc = Texto(l, "cliente_numdoc") ?? string.Empty,
                    Total = l.GetDecimal(l.GetOrdinal("total")),
                    Anulada = Texto(l, "estado_venta") != "E",
                    Estado = Texto(l, "estado")!,
                    IdResumen = tieneResumen ? l.GetInt64(colResumen) : null,
                    Resumen = tieneResumen
                        ? $"RC-{l.GetFieldValue<DateOnly>(l.GetOrdinal("fecha_generacion")):yyyyMMdd}-{l.GetInt32(l.GetOrdinal("correlativo"))}"
                        : null,
                    Ticket = Texto(l, "ticket"),
                    CodigoRespuesta = Texto(l, "codigo_respuesta"),
                    MensajeRespuesta = Texto(l, "mensaje_respuesta"),
                    FechaEnvio = l.IsDBNull(colEnvio) ? null : l.GetDateTime(colEnvio),
                    BajaEstado = Texto(l, "baja_estado"),
                    IdResumenBaja = tieneBaja ? l.GetInt64(colBaja) : null,
                    ResumenBaja = tieneBaja
                        ? $"RC-{l.GetFieldValue<DateOnly>(l.GetOrdinal("fecha_baja")):yyyyMMdd}-{l.GetInt32(l.GetOrdinal("correlativo_baja"))}"
                        : null,
                    TicketBaja = Texto(l, "ticket_baja"),
                    BajaMensaje = Texto(l, "baja_mensaje")
                });
            }
            return lista;
        }

        public async Task<ArchivosResumenSunatDto?> ObtenerArchivosResumen(long idResumen)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                "SELECT nombre_archivo, estado, xml_firmado, cdr_zip FROM resumen_sunat WHERE idresumen = @p_id", conexion);
            cmd.Parameters.Add("p_id", NpgsqlDbType.Bigint).Value = idResumen;
            await using var l = await cmd.ExecuteReaderAsync();
            if (!await l.ReadAsync())
            {
                return null;
            }
            var colCdr = l.GetOrdinal("cdr_zip");
            return new ArchivosResumenSunatDto
            {
                NombreArchivo = Texto(l, "nombre_archivo")!,
                Estado = Texto(l, "estado")!,
                XmlFirmado = l.IsDBNull(l.GetOrdinal("xml_firmado")) ? null : l.GetString(l.GetOrdinal("xml_firmado")),
                Cdr = l.IsDBNull(colCdr) ? null : l.GetFieldValue<byte[]>(colCdr)
            };
        }

        public async Task<long?> ObtenerIdResumenDeBoleta(long idVenta)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                "SELECT idresumen FROM documento_sunat WHERE idventa = @p_id", conexion);
            cmd.Parameters.Add("p_id", NpgsqlDbType.Bigint).Value = idVenta;
            var valor = await cmd.ExecuteScalarAsync();
            return valor is null or DBNull ? null : Convert.ToInt64(valor);
        }

        private static void Parametros(NpgsqlCommand cmd, long idResumen, string estado, string? codigo, string? mensaje, byte[]? cdr)
        {
            cmd.Parameters.Add("p_estado", NpgsqlDbType.Char).Value = estado;
            cmd.Parameters.Add("p_codigo", NpgsqlDbType.Varchar).Value = (object?)codigo ?? DBNull.Value;
            cmd.Parameters.Add("p_mensaje", NpgsqlDbType.Varchar).Value =
                mensaje is null ? DBNull.Value : Recortar(mensaje, 500);
            cmd.Parameters.Add("p_cdr", NpgsqlDbType.Bytea).Value = (object?)cdr ?? DBNull.Value;
            cmd.Parameters.Add("p_ahora", NpgsqlDbType.Timestamp).Value = Ahora();
            cmd.Parameters.Add("p_id", NpgsqlDbType.Bigint).Value = idResumen;
        }

        private static string Recortar(string texto, int maximo) =>
            texto.Length <= maximo ? texto : texto[..maximo];
    }
}
