using VeterinariaServicio.Usuario.Dominio.Models;

namespace VeterinariaServicio.Usuario.Aplicacion.Interfaces
{
    public interface IMenuRepository
    {
        Task<List<Menu>> Listar();
        Task<List<Menu>> ListarPorUsuario(string codUsuario);
    }
}
