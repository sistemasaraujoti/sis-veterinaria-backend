using MediatR;
using System;
using System.Collections.Generic;
using System.Text;
using VeterinariaServicio.Usuario.Aplicacion.Dtos;
using VeterinariaServicio.Usuario.Aplicacion.Interfaces;

namespace VeterinariaServicio.Usuario.Aplicacion
{
    public class ConsultaMenuUsuario
    {
        public class Ejecuta : IRequest<List<MenuDto>>
        {
            public string CodUsuario { get; set; } = string.Empty;
        }

        public class Manejador : IRequestHandler<Ejecuta, List<MenuDto>>
        {
            private readonly IMenuRepository _repositorio;
            public Manejador(IMenuRepository repositorio)
            {
                _repositorio = repositorio;
            }

            public async Task<List<MenuDto>> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var menus = await _repositorio.ListarPorUsuario(request.CodUsuario);

                return menus.Select(m => new MenuDto
                {
                    CodMenu = m.CodMenu,
                    NombreMenu = m.NombreMenu,
                    Nivel = m.Nivel,
                    Url = m.Url
                }).ToList();
            }
        }
    }
}
