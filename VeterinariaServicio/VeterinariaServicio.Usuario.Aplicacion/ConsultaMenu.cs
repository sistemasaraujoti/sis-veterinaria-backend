using MediatR;
using VeterinariaServicio.Usuario.Aplicacion.Dtos;
using VeterinariaServicio.Usuario.Aplicacion.Interfaces;

namespace VeterinariaServicio.Usuario.Aplicacion
{
    public class ConsultaMenu
    {
        public class Ejecuta : IRequest<List<MenuDto>>
        {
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
                var menus = await _repositorio.Listar();

                return menus.Select(m => new MenuDto
                {
                    CodMenu = m.CodMenu,
                    NombreMenu = m.NombreMenu,
                    Nivel = m.Nivel
                }).ToList();
            }
        }
    }
}
