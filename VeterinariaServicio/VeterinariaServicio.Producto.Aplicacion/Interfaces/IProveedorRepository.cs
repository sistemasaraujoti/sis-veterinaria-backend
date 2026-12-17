using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Aplicacion.Interfaces
{
    public interface IProveedorRepository
    {
        /// <summary>Todos los proveedores; con soloHabilitados = true, solo los habilitados.</summary>
        Task<List<Proveedor>> Listar(bool soloHabilitados = false);

        /// <summary>Búsqueda exacta por RUC (compras). Null si no existe.</summary>
        Task<Proveedor?> BuscarPorRuc(string ruc);

        /// <summary>Registra un proveedor. Devuelve el codproveedor nuevo. Lanza ProveedorInvalidoException (U0008) o ProveedorDuplicadoException (U0009).</summary>
        Task<string> Registrar(Proveedor proveedor, string? codUsuario);

        /// <summary>Edita razón social y datos de contacto. Devuelve 1 (ok), 0 (no existe) o -1 (proveedor genérico).</summary>
        Task<int> Actualizar(Proveedor proveedor, string? codUsuario);

        /// <summary>Habilita ("1") o deshabilita ("0"). Devuelve 1 (ok), 0 (no existe), -2 (estado inválido) o -3 (proveedor genérico).</summary>
        Task<int> CambiarEstado(string codProveedor, string estado, string? codUsuario);
    }
}
