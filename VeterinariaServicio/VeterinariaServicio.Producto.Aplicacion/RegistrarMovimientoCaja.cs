using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Ingreso o egreso manual (dinero que no es una venta) en la caja abierta.</summary>
    public class RegistrarMovimientoCaja
    {
        public const int MaximoConcepto = 150;

        /// <summary>Medio por defecto: efectivo (tipo_pago '01').</summary>
        public const string MedioEfectivo = "01";

        /// <summary>Vacío = efectivo; si no, debe ser un código de 2 caracteres (la base valida que exista y esté habilitado).</summary>
        public static string NormalizarMedio(string? codTipoPago)
        {
            var medio = codTipoPago?.Trim() ?? string.Empty;
            if (medio.Length == 0)
            {
                return MedioEfectivo;
            }
            if (medio.Length != 2)
            {
                throw new CajaInvalidaException("El medio de pago no es válido");
            }
            return medio.ToUpperInvariant();
        }

        public class Ejecuta : IRequest<CajaMovimientoRegistradoDto>
        {
            /// <summary>I ingreso, E egreso.</summary>
            public string? Tipo { get; set; }
            public decimal Monto { get; set; }
            public string? Concepto { get; set; }
            public string? CodUsuario { get; set; }
            /// <summary>Medio de pago (01 efectivo, 02 yape, ...). Vacío = efectivo. Solo el efectivo afecta el efectivo esperado.</summary>
            public string? CodTipoPago { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, CajaMovimientoRegistradoDto>
        {
            private readonly ICajaRepository _repositorio;
            public Manejador(ICajaRepository repositorio) => _repositorio = repositorio;

            public async Task<CajaMovimientoRegistradoDto> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                var tipo = r.Tipo?.Trim().ToUpperInvariant() ?? string.Empty;
                if (tipo != "I" && tipo != "E")
                {
                    throw new CajaInvalidaException("El tipo debe ser I (ingreso) o E (egreso)");
                }

                var monto = decimal.Round(r.Monto, 2);
                if (monto <= 0)
                {
                    throw new CajaInvalidaException("El monto debe ser mayor a cero");
                }

                var concepto = r.Concepto?.Trim() ?? string.Empty;
                if (concepto.Length == 0)
                {
                    throw new CajaInvalidaException("Falta el concepto");
                }
                if (concepto.Length > MaximoConcepto)
                {
                    throw new CajaInvalidaException($"El concepto no puede pasar de {MaximoConcepto} caracteres");
                }

                var usuario = r.CodUsuario?.Trim() ?? string.Empty;
                if (usuario.Length == 0)
                {
                    throw new CajaInvalidaException("Falta el usuario");
                }

                var medio = NormalizarMedio(r.CodTipoPago);

                var id = await _repositorio.RegistrarMovimiento(tipo, monto, concepto, usuario, medio);
                return new CajaMovimientoRegistradoDto { IdMovimiento = id };
            }
        }
    }
}
