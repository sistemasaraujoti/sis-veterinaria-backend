using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Aplicacion.Interfaces
{
    public interface IComprobanteRepository
    {
        /// <summary>Todos los tipos de comprobante; con soloHabilitados = true, solo los habilitados.</summary>
        Task<List<Comprobante>> Listar(bool soloHabilitados = false);

        /// <summary>Registra un tipo de comprobante. Devuelve el código. Lanza ComprobanteInvalidoException (U0011) o ComprobanteDuplicadoException (U0012).</summary>
        Task<string> Registrar(Comprobante comprobante, string? codUsuario);

        /// <summary>Edita descripción, prefijo y marcas (no el código). Devuelve 1 (ok) o 0 (no existe).</summary>
        Task<int> Actualizar(Comprobante comprobante, string? codUsuario);

        /// <summary>Habilita ("1") o deshabilita ("0"). Devuelve 1 (ok), 0 (no existe) o -2 (estado inválido).</summary>
        Task<int> CambiarEstado(string codigo, string estado, string? codUsuario);
    }
}
