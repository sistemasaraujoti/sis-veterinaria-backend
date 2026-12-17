using MediatR;
using System;
using System.Collections.Generic;
using System.Text;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Aplicacion
{
    public class ConsultaTalla
    {
        public class Ejecuta : IRequest<List<TallaDto>>
        {
        }

        public class Manejador : IRequestHandler<Ejecuta, List<TallaDto>>
        {
            private readonly ITallaRepository _repositorio;

            public Manejador(ITallaRepository repositorio)
            {
                _repositorio = repositorio;
            }

            public async Task<List<TallaDto>> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var tallas = await _repositorio.Listar();

                return tallas.Select(t => new TallaDto
                {
                    IdTalla = t.IdTalla,
                    Descripcion = t.Descripcion
                }).ToList();
            }
        }
    }
}
