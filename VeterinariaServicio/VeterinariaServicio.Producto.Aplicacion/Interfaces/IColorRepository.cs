using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Aplicacion.Interfaces
{
    public interface IColorRepository
    {
        /// <summary>Todos los colores; con soloHabilitados = true, solo los habilitados.</summary>
        Task<List<Color>> Listar(bool soloHabilitados = false);

        /// <summary>Nombre de otro color que ya tiene ese hex, o null. Solo sirve para avisar.</summary>
        Task<string?> BuscarPorHex(string hex, string? excluirId = null);

        /// <summary>Registra un color con id generado por la base. Devuelve el id nuevo.</summary>
        Task<string> Registrar(string descripcion, string hex, string familia, string? codUsuario);

        /// <summary>Cambia nombre, hex y familia. Devuelve 1 (ok) o 0 (no existe).</summary>
        Task<int> Actualizar(string idColor, string descripcion, string hex, string familia, string? codUsuario);

        /// <summary>Habilita ("1") o deshabilita ("0"). Devuelve 1 (ok), 0 (no existe), -2 (estado inválido).</summary>
        Task<int> CambiarEstado(string idColor, string estado, string? codUsuario);
    }
}
