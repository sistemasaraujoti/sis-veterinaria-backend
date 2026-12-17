using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Aplicacion.Interfaces
{
    public interface IMaterialRepository
    {
        /// <summary>Todos los materiales; con soloHabilitados = true, solo los habilitados (combo de Registrar productos).</summary>
        Task<List<Material>> Listar(bool soloHabilitados = false);

        /// <summary>Registra un material con id generado por la base. Devuelve el id nuevo.</summary>
        Task<string> Registrar(string descripcion, string? codUsuario);

        /// <summary>Cambia el nombre. Devuelve 1 (ok) o 0 (no existe).</summary>
        Task<int> Actualizar(string idMaterial, string descripcion, string? codUsuario);

        /// <summary>Habilita ("1") o deshabilita ("0"). Devuelve 1 (ok), 0 (no existe), -1 (tiene productos), -2 (estado inválido).</summary>
        Task<int> CambiarEstado(string idMaterial, string estado, string? codUsuario);
    }
}
