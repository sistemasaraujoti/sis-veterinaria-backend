using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Datos de la empresa; devuelve null si todavía no se guardaron.</summary>
    public class ConsultaEmpresa
    {
        public class Ejecuta : IRequest<EmpresaDto?>
        {
        }

        public class Manejador : IRequestHandler<Ejecuta, EmpresaDto?>
        {
            private readonly IEmpresaRepository _repositorio;
            public Manejador(IEmpresaRepository repositorio) => _repositorio = repositorio;

            public async Task<EmpresaDto?> Handle(Ejecuta request, CancellationToken cancellationToken)
            {
                var e = await _repositorio.Obtener();
                if (e is null) return null;

                return new EmpresaDto
                {
                    RazonSocial = e.RazonSocial,
                    NombreComercial = e.NombreComercial,
                    Ruc = e.Ruc,
                    Direccion = e.Direccion,
                    Ubigeo = e.Ubigeo,
                    Departamento = e.Departamento,
                    Provincia = e.Provincia,
                    Distrito = e.Distrito,
                    Telefono = e.Telefono,
                    Correo = e.Correo,
                    Moneda = e.Moneda,
                    CodMoneda = e.CodMoneda,
                    Igv = e.Igv,
                    TieneLogo = e.TieneLogo,
                    Regimen = e.Regimen
                };
            }
        }
    }

    /// <summary>Logo de la empresa; devuelve null si no tiene.</summary>
    public class ConsultaLogoEmpresa
    {
        public class Ejecuta : IRequest<LogoEmpresa?>
        {
        }

        public class Manejador : IRequestHandler<Ejecuta, LogoEmpresa?>
        {
            private readonly IEmpresaRepository _repositorio;
            public Manejador(IEmpresaRepository repositorio) => _repositorio = repositorio;

            public Task<LogoEmpresa?> Handle(Ejecuta request, CancellationToken cancellationToken) =>
                _repositorio.ObtenerLogo();
        }
    }
}
