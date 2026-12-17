using MediatR;
using Microsoft.AspNetCore.Mvc;
using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Dtos;

namespace VeterinariaServicio.Api.Producto.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MaterialController : ControllerBase
    {
        private readonly IMediator _mediator;

        public MaterialController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        public async Task<ActionResult<List<MaterialDto>>> Listar([FromQuery] bool soloHabilitados = false)
        {
            return await _mediator.Send(new ConsultaMaterial.Ejecuta { SoloHabilitados = soloHabilitados });
        }

        [HttpPost]
        public async Task<IActionResult> Registrar(RegistrarMaterial.Ejecuta data)
        {
            var error = ValidarDescripcion(data.Descripcion);
            if (error is not null)
            {
                return BadRequest(new { mensaje = error });
            }

            try
            {
                var material = await _mediator.Send(data);
                return Ok(material);
            }
            catch (MaterialDuplicadoException ex)
            {
                return Conflict(new { mensaje = ex.Message });
            }
            catch (MaterialLimiteException ex)
            {
                return Conflict(new { mensaje = ex.Message });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Actualizar(string id, ActualizarMaterial.Ejecuta data)
        {
            data.IdMaterial = id;

            var error = ValidarDescripcion(data.Descripcion);
            if (error is not null)
            {
                return BadRequest(new { mensaje = error });
            }

            try
            {
                await _mediator.Send(data);
                return Ok(new { mensaje = "Material actualizado" });
            }
            catch (MaterialNoEncontradoException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
            catch (MaterialDuplicadoException ex)
            {
                return Conflict(new { mensaje = ex.Message });
            }
        }

        [HttpPut("{id}/estado")]
        public async Task<IActionResult> CambiarEstado(string id, CambiarEstadoMaterial.Ejecuta data)
        {
            data.IdMaterial = id;

            if (data.Estado != "0" && data.Estado != "1")
            {
                return BadRequest(new { mensaje = "El estado debe ser '1' (habilitar) o '0' (deshabilitar)" });
            }

            try
            {
                await _mediator.Send(data);
                return Ok(new { mensaje = data.Estado == "1" ? "Material habilitado" : "Material deshabilitado" });
            }
            catch (MaterialNoEncontradoException ex)
            {
                return NotFound(new { mensaje = ex.Message });
            }
            catch (MaterialConProductosException ex)
            {
                return Conflict(new { mensaje = ex.Message });
            }
        }

        private static string? ValidarDescripcion(string? descripcion)
        {
            if (string.IsNullOrWhiteSpace(descripcion))
            {
                return "Ingrese el nombre del material";
            }
            if (descripcion.Trim().Length > 150)
            {
                return "El nombre del material no puede pasar de 150 caracteres";
            }
            return null;
        }
    }
}
