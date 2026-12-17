using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Abre la caja con el sencillo inicial. La base impide tener dos cajas abiertas.</summary>
    public class AbrirCaja
    {
        public class Ejecuta : IRequest<CajaAbiertaDto>
        {
            public decimal MontoInicial { get; set; }
            public string? CodUsuario { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, CajaAbiertaDto>
        {
            private readonly ICajaRepository _repositorio;
            public Manejador(ICajaRepository repositorio) => _repositorio = repositorio;

            public async Task<CajaAbiertaDto> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                if (r.MontoInicial < 0)
                {
                    throw new CajaInvalidaException("El monto inicial no puede ser negativo");
                }

                var usuario = r.CodUsuario?.Trim() ?? string.Empty;
                if (usuario.Length == 0)
                {
                    throw new CajaInvalidaException("Falta el usuario que abre la caja");
                }

                var idCaja = await _repositorio.Abrir(decimal.Round(r.MontoInicial, 2), usuario);
                return new CajaAbiertaDto { IdCaja = idCaja };
            }
        }
    }
}
