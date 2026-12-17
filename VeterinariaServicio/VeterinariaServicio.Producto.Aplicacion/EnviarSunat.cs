using System.Text;
using MediatR;
using VeterinariaServicio.Producto.Aplicacion.Dtos;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>
    /// Fase 2 (ambiente BETA): genera el Resumen Diario de las boletas pendientes de un día, lo firma,
    /// lo comprime y lo envía con sendSummary. SUNAT responde un ticket; el resultado se consulta aparte.
    /// </summary>
    public class EnviarResumenSunat
    {
        private const int MaximoLineas = 500;

        public class Ejecuta : IRequest<ResumenSunatDto>
        {
            public DateTime Fecha { get; set; }
            /// <summary>Opcional: limita el resumen a estas ventas.</summary>
            public IReadOnlyCollection<long>? IdVentas { get; set; }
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
                var resumen = await _repositorio.ObtenerResumenDiario(r.Fecha.Date, r.IdVentas, soloPendientes: true)
                    ?? throw new SunatInvalidoException("Faltan los datos de la empresa");

                if (resumen.Boletas.Count == 0)
                {
                    throw new SunatInvalidoException("No hay boletas pendientes de enviar ese día");
                }
                if (resumen.Boletas.Count > MaximoLineas)
                {
                    throw new SunatInvalidoException(
                        $"Hay {resumen.Boletas.Count} boletas pendientes: SUNAT admite hasta {MaximoLineas} por resumen (falta dividirlo en bloques)");
                }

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
                        ? $"SUNAT rechazó el envío ({s.Codigo}): {s.Message}"
                        : $"No se pudo enviar a SUNAT: {ex.Message}";
                    await _repositorio.MarcarResumenError(idResumen, mensaje);
                    throw new SunatInvalidoException(mensaje);
                }

                try
                {
                    await _repositorio.MarcarResumenEnviado(idResumen, ticket, resumen.Boletas.Select(b => b.IdVenta).ToList());
                }
                catch (Exception ex)
                {
                    throw new SunatInvalidoException(
                        $"SUNAT recibió el resumen (ticket {ticket}) pero no se pudo guardar en la base: {ex.Message}");
                }

                return (await _repositorio.ObtenerResumen(idResumen))!;
            }
        }
    }

    /// <summary>getStatus del ticket de un resumen: guarda el CDR y deja las boletas aceptadas o rechazadas.</summary>
    public class ConsultarResumenSunat
    {
        public class Ejecuta : IRequest<ResumenSunatDto>
        {
            public long IdResumen { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, ResumenSunatDto>
        {
            private readonly ISunatRepository _repositorio;
            private readonly ISunatServicio _servicio;

            public Manejador(ISunatRepository repositorio, ISunatServicio servicio)
            {
                _repositorio = repositorio;
                _servicio = servicio;
            }

            public async Task<ResumenSunatDto> Handle(Ejecuta r, CancellationToken cancellationToken)
            {
                var resumen = await _repositorio.ObtenerResumen(r.IdResumen)
                    ?? throw new SunatInvalidoException("El resumen no existe");

                if (resumen.Estado is "E" or "R")
                {
                    return resumen; // ya tiene respuesta final guardada
                }
                if (string.IsNullOrEmpty(resumen.Ticket))
                {
                    throw new SunatInvalidoException("El resumen no se llegó a enviar a SUNAT (no tiene ticket)");
                }

                EstadoTicketSunat estado;
                try
                {
                    estado = await _servicio.ConsultarTicket(resumen.Ruc, resumen.Ticket);
                }
                catch (Exception ex) when (ex is SunatServicioException or HttpRequestException or TaskCanceledException)
                {
                    throw new SunatInvalidoException(ex is SunatServicioException s && s.Codigo.Length > 0
                        ? $"SUNAT respondió ({s.Codigo}): {s.Message}"
                        : $"No se pudo consultar a SUNAT: {ex.Message}");
                }

                if (estado.Codigo == "98")
                {
                    resumen.MensajeRespuesta = "SUNAT todavía está procesando el resumen; consulta de nuevo en unos segundos";
                    return resumen; // no se guarda nada: sigue en T
                }
                if (estado.Codigo is not ("0" or "99"))
                {
                    throw new SunatInvalidoException($"SUNAT devolvió un estado desconocido: {estado.Codigo}");
                }

                string? codigo = null, descripcion = null;
                if (estado.Cdr is not null)
                {
                    (codigo, descripcion) = CdrSunat.Leer(estado.Cdr);
                }

                // 0 en el statusCode y en el ResponseCode del CDR = aceptado
                var aceptado = estado.Codigo == "0" && (codigo is null || codigo == "0");
                await _repositorio.GuardarResultadoResumen(
                    resumen.IdResumen,
                    aceptado ? "E" : "R",
                    codigo ?? estado.Codigo,
                    descripcion ?? (aceptado ? "Aceptado por SUNAT" : "SUNAT procesó el resumen con errores"),
                    estado.Cdr);

                return (await _repositorio.ObtenerResumen(resumen.IdResumen))!;
            }
        }
    }

    /// <summary>Estado de un resumen ya registrado (sin consultar a SUNAT).</summary>
    public class ObtenerResumenSunat
    {
        public class Ejecuta : IRequest<ResumenSunatDto>
        {
            public long IdResumen { get; set; }
        }

        public class Manejador : IRequestHandler<Ejecuta, ResumenSunatDto>
        {
            private readonly ISunatRepository _repositorio;
            public Manejador(ISunatRepository repositorio) => _repositorio = repositorio;

            public async Task<ResumenSunatDto> Handle(Ejecuta r, CancellationToken cancellationToken) =>
                await _repositorio.ObtenerResumen(r.IdResumen)
                    ?? throw new SunatInvalidoException("El resumen no existe");
        }
    }
}
