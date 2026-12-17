using System.Text;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;

namespace VeterinariaServicio.Producto.Infraestructura
{
    public class SunatServicio : ISunatServicio
    {
        private readonly HttpClient _http;
        private readonly SunatOpciones _opciones;

        public SunatServicio(HttpClient http, SunatOpciones opciones)
        {
            _http = http;
            _opciones = opciones;
        }

        private async Task<string> Enviar(string sobre)
        {
            using var contenido = new StringContent(sobre, Encoding.UTF8, "text/xml");
            contenido.Headers.Add("SOAPAction", "");
            using var respuesta = await _http.PostAsync(_opciones.UrlServicio, contenido);
            var texto = await respuesta.Content.ReadAsStringAsync();

            // SUNAT contesta los errores con HTTP 500 y un SOAP Fault: el parser lo convierte en excepción.
            if (!respuesta.IsSuccessStatusCode && !texto.Contains("Fault", StringComparison.Ordinal))
            {
                throw new HttpRequestException(
                    $"SUNAT respondió HTTP {(int)respuesta.StatusCode} {respuesta.StatusCode}", null, respuesta.StatusCode);
            }
            return texto;
        }

        public async Task<string> EnviarResumen(string ruc, string nombreZip, byte[] zip) =>
            SunatSoap.LeerTicket(await Enviar(
                SunatSoap.SendSummary(ruc + _opciones.UsuarioSol, _opciones.ClaveSol, nombreZip, zip)));

        public async Task<EstadoTicketSunat> ConsultarTicket(string ruc, string ticket)
        {
            var (codigo, cdr) = SunatSoap.LeerEstado(await Enviar(
                SunatSoap.GetStatus(ruc + _opciones.UsuarioSol, _opciones.ClaveSol, ticket)));
            return new EstadoTicketSunat { Codigo = codigo, Cdr = cdr };
        }
    }
}
