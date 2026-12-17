using System;
using System.Collections.Generic;
using System.Text;

using Npgsql;
using VeterinariaServicio.Usuario.Aplicacion.Interfaces;
using UsuarioEntidad = VeterinariaServicio.Usuario.Dominio.Models.Usuario;

namespace VeterinariaServicio.Usuario.Infraestructura
{
    public class UsuarioRepository : IUsuarioRepository
    {
        private readonly ConexionFactory _conexionFactory;

        public UsuarioRepository(ConexionFactory conexionFactory)
        {
            _conexionFactory = conexionFactory;
        }

        private static string Texto(NpgsqlDataReader lector, string columna)
        {
            var ord = lector.GetOrdinal(columna);
            return lector.IsDBNull(ord) ? string.Empty : lector.GetString(ord);
        }

        public async Task<UsuarioEntidad?> ObtenerPorDni(string dni)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT * FROM fn_obtener_usuario_por_dni(@dni)", conexion);
            comando.Parameters.AddWithValue("dni", dni);

            await using var lector = await comando.ExecuteReaderAsync();
            if (!await lector.ReadAsync())
                return null;

            return new UsuarioEntidad
            {
                IdUsuario = lector.GetInt32(lector.GetOrdinal("idusuario")),
                Dni = lector.GetString(lector.GetOrdinal("dni")),
                NombreCompleto = lector.GetString(lector.GetOrdinal("nombrecompleto")),
                // Los usuarios creados desde Permisos pueden no tener materno ni genero (NULL).
                Paterno = Texto(lector, "paterno"),
                Materno = Texto(lector, "materno"),
                Nombre = Texto(lector, "nombre"),
                FechaCreacion = lector.GetDateTime(lector.GetOrdinal("fechacreacion")),
                Genero = Texto(lector, "genero"),
                Estado = lector.GetString(lector.GetOrdinal("estado")),
                Clave = lector.GetString(lector.GetOrdinal("clave")),
            };
        }
    }
}