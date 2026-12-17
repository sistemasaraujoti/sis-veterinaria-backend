using MediatR;
using Microsoft.AspNetCore.Mvc;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Dtos;

namespace VeterinariaServicio.Api.Producto.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EmpresaController : ControllerBase
    {
        private const long MaximoLogo = 1024 * 1024; // 1 MB

        private readonly IMediator _mediator;

        public EmpresaController(IMediator mediator)
        {
            _mediator = mediator;
        }

        /// <summary>Datos de la empresa (sin el logo). 404 si todavía no se guardaron.</summary>
        [HttpGet]
        public async Task<ActionResult<EmpresaDto>> Obtener()
        {
            var empresa = await _mediator.Send(new ConsultaEmpresa.Ejecuta());
            return empresa is null
                ? NotFound(new { mensaje = "Todavía no se configuraron los datos de la empresa" })
                : Ok(empresa);
        }

        /// <summary>Crea los datos de la empresa la primera vez y los actualiza después.</summary>
        [HttpPut]
        public async Task<IActionResult> Guardar(GuardarEmpresa.Ejecuta data)
        {
            try
            {
                await _mediator.Send(data);
                return Ok(new { mensaje = "Datos de la empresa guardados" });
            }
            catch (EmpresaInvalidaException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        [HttpPut("logo")]
        public async Task<IActionResult> GuardarLogo([FromForm] IFormFile? archivo, [FromForm] string? codUsuario)
        {
            if (archivo is null || archivo.Length == 0)
            {
                return BadRequest(new { mensaje = "Seleccione una imagen" });
            }

            var tiposPermitidos = new[] { "image/jpeg", "image/png", "image/webp" };
            if (!tiposPermitidos.Contains(archivo.ContentType))
            {
                return BadRequest(new { mensaje = "La imagen debe ser JPG, PNG o WEBP" });
            }

            if (archivo.Length > MaximoLogo)
            {
                return BadRequest(new { mensaje = "El logo no debe pesar más de 1 MB" });
            }

            using var memoria = new MemoryStream();
            await archivo.CopyToAsync(memoria);

            try
            {
                await _mediator.Send(new GuardarLogoEmpresa.Ejecuta
                {
                    CodUsuario = codUsuario,
                    Logo = memoria.ToArray(),
                    TipoContenido = archivo.ContentType
                });
                return Ok(new { mensaje = "Logo actualizado" });
            }
            catch (EmpresaInvalidaException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
            catch (EmpresaNoConfiguradaException)
            {
                // El logo va en la misma fila: primero hay que guardar los datos de la empresa.
                return Conflict(new { mensaje = "Primero guarde los datos de la empresa" });
            }
        }

        [HttpDelete("logo")]
        public async Task<IActionResult> EliminarLogo([FromQuery] string? codUsuario)
        {
            try
            {
                await _mediator.Send(new EliminarLogoEmpresa.Ejecuta { CodUsuario = codUsuario });
                return Ok(new { mensaje = "Logo eliminado" });
            }
            catch (EmpresaNoConfiguradaException)
            {
                return NotFound(new { mensaje = "La empresa no tiene logo" });
            }
        }

        [HttpGet("logo")]
        public async Task<IActionResult> ObtenerLogo()
        {
            var logo = await _mediator.Send(new ConsultaLogoEmpresa.Ejecuta());
            if (logo is null)
            {
                return NotFound();
            }

            return File(logo.Logo, logo.TipoContenido);
        }
    }
}
