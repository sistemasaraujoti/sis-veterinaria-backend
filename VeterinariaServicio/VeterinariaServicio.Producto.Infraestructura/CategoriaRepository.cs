using System;
using System.Collections.Generic;
using System.Text;
using Npgsql;
using NpgsqlTypes;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Infraestructura
{
    public class CategoriaRepository : ICategoriaRepository
    {
        private readonly ConexionFactory _conexionFactory;

        public CategoriaRepository(ConexionFactory conexionFactory)
        {
            _conexionFactory = conexionFactory;
        }

        public async Task<List<Categoria>> Listar(bool soloHabilitadas = false)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT * FROM sp_categoria_lista(@p_solo_habilitadas)", conexion);
            comando.Parameters.Add("p_solo_habilitadas", NpgsqlDbType.Boolean).Value = soloHabilitadas;

            await using var lector = await comando.ExecuteReaderAsync();

            var ordIdCategoria = lector.GetOrdinal("idcategoria");
            var ordDescripcion = lector.GetOrdinal("descripcion");
            var ordEstado = lector.GetOrdinal("estado");

            var categorias = new List<Categoria>();
            while (await lector.ReadAsync())
            {
                categorias.Add(new Categoria
                {
                    IdCategoria = lector.GetString(ordIdCategoria).Trim(),
                    Descripcion = lector.IsDBNull(ordDescripcion) ? null : lector.GetString(ordDescripcion),
                    Estado = lector.GetString(ordEstado).Trim(),
                });
            }

            return categorias;
        }

        // Misma regla de hora que en Producto (UTC-5, Kind = Unspecified).
        private static DateTime Ahora() =>
            DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-5), DateTimeKind.Unspecified);

        public async Task<string> Registrar(string descripcion, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT fn_insertar_categoria(@p_descripcion, @p_fecharegistro, @p_codusuario)", conexion);
            comando.Parameters.Add("p_descripcion", NpgsqlDbType.Varchar).Value = descripcion;
            comando.Parameters.Add("p_fecharegistro", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = (object?)codUsuario ?? DBNull.Value;

            try
            {
                var id = await comando.ExecuteScalarAsync();
                return Convert.ToString(id)!.Trim();
            }
            catch (PostgresException ex) when (ex.SqlState == "U0002")
            {
                throw new CategoriaDuplicadaException(ex.MessageText);
            }
            catch (PostgresException ex) when (ex.SqlState == "U0003")
            {
                throw new CategoriaLimiteException(ex.MessageText);
            }
        }

        public async Task<int> Actualizar(string idCategoria, string descripcion, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT fn_actualizar_categoria(@p_idcategoria, @p_descripcion, @p_fechamodificacion, @p_codusuario)", conexion);
            comando.Parameters.Add("p_idcategoria", NpgsqlDbType.Char).Value = idCategoria;
            comando.Parameters.Add("p_descripcion", NpgsqlDbType.Varchar).Value = descripcion;
            comando.Parameters.Add("p_fechamodificacion", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = (object?)codUsuario ?? DBNull.Value;

            try
            {
                return Convert.ToInt32(await comando.ExecuteScalarAsync());
            }
            catch (PostgresException ex) when (ex.SqlState == "U0002")
            {
                throw new CategoriaDuplicadaException(ex.MessageText);
            }
        }

        public async Task<int> CambiarEstado(string idCategoria, string estado, string? codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT fn_cambiar_estado_categoria(@p_idcategoria, @p_estado, @p_fechamodificacion, @p_codusuario)", conexion);
            comando.Parameters.Add("p_idcategoria", NpgsqlDbType.Char).Value = idCategoria;
            comando.Parameters.Add("p_estado", NpgsqlDbType.Char).Value = estado;
            comando.Parameters.Add("p_fechamodificacion", NpgsqlDbType.Timestamp).Value = Ahora();
            comando.Parameters.Add("p_codusuario", NpgsqlDbType.Varchar).Value = (object?)codUsuario ?? DBNull.Value;

            return Convert.ToInt32(await comando.ExecuteScalarAsync());
        }
    }
}
