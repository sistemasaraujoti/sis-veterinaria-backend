using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinariaServicio.Usuario.Aplicacion
{
    public class CredencialesInvalidasException : Exception
    {
        public CredencialesInvalidasException() : base("Credenciales inválidas")
        {
        }
    }
}
