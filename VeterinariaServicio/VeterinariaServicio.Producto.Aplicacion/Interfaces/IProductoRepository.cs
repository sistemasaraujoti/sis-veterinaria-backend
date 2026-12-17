using System;
using System.Collections.Generic;
using System.Text;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Aplicacion.Interfaces
{
    public interface IProductoRepository
    {
        /// <summary>Inserta todas las filas en una sola transacción (todo o nada).</summary>
        Task Registrar(List<ProductoTalla> items);

        /// <summary>
        /// Actualiza la talla indicada (precios, stock, mínimo). Si descripcionCambio es true,
        /// la descripción se aplica a todas las tallas del código. Devuelve 0 si la fila no existe.
        /// </summary>
        Task<int> Actualizar(ProductoTalla item, bool descripcionCambio);

        /// <summary>
        /// Aumenta ("A") o disminuye ("D") el stock de una talla. Devuelve el nuevo stock (>= 0)
        /// o un código de error negativo de fn_ajustar_stock (-1 no existe, -2 stock insuficiente, -3 cantidad, -4 operación).
        /// </summary>
        Task<int> AjustarStock(string idProducto, string idMaterial, string idTalla, int cantidad, string operacion, string? codUsuario);

        /// <summary>
        /// Guarda o reemplaza la foto del producto. Devuelve 1 si salió bien; -1 si el producto no existe; -2 si la imagen está vacía.
        /// </summary>
        Task<int> GuardarFoto(string idProducto, byte[] foto, string tipoContenido, string? codUsuario);

        /// <summary>Foto del producto, o null si todavía no tiene.</summary>
        Task<ProductoFoto?> ObtenerFoto(string idProducto);

        /// <summary>Quita la foto del producto. Devuelve 1 (eliminada) o 0 (no tenía foto).</summary>
        Task<int> EliminarFoto(string idProducto);

        /// <summary>Listado de Entradas y Salidas: una fila por código con ingresos, salidas del rango y stock actual.</summary>
        Task<List<ResumenMovimiento>> ListarMovimientos(DateOnly desde, DateOnly hasta);

        /// <summary>Movimientos de stock de un producto (todas sus tallas) dentro del rango, del más antiguo al más reciente.</summary>
        Task<List<MovimientoDetalle>> ListarMovimientosProducto(string idProducto, DateOnly desde, DateOnly hasta, string? idMaterial = null);

        /// <summary>
        /// Código del producto que ya existe con la misma categoría, material, talla y descripción pero OTRO código,
        /// o null si no hay ninguno.
        /// </summary>
        Task<string?> BuscarDuplicado(string idProducto, string idCategoria, string idMaterial, string idTalla, string descripcion);

        Task<List<ProductoLista>> Listar();

        /// <summary>Una fila por código y material cuyo código empieza con el texto o cuya descripción, material o categoría lo contiene (máximo limite filas).</summary>
        Task<List<ProductoLista>> Buscar(string texto, int limite);

        Task<List<ProductoDetalle>> ListarDetalle(string idProducto);

        /// <summary>Tallas que tiene registradas el producto con su stock, ordenadas por idtalla.</summary>
        Task<List<TallaStock>> ListarTallas(string idProducto, string? idMaterial = null);
    }
}
