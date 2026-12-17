 using System;
using System.Collections.Generic;
using System.Text;
using Npgsql;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Infraestructura
{
    public class TallaRepository : ITallaRepository
    {
        private readonly ConexionFactory _conexionFactory;

        public TallaRepository(ConexionFactory conexionFactory)
        {
            _conexionFactory = conexionFactory;
        }

        public async Task<List<Talla>> Listar()
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT * FROM sp_tallas_lista()", conexion);

            await using var lector = await comando.ExecuteReaderAsync();

            var ordIdTalla = lector.GetOrdinal("idtalla");
            var ordDescripcion = lector.GetOrdinal("descripcion");

            var tallas = new List<Talla>();
            while (await lector.ReadAsync())
            {
                tallas.Add(new Talla
                {
                    IdTalla = lector.GetString(ordIdTalla),
                    Descripcion = lector.IsDBNull(ordDescripcion) ? null : lector.GetString(ordDescripcion),
                });
            }

            return tallas;
        }
    }
}
