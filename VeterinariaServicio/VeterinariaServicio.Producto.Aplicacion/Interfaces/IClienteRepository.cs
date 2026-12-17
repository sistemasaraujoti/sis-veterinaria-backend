using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Aplicacion.Interfaces
{
    public interface IClienteRepository
    {
        /// <summary>Todos los clientes; con soloHabilitados = true, solo los habilitados.</summary>
        Task<List<Cliente>> Listar(bool soloHabilitados = false);

        /// <summary>Clientes habilitados cuyo documento empieza con el texto o cuyo nombre lo contiene (máximo limite filas).</summary>
        Task<List<Cliente>> Buscar(string texto, int limite);

        /// <summary>Búsqueda exacta por tipo y número de documento (caja). Null si no existe.</summary>
        Task<Cliente?> BuscarPorDocumento(string tipoDocumento, string numeroDocumento);

        /// <summary>Registra un cliente. Devuelve el idcliente nuevo. Lanza ClienteInvalidoException (U0006) o ClienteDuplicadoException (U0007).</summary>
        Task<long> Registrar(Cliente cliente, string? codUsuario);

        /// <summary>Edita nombre y datos de contacto. Devuelve 1 (ok), 0 (no existe) o -1 (cliente genérico).</summary>
        Task<int> Actualizar(Cliente cliente, string? codUsuario);

        /// <summary>Habilita ("1") o deshabilita ("0"). Devuelve 1 (ok), 0 (no existe), -2 (estado inválido) o -3 (cliente genérico).</summary>
        Task<int> CambiarEstado(long idCliente, string estado, string? codUsuario);
    }
}
