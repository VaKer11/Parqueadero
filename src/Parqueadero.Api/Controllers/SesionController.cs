using Microsoft.AspNetCore.Mvc;
using ParqueaderoZonasSuscripciones.Api.Dtos;
using ParqueaderoZonasSuscripciones.Api.Seguridad;
using ParqueaderoZonasSuscripciones.Servicios;

namespace ParqueaderoZonasSuscripciones.Api.Controllers
{
    [ApiController]
    [Route("api/sesion")]
    public class SesionController : ControllerBase
    {
        private readonly IAutenticacionServicio _autenticacion;

        public SesionController(IAutenticacionServicio autenticacion)
        {
            _autenticacion = autenticacion;
        }

        // POST /api/sesion/iniciar -> 200 | 400 | 401
        [HttpPost("iniciar")]
        public ActionResult<SesionDto> Iniciar([FromBody] IniciarSesionSolicitud solicitud)
        {
            return Ok(_autenticacion.IniciarSesion(solicitud.NombreUsuario, solicitud.Clave).ADto());
        }

        // POST /api/sesion/cerrar -> 204
        [HttpPost("cerrar")]
        public IActionResult Cerrar()
        {
            _autenticacion.CerrarSesion(Request.TokenDeSesion());
            return NoContent();
        }

        // GET /api/sesion/actual -> 200 | 401
        [HttpGet("actual")]
        [Autorizar()]
        public ActionResult<SesionDto> Actual()
        {
            return Ok(HttpContext.SesionActual().ADto());
        }
    }
}
