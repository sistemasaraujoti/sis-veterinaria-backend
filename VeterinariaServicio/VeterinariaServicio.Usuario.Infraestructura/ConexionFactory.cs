using System;
using System.Collections.Generic;
using System.Text;

using Npgsql;

namespace VeterinariaServicio.Usuario.Infraestructura
{
    public class ConexionFactory
    {
        private readonly string _cadenaConexion;

        public ConexionFactory(string cadenaConexion)
        {
            _cadenaConexion = cadenaConexion;
        }

        public NpgsqlConnection Crear() => new NpgsqlConnection(_cadenaConexion);
    }
}
