using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>
    /// Corrige el medio de pago de un ingreso/egreso vigente; la base solo lo permite mientras su caja
    /// sigue abierta y guarda quién lo cambió, cuándo y el medio original.
    /// </summary>
    public class CambiarMedioMovimientoCaja
    {
        public class Ejecuta : IRequest<Unit>
        {
            public long IdMovimiento { get; set; }
            public string? CodTipoPago { get; set; }
            public string? CodUsuario { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, Unit>
        {
            private readonly ICajaRepository _repositorio;
            public Manejador(ICajaRepository repositorio) => _repositorio = repositorio;

            public async Task<Unit> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                if (r.IdMovimiento <= 0)
                {
                    throw new CajaInvalidaException("El movimiento no existe");
                }

                // Aquí el medio es obligatorio (no se asume efectivo al corregir).
                if (string.IsNullOrWhiteSpace(r.CodTipoPago))
                {
                    throw new CajaInvalidaException("Falta el medio de pago");
                }
                var medio = RegistrarMovimientoCaja.NormalizarMedio(r.CodTipoPago);

                var usuario = r.CodUsuario?.Trim() ?? string.Empty;
                if (usuario.Length == 0)
                {
                    throw new CajaInvalidaException("Falta el usuario");
                }

                await _repositorio.CambiarMedioMovimiento(r.IdMovimiento, medio, usuario);
                return Unit.Value;
            }
        }
    }
}
