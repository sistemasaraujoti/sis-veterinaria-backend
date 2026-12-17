using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Guarda (o reemplaza) el logo de la empresa.</summary>
    public class GuardarLogoEmpresa
    {
        public class Ejecuta : IRequest<Unit>
        {
            public string? CodUsuario { get; set; }
            public byte[] Logo { get; set; } = Array.Empty<byte>();
            public string TipoContenido { get; set; } = string.Empty;
        }

        public class Manejador : IRequestHandler<Ejecuta, Unit>
        {
            private readonly IEmpresaRepository _repositorio;
            public Manejador(IEmpresaRepository repositorio) => _repositorio = repositorio;

            public async Task<Unit> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                // fn_guardar_logo_empresa: 1 = ok; 0 = todavía no se guardaron los datos de la empresa
                var resultado = await _repositorio.GuardarLogo(request.Logo, request.TipoContenido, request.CodUsuario);
                if (resultado == 0)
                {
                    throw new EmpresaNoConfiguradaException();
                }
                return Unit.Value;
            }
        }
    }

    /// <summary>Quita el logo de la empresa.</summary>
    public class EliminarLogoEmpresa
    {
        public class Ejecuta : IRequest<Unit>
        {
            public string? CodUsuario { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, Unit>
        {
            private readonly IEmpresaRepository _repositorio;
            public Manejador(IEmpresaRepository repositorio) => _repositorio = repositorio;

            public async Task<Unit> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                // fn_eliminar_logo_empresa: 1 = quitado; 0 = no tenía logo
                var resultado = await _repositorio.EliminarLogo(request.CodUsuario);
                if (resultado == 0)
                {
                    throw new EmpresaNoConfiguradaException();
                }
                return Unit.Value;
            }
        }
    }
}
