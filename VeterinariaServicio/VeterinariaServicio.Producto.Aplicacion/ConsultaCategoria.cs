using MediatR;
using System;
using System.Collections.Generic;
using System.Text;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class ConsultaCategoria
    {
        public class Ejecuta : IRequest<List<CategoriaDto>>
        {
            /// <summary>true = solo las habilitadas (combos de productos); false = todas (página de Categorías).</summary>
            public bool SoloHabilitadas { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, List<CategoriaDto>>
        {
            private readonly ICategoriaRepository _repositorio;

            public Manejador(ICategoriaRepository repositorio)
            {
                _repositorio = repositorio;
            }

            public async Task<List<CategoriaDto>> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var categorias = await _repositorio.Listar(request.SoloHabilitadas);

                return categorias.Select(c => new CategoriaDto
                {
                    IdCategoria = c.IdCategoria,
                    Descripcion = c.Descripcion,
                    Estado = c.Estado
                }).ToList();
            }
        }
    }
}