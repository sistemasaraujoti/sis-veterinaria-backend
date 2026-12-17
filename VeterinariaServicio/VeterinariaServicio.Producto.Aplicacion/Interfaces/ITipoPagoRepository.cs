using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Aplicacion.Interfaces
{
    public interface ITipoPagoRepository
    {
        /// <summary>Todos los tipos de pago; con soloHabilitados = true, solo los habilitados.</summary>
        Task<List<TipoPago>> Listar(bool soloHabilitados = false);
    }
}
