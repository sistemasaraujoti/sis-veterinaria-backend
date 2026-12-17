using Npgsql;
using NpgsqlTypes;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Infraestructura
{
    public class TipoPagoRepository : ITipoPagoRepository
    {
        private readonly ConexionFactory _conexionFactory;

        public TipoPagoRepository(ConexionFactory conexionFactory)
        {
            _conexionFactory = conexionFactory;
        }

        public async Task<List<TipoPago>> Listar(bool soloHabilitados = false)
        {
            await using var conexion = _conexionFactory.Crear();
            await conexion.OpenAsync();

            await using var comando = new NpgsqlCommand("SELECT * FROM sp_tipos_pago_lista(@p_solo_habilitados)", conexion);
            comando.Parameters.Add("p_solo_habilitados", NpgsqlDbType.Boolean).Value = soloHabilitados;

            await using var lector = await comando.ExecuteReaderAsync();

            string Texto(string columna) => lector.GetString(lector.GetOrdinal(columna)).Trim();

            var tipos = new List<TipoPago>();
            while (await lector.ReadAsync())
            {
                tipos.Add(new TipoPago
                {
                    Codigo = Texto("codigo"),
                    Descripcion = Texto("descripcion"),
                    Estado = Texto("estado")
                });
            }

            return tipos;
        }
    }
}
