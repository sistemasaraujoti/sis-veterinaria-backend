using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>
    /// Cierra la caja con el efectivo contado. La base calcula lo esperado y exige la observación si hay diferencia.
    /// </summary>
    public class CerrarCaja
    {
        public const int MaximaObservacion = 250;

        public class Ejecuta : IRequest<CajaCierreDto>
        {
            public long IdCaja { get; set; }
            public decimal EfectivoContado { get; set; }
            public string? Observacion { get; set; }
            public string? CodUsuario { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, CajaCierreDto>
        {
            private readonly ICajaRepository _repositorio;
            public Manejador(ICajaRepository repositorio) => _repositorio = repositorio;

            public Task<CajaCierreDto> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                if (r.IdCaja <= 0)
                {
                    throw new CajaInvalidaException("La caja no existe");
                }
                if (r.EfectivoContado < 0)
                {
                    throw new CajaInvalidaException("El efectivo contado no puede ser negativo");
                }

                var observacion = r.Observacion?.Trim();
                if (string.IsNullOrEmpty(observacion))
                {
                    observacion = null;
                }
                else if (observacion.Length > MaximaObservacion)
                {
                    throw new CajaInvalidaException($"La observación no puede pasar de {MaximaObservacion} caracteres");
                }

                var usuario = r.CodUsuario?.Trim() ?? string.Empty;
                if (usuario.Length == 0)
                {
                    throw new CajaInvalidaException("Falta el usuario que cierra la caja");
                }

                return _repositorio.Cerrar(r.IdCaja, decimal.Round(r.EfectivoContado, 2), observacion, usuario);
            }
        }
    }
}
