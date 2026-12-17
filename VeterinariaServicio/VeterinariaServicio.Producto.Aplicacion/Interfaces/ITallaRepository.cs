using System;
using System.Collections.Generic;
using System.Text;

using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Aplicacion.Interfaces
{
    public interface ITallaRepository
    {
        Task<List<Talla>> Listar();
    }
}
