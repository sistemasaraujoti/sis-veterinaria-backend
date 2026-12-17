using System;
using System.Collections.Generic;
using System.Text;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class ProductoDuplicadoException : Exception
    {
        /// <summary>Con el mensaje que arma la base de datos (p. ej. "Ya existe este producto con el código X").</summary>
        public ProductoDuplicadoException(string mensaje) : base(mensaje)
        {
        }

        public ProductoDuplicadoException()
            : base("Ya existe un producto con ese código, categoría, material y talla")
        {
        }
    }
}
