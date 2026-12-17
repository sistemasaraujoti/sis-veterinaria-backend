using Npgsql;
using NpgsqlTypes;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Infraestructura
{
    public class CambioRepository : ICambioRepository
    {
        /// <summary>Días que pasan desde la venta hasta que ya no admite cambios (el mismo valor que fn_registrar_cambio).</summary>
        private const int DiasPlazo = 7;

        private readonly ConexionFactory _conexionFactory;

        public CambioRepository(ConexionFactory conexionFactory)
        {
            _conexionFactory = conexionFactory;
        }

        // Misma regla de hora que en el resto de Producto (UTC-5, Kind = Unspecified).
        private static DateTime Ahora() =>
            DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-5), DateTimeKind.Unspecified);

        private static string? Texto(NpgsqlDataReader lector, string columna)
        {
            var i = lector.GetOrdinal(columna);
            return lector.IsDBNull(i) ? null : lector.GetString(i).Trim();
        }

        public async Task<CambioVentaDto?> BuscarVenta(string serie, int numero)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            CambioVentaDto venta;
            await using (var comando = new NpgsqlCommand(
                @"SELECT idventa, codigo, serie, numero, fecharegistro, cliente_nombre, total, estado
                    FROM documento_venta_cabecera
                   WHERE serie = @p_serie AND numero = @p_numero
                   ORDER BY idventa DESC
                   LIMIT 1", conexion))
            {
                comando.Parameters.Add("p_serie", NpgsqlDbType.Char).Value = serie;
                comando.Parameters.Add("p_numero", NpgsqlDbType.Integer).Value = numero;
                await using var lector = await comando.ExecuteReaderAsync();
                if (!await lector.ReadAsync())
                {
                    return null;
                }

                venta = new CambioVentaDto
                {
                    IdVenta = lector.GetInt64(lector.GetOrdinal("idventa")),
                    Codigo = lector.GetString(lector.GetOrdinal("codigo")).Trim(),
                    Serie = lector.GetString(lector.GetOrdinal("serie")).Trim(),
                    Numero = lector.GetInt32(lector.GetOrdinal("numero")),
                    FechaRegistro = lector.GetDateTime(lector.GetOrdinal("fecharegistro")),
                    ClienteNombre = lector.GetString(lector.GetOrdinal("cliente_nombre")).Trim(),
                    Total = lector.GetDecimal(lector.GetOrdinal("total")),
                    Estado = lector.GetString(lector.GetOrdinal("estado")).Trim()
                };
            }

            venta.DiasRestantes = DiasPlazo - (Ahora().Date - venta.FechaRegistro.Date).Days;
            if (venta.Estado != "E")
            {
                venta.MotivoNoAdmite = "La venta está anulada";
            }
            else if (venta.DiasRestantes < 0)
            {
                venta.MotivoNoAdmite = $"Pasaron más de {DiasPlazo} días desde la venta: ya no admite cambios";
            }
            venta.AdmiteCambio = venta.MotivoNoAdmite is null;

            await using (var comando = new NpgsqlCommand(
                @"SELECT d.item, d.idproducto, d.idmaterial, d.idtalla, d.descripcion, m.descripcion AS material,
                         t.descripcion AS talla, d.cantidad, d.precio_unitario, cat.descripcion AS categoria,
                         COALESCE((SELECT sum(c.cantidad) FROM venta_cambio c
                                    WHERE c.idventa = d.idventa AND c.item = d.item), 0) AS cambiada
                    FROM documento_venta_detalle d
                    LEFT JOIN categorias cat ON cat.idcategoria = d.idcategoria
                    LEFT JOIN materiales m ON m.idmaterial = d.idmaterial
                    LEFT JOIN tallas t ON t.idtalla = d.idtalla
                   WHERE d.idventa = @p_idventa
                   ORDER BY d.item", conexion))
            {
                comando.Parameters.Add("p_idventa", NpgsqlDbType.Bigint).Value = venta.IdVenta;
                await using var lector = await comando.ExecuteReaderAsync();
                while (await lector.ReadAsync())
                {
                    venta.Lineas.Add(new CambioLineaDto
                    {
                        Item = lector.GetInt16(lector.GetOrdinal("item")),
                        IdProducto = lector.GetString(lector.GetOrdinal("idproducto")).Trim(),
                        IdMaterial = lector.GetString(lector.GetOrdinal("idmaterial")).Trim(),
                        IdTalla = lector.GetString(lector.GetOrdinal("idtalla")).Trim(),
                        Descripcion = lector.GetString(lector.GetOrdinal("descripcion")).Trim(),
                        Categoria = Texto(lector, "categoria"),
                        Material = Texto(lector, "material"),
                        Talla = Texto(lector, "talla"),
                        Cantidad = lector.GetInt32(lector.GetOrdinal("cantidad")),
                        CantidadCambiada = (int)lector.GetInt64(lector.GetOrdinal("cambiada")),
                        PrecioUnitario = lector.GetDecimal(lector.GetOrdinal("precio_unitario"))
                    });
                }
            }

            return venta;
        }

        public async Task<CambioRegistradoDto> Registrar(long idVenta, int item, int cantidad, string idProducto,
            string idMaterial, string idTalla, decimal precioNuevo, string? codTipoPago, string motivo, string codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                @"SELECT * FROM fn_registrar_cambio(@p_idventa, @p_item, @p_cantidad, @p_idproducto, @p_idmaterial,
                                                    @p_idtalla, @p_precio_nuevo, @p_codtipopago, @p_motivo,
                                                    @p_codusuario, @p_fecha)", conexion);
            comando.Parameters.Add("p_idventa", NpgsqlDbType.Bigint).Value = idVenta;
            comando.Parameters.Add("p_item", NpgsqlDbType.Smallint).Value = (short)item;
            comando.Parameters.Add("p_cantidad", NpgsqlDbType.Integer).Value = cantidad;
            comando.Parameters.Add("p_idproducto", NpgsqlDbType.Varchar).Value = idProducto;
            comando.Parameters.Add("p_idmaterial", NpgsqlDbType.Varchar).Value = idMaterial;
            comando.Parameters.Add("p_idtalla", NpgsqlDbType.Varchar).Value = idTalla;
            comando.Parameters.Add("p_precio_nuevo", NpgsqlDbType.Numeric).Value = precioNuevo;
            comando.Parameters.Add("p_codtipopago", NpgsqlDbType.Varchar).Value = (object?)codTipoPago ?? DBNull.Value;
            comando.Parameters.Add("p_motivo", NpgsqlDbType.Varchar).Value = motivo;
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = codUsuario;
            comando.Parameters.Add("p_fecha", NpgsqlDbType.Timestamp).Value = Ahora();

            try
            {
                await using var lector = await comando.ExecuteReaderAsync();
                await lector.ReadAsync();

                var colCaja = lector.GetOrdinal("out_idcaja");
                return new CambioRegistradoDto
                {
                    IdCambio = lector.GetInt64(lector.GetOrdinal("out_idcambio")),
                    Diferencia = lector.GetDecimal(lector.GetOrdinal("out_diferencia")),
                    IdCaja = lector.IsDBNull(colCaja) ? null : lector.GetInt64(colCaja)
                };
            }
            catch (PostgresException ex) when (ex.SqlState == "U0016")
            {
                throw new CambioInvalidoException(ex.MessageText);
            }
        }

        public async Task<List<CambioComprobanteDto>> ListarComprobantes(DateTime desde, DateTime hasta)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT * FROM fn_ventas_listar_para_cambio(@p_desde, @p_hasta, @p_hoy)", conexion);
            comando.Parameters.Add("p_desde", NpgsqlDbType.Date).Value = DateOnly.FromDateTime(desde);
            comando.Parameters.Add("p_hasta", NpgsqlDbType.Date).Value = DateOnly.FromDateTime(hasta);
            comando.Parameters.Add("p_hoy", NpgsqlDbType.Date).Value = DateOnly.FromDateTime(Ahora());

            var lista = new List<CambioComprobanteDto>();
            try
            {
                await using var lector = await comando.ExecuteReaderAsync();
                while (await lector.ReadAsync())
                {
                    lista.Add(new CambioComprobanteDto
                    {
                        IdVenta = lector.GetInt64(lector.GetOrdinal("out_idventa")),
                        Codigo = lector.GetString(lector.GetOrdinal("out_codigo")).Trim(),
                        Serie = lector.GetString(lector.GetOrdinal("out_serie")).Trim(),
                        Numero = lector.GetInt32(lector.GetOrdinal("out_numero")),
                        FechaRegistro = lector.GetDateTime(lector.GetOrdinal("out_fecharegistro")),
                        ClienteNombre = lector.GetString(lector.GetOrdinal("out_cliente_nombre")).Trim(),
                        Total = lector.GetDecimal(lector.GetOrdinal("out_total")),
                        Estado = lector.GetString(lector.GetOrdinal("out_estado")).Trim(),
                        Cambios = lector.GetInt64(lector.GetOrdinal("out_cambios")),
                        DiasRestantes = lector.GetInt32(lector.GetOrdinal("out_dias_restantes")),
                        AdmiteCambio = lector.GetBoolean(lector.GetOrdinal("out_admite_cambio")),
                        MotivoNoAdmite = Texto(lector, "out_motivo_no_admite")
                    });
                }
            }
            catch (PostgresException ex) when (ex.SqlState == "U0016")
            {
                throw new CambioInvalidoException(ex.MessageText);
            }
            return lista;
        }

        public async Task<List<CambioListadoDto>> Listar(DateTime desde, DateTime hasta)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                @"SELECT c.idcambio, c.fecha, (v.serie || '-' || lpad(v.numero::text, 8, '0')) AS comprobante,
                         v.cliente_nombre,
                         dcat.descripcion AS dev_categoria, ecat.descripcion AS ent_categoria,
                         dd.descripcion AS dev_descripcion, dm.descripcion AS dev_material, dt.descripcion AS dev_talla,
                         pe.descripcion AS ent_descripcion, em.descripcion AS ent_material, et.descripcion AS ent_talla,
                         c.cantidad, c.dev_precio, c.ent_precio, c.diferencia, c.codtipopago, tp.descripcion AS medio,
                         c.idcaja, c.motivo, c.codusuario
                    FROM venta_cambio c
                    JOIN documento_venta_cabecera v ON v.idventa = c.idventa
                    JOIN documento_venta_detalle dd ON dd.idventa = c.idventa AND dd.item = c.item
                    JOIN productos pe ON pe.idproducto = c.ent_idproducto AND pe.idcategoria = c.ent_idcategoria
                                     AND pe.idmaterial = c.ent_idmaterial AND pe.idtalla = c.ent_idtalla
                    LEFT JOIN categorias dcat ON dcat.idcategoria = dd.idcategoria
                    LEFT JOIN categorias ecat ON ecat.idcategoria = c.ent_idcategoria
                    LEFT JOIN materiales dm ON dm.idmaterial = c.dev_idmaterial
                    LEFT JOIN tallas dt ON dt.idtalla = c.dev_idtalla
                    LEFT JOIN materiales em ON em.idmaterial = c.ent_idmaterial
                    LEFT JOIN tallas et ON et.idtalla = c.ent_idtalla
                    LEFT JOIN tipo_pago tp ON tp.codigo = c.codtipopago
                   WHERE c.fecha::date BETWEEN @p_desde AND @p_hasta
                   ORDER BY c.fecha DESC, c.idcambio DESC", conexion);
            comando.Parameters.Add("p_desde", NpgsqlDbType.Date).Value = DateOnly.FromDateTime(desde);
            comando.Parameters.Add("p_hasta", NpgsqlDbType.Date).Value = DateOnly.FromDateTime(hasta);

            var lista = new List<CambioListadoDto>();
            await using var lector = await comando.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                var colCaja = lector.GetOrdinal("idcaja");
                lista.Add(new CambioListadoDto
                {
                    IdCambio = lector.GetInt64(lector.GetOrdinal("idcambio")),
                    Fecha = lector.GetDateTime(lector.GetOrdinal("fecha")),
                    Comprobante = lector.GetString(lector.GetOrdinal("comprobante")).Trim(),
                    ClienteNombre = lector.GetString(lector.GetOrdinal("cliente_nombre")).Trim(),
                    DevCategoria = Texto(lector, "dev_categoria"),
                    EntCategoria = Texto(lector, "ent_categoria"),
                    DevDescripcion = lector.GetString(lector.GetOrdinal("dev_descripcion")).Trim(),
                    DevMaterial = Texto(lector, "dev_material"),
                    DevTalla = Texto(lector, "dev_talla"),
                    EntDescripcion = Texto(lector, "ent_descripcion") ?? string.Empty,
                    EntMaterial = Texto(lector, "ent_material"),
                    EntTalla = Texto(lector, "ent_talla"),
                    Cantidad = lector.GetInt32(lector.GetOrdinal("cantidad")),
                    DevPrecio = lector.GetDecimal(lector.GetOrdinal("dev_precio")),
                    EntPrecio = lector.GetDecimal(lector.GetOrdinal("ent_precio")),
                    Diferencia = lector.GetDecimal(lector.GetOrdinal("diferencia")),
                    CodTipoPago = Texto(lector, "codtipopago"),
                    MedioPago = Texto(lector, "medio"),
                    IdCaja = lector.IsDBNull(colCaja) ? null : lector.GetInt64(colCaja),
                    Motivo = lector.GetString(lector.GetOrdinal("motivo")).Trim(),
                    CodUsuario = lector.GetString(lector.GetOrdinal("codusuario")).Trim()
                });
            }
            return lista;
        }
    }
}
