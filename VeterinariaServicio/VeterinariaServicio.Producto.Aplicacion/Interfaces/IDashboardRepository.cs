using VeterinariaServicio.Producto.Aplicacion.Dtos;

namespace VeterinariaServicio.Producto.Aplicacion.Interfaces
{
    public interface IDashboardRepository
    {
        /// <summary>
        /// Cifras y gráficos del Dashboard. codUsuario = null trae todo el negocio; con un DNI, solo sus ventas.
        /// periodoUsuario: M este mes, H hoy, A mes anterior. mesOffset: 0 este mes, -1 mes anterior (gráfico por día).
        /// </summary>
        Task<DashboardDto> Obtener(int? anio, string? codUsuario, string periodoUsuario, int mesOffset);

        /// <summary>Código de perfil del usuario (por DNI), o null si el usuario no existe o está deshabilitado.</summary>
        Task<string?> ObtenerPerfil(string codUsuario);
    }
}
