using System.Text;
using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>
    /// Fase 3.1 (ambiente BETA): da de baja ante SUNAT una boleta ya aceptada. Envía un Resumen Diario con esa boleta
    /// como anulada (ConditionCode 3). La venta sigue vigente hasta que SUNAT acepte la baja: eso ocurre al consultar
    /// el ticket (<see cref="ConsultarResumenSunat"/>), que entonces la anula y devuelve el stock.
    /// </summary>
    public class DarBajaBoletaSunat
    {
        public const int MaximoMotivo = 250;

        public class Ejecuta : IRequest<ResumenSunatDto>
        {
            public long IdVenta { get; set; }
            public string? Motivo { get; set; }
            public string? CodUsuario { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, ResumenSunatDto>
        {
            private readonly ISunatRepository _repositorio;
            private readonly ISunatServicio _servicio;
            private readonly FirmadorXml _firmador;

            public Manejador(ISunatRepository repositorio, ISunatServicio servicio, FirmadorXml firmador)
            {
                _repositorio = repositorio;
                _servicio = servicio;
                _firmador = firmador;
            }

            public async Task<ResumenSunatDto> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                var motivo = r.Motivo?.Trim() ?? string.Empty;
                if (motivo.Length == 0)
                {
                    throw new SunatInvalidoException("Falta el motivo de la baja");
                }
                if (motivo.Length > MaximoMotivo)
                {
                    throw new SunatInvalidoException($"El motivo de la baja no puede pasar de {MaximoMotivo} caracteres");
                }
                var usuario = r.CodUsuario?.Trim() ?? string.Empty;
                if (usuario.Length == 0)
                {
                    throw new SunatInvalidoException("Falta el usuario que pide la baja");
                }

                var estado = await _repositorio.ObtenerEstadoBaja(r.IdVenta)
                    ?? throw new SunatInvalidoException("La venta no existe");
                if (estado.Codigo != "03")
                {
                    throw new SunatInvalidoException("Solo se da de baja una boleta de venta");
                }
                if (estado.EstadoVenta != "E")
                {
                    throw new SunatInvalidoException("La venta ya está anulada");
                }
                if (estado.TieneCambios)
                {
                    throw new SunatInvalidoException(
                        "La venta tiene cambios de prenda: no se puede dar de baja ni anular");
                }
                if (estado.EstadoSunat != "E")
                {
                    throw new SunatInvalidoException(
                        "SUNAT no ha aceptado esta boleta: no hay nada que dar de baja (se anula solo en el sistema)");
                }
                if (estado.BajaEstado == "T")
                {
                    throw new SunatInvalidoException("La baja ya fue enviada: consulte el ticket");
                }
                if (estado.BajaEstado == "E")
                {
                    throw new SunatInvalidoException("SUNAT ya aceptó la baja de esta boleta");
                }

                var resumen = await _repositorio.ObtenerResumenDiario(estado.FechaEmision, new[] { r.IdVenta })
                    ?? throw new SunatInvalidoException("Faltan los datos de la empresa");
                if (resumen.Boletas.Count != 1)
                {
                    throw new SunatInvalidoException("No se encontró la boleta para dar de baja");
                }
                resumen.EsBaja = true;
                resumen.Correlativo = await _repositorio.SiguienteCorrelativoResumen(resumen.FechaGeneracion);

                var nombre = GeneradorXmlResumen.NombreArchivo(resumen);
                var firmado = _firmador.Firmar(GeneradorXmlResumen.Generar(resumen), resumen.Emisor.Ruc);
                var zip = CdrSunat.Comprimir(nombre + ".xml", firmado.Contenido);

                var idResumen = await _repositorio.CrearResumen(
                    resumen, nombre, Encoding.Latin1.GetString(firmado.Contenido));

                string ticket;
                try
                {
                    ticket = await _servicio.EnviarResumen(resumen.Emisor.Ruc, nombre + ".zip", zip);
                }
                catch (Exception ex) when (ex is SunatServicioException or HttpRequestException or TaskCanceledException)
                {
                    var mensaje = ex is SunatServicioException s && s.Codigo.Length > 0
                        ? $"SUNAT rechazó la baja ({s.Codigo}): {s.Message}"
                        : $"No se pudo enviar la baja a SUNAT: {ex.Message}";
                    await _repositorio.MarcarResumenError(idResumen, mensaje);
                    throw new SunatInvalidoException(mensaje);
                }

                try
                {
                    await _repositorio.MarcarBajaEnviada(idResumen, ticket, r.IdVenta, motivo, usuario);
                }
                catch (Exception ex)
                {
                    throw new SunatInvalidoException(
                        $"SUNAT recibió la baja (ticket {ticket}) pero no se pudo guardar en la base: {ex.Message}");
                }

                return (await _repositorio.ObtenerResumen(idResumen))!;
            }
        }
    }
}
