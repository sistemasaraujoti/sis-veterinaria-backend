using Npgsql;
using VeterinariaServicio.Usuario.Aplicacion.Interfaces;
using VeterinariaServicio.Usuario.Dominio.Models;

namespace VeterinariaServicio.Usuario.Infraestructura
{
    public class MenuRepository : IMenuRepository
    {
        private readonly ConexionFactory _conexionFactory;

        public MenuRepository(ConexionFactory conexionFactory)
        {
            _conexionFactory = conexionFactory;
        }

        public async Task<List<Menu>> Listar()
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT * FROM sp_menu_lista()", conexion);

            await using var lector = await comando.ExecuteReaderAsync();

            var ordCodMenu = lector.GetOrdinal("codmenu");
            var ordNombreMenu = lector.GetOrdinal("nombremenu");
            var ordNivel = lector.GetOrdinal("nivel");

            var menus = new List<Menu>();
            while (await lector.ReadAsync())
            {
                menus.Add(new Menu
                {
                    CodMenu = lector.GetString(ordCodMenu),
                    NombreMenu = lector.IsDBNull(ordNombreMenu) ? null : lector.GetString(ordNombreMenu),
                    Nivel = lector.IsDBNull(ordNivel) ? null : lector.GetString(ordNivel),
                });
            }

            return menus;
        }

        public async Task<List<Menu>> ListarPorUsuario(string codUsuario)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand(
                "SELECT * FROM sp_menu_lista_hijos(@codusuario)", conexion);
            comando.Parameters.AddWithValue("codusuario", codUsuario);

            await using var lector = await comando.ExecuteReaderAsync();

            var ordCodMenu = lector.GetOrdinal("codmenu");
            var ordNombreMenu = lector.GetOrdinal("nombremenu");
            var ordNivel = lector.GetOrdinal("nivel");
            var ordUrl = lector.GetOrdinal("url");

            var menus = new List<Menu>();
            while (await lector.ReadAsync())
            {
                menus.Add(new Menu
                {
                    CodMenu = lector.GetString(ordCodMenu),
                    NombreMenu = lector.IsDBNull(ordNombreMenu) ? null : lector.GetString(ordNombreMenu),
                    Nivel = lector.IsDBNull(ordNivel) ? null : lector.GetString(ordNivel),
                    Url = lector.IsDBNull(ordUrl) ? null : lector.GetString(ordUrl),
                });
            }

            return menus;
        }
    }
}
