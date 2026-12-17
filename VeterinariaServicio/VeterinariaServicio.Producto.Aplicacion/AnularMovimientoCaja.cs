using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Anula un ingreso/egreso; la base solo lo permite mientras su caja sigue abierta.</summary>
    public class AnularMovimientoCaja
    {
        public const int MaximoMotivo = 250;

        public class Ejecuta : IRequest<Unit>
        {
            public long IdMovimiento { get; set; }
            public string? Motivo { get; set; }
            public string? CodUsuario { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, Unit>
        {
            private readonly ICajaRepository _repositorio;
            public Manejador(ICajaRepository repositorio) => _repositorio = repositorio;

            public async Task<Unit> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                var motivo = r.Motivo?.Trim() ?? string.Empty;
                if (motivo.Length == 0)
                {
                    throw new CajaInvalidaException("Falta el motivo de la anulación");
                }
                if (motivo.Length > MaximoMotivo)
                {
                    throw new CajaInvalidaException($"El motivo no puede pasar de {MaximoMotivo} caracteres");
                }

                var usuario = r.CodUsuario?.Trim() ?? string.Empty;
                if (usuario.Length == 0)
                {
                    throw new CajaInvalidaException("Falta el usuario");
                }
                if (r.IdMovimiento <= 0)
                {
                    throw new CajaInvalidaException("El movimiento no existe");
                }

                await _repositorio.AnularMovimiento(r.IdMovimiento, motivo, usuario);
                return Unit.Value;
            }
        }
    }
}
