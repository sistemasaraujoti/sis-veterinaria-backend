using System;
using System.Collections.Generic;
using System.Text;
using UsuarioEntidad = VeterinariaServicio.Usuario.Dominio.Models.Usuario;

namespace VeterinariaServicio.Usuario.Aplicacion.Interfaces
{
    public interface IUsuarioRepository
    {
        Task<UsuarioEntidad?> ObtenerPorDni(string dni);
    }
}
