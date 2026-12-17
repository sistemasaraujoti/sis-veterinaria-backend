using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Aplicacion.Interfaces
{
    /// <remarks>
    /// No expone fn_siguiente_correlativo a propósito: el número debe pedirse dentro de la
    /// transacción que guarda la venta (para no duplicar ni dejar saltos), así que lo llamará
    /// el repositorio de ventas cuando exista.
    /// </remarks>
    public interface IComprobanteSerieRepository
    {
        /// <summary>Series de un tipo (codigo) o de todos (null); con soloHabilitadas = true, solo las habilitadas.</summary>
        Task<List<ComprobanteSerie>> Listar(string? codigo = null, bool soloHabilitadas = false);

        /// <summary>Crea una serie. correlativoInicial = último número ya usado (0 si es nueva). Devuelve la serie. Lanza ComprobanteSerieInvalidaException (U0013).</summary>
        Task<string> Registrar(string codigo, string serie, int correlativoInicial, string? codUsuario);

        /// <summary>Cambia el nombre de la serie y/o el último correlativo usado (el "siguiente" se recalcula solo). Devuelve 1 (ok) o 0 (no existe). Lanza ComprobanteSerieInvalidaException (U0013).</summary>
        Task<int> Actualizar(string codigo, string serieActual, string serieNueva, int correlativo, string? codUsuario);

        /// <summary>Habilita ("1") o deshabilita ("0"). Devuelve 1 (ok), 0 (no existe) o -2 (estado inválido).</summary>
        Task<int> CambiarEstado(string codigo, string serie, string estado, string? codUsuario);
    }
}
