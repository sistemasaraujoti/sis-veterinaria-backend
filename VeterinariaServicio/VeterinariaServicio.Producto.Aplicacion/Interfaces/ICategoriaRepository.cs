using System;
using System.Collections.Generic;
using System.Text;

using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Aplicacion.Interfaces
{
    public interface ICategoriaRepository
    {
        /// <summary>Todas las categorías; con soloHabilitadas = true, solo las habilitadas (para los combos).</summary>
        Task<List<Categoria>> Listar(bool soloHabilitadas = false);

        /// <summary>Registra una categoría con id generado por la base. Devuelve el id nuevo.</summary>
        Task<string> Registrar(string descripcion, string? codUsuario);

        /// <summary>Cambia el nombre. Devuelve 1 (ok) o 0 (no existe).</summary>
        Task<int> Actualizar(string idCategoria, string descripcion, string? codUsuario);

        /// <summary>Habilita ("1") o deshabilita ("0"). Devuelve 1 (ok), 0 (no existe), -1 (tiene productos), -2 (estado inválido).</summary>
        Task<int> CambiarEstado(string idCategoria, string estado, string? codUsuario);
    }
}
