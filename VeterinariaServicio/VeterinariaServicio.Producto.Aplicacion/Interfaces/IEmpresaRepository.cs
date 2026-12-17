using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Aplicacion.Interfaces
{
    public interface IEmpresaRepository
    {
        /// <summary>Datos de la empresa (sin el logo). Null si todavía no se guardaron.</summary>
        Task<Empresa?> Obtener();

        /// <summary>Crea la fila la primera vez y la actualiza después (no toca el logo). Lanza EmpresaInvalidaException (U0010).</summary>
        Task Guardar(Empresa empresa, string? codUsuario);

        /// <summary>Guarda o reemplaza el logo. Devuelve 1 (ok) o 0 (todavía no se guardaron los datos de la empresa). Lanza EmpresaInvalidaException (U0010).</summary>
        Task<int> GuardarLogo(byte[] logo, string tipoContenido, string? codUsuario);

        /// <summary>Quita el logo. Devuelve 1 (quitado) o 0 (no tenía).</summary>
        Task<int> EliminarLogo(string? codUsuario);

        /// <summary>El logo y su tipo. Null si no tiene.</summary>
        Task<LogoEmpresa?> ObtenerLogo();
    }
}
