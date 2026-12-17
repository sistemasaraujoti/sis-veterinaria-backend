using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Dominio.Models;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Guarda los datos de la empresa (los crea la primera vez y los actualiza después). No toca el logo.</summary>
    public class GuardarEmpresa
    {
        public class Ejecuta : IRequest<Unit>
        {
            public string? CodUsuario { get; set; }
            public string? RazonSocial { get; set; }
            public string? NombreComercial { get; set; }
            public string? Ruc { get; set; }
            public string? Direccion { get; set; }
            public string? Ubigeo { get; set; }
            public string? Departamento { get; set; }
            public string? Provincia { get; set; }
            public string? Distrito { get; set; }
            public string? Telefono { get; set; }
            public string? Correo { get; set; }
            public string? Moneda { get; set; }
            public string? CodMoneda { get; set; }
            public decimal Igv { get; set; }
            /// <summary>R, E, M o G. Si no llega, la base conserva el régimen que ya tenía.</summary>
            public string? Regimen { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, Unit>
        {
            private readonly IEmpresaRepository _repositorio;
            public Manejador(IEmpresaRepository repositorio) => _repositorio = repositorio;

            public async Task<Unit> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                await _repositorio.Guardar(new Empresa
                {
                    RazonSocial = r.RazonSocial ?? string.Empty,
                    NombreComercial = r.NombreComercial,
                    Ruc = r.Ruc ?? string.Empty,
                    Direccion = r.Direccion ?? string.Empty,
                    Ubigeo = r.Ubigeo,
                    Departamento = r.Departamento,
                    Provincia = r.Provincia,
                    Distrito = r.Distrito,
                    Telefono = r.Telefono,
                    Correo = r.Correo ?? string.Empty,
                    Moneda = r.Moneda ?? string.Empty,
                    CodMoneda = r.CodMoneda ?? string.Empty,
                    Igv = r.Igv,
                    Regimen = r.Regimen ?? string.Empty
                }, r.CodUsuario);

                return Unit.Value;
            }
        }
    }
}
