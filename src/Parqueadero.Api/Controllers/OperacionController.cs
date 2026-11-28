using Microsoft.AspNetCore.Mvc;
using ParqueaderoZonasSuscripciones.Api.Dtos;
using ParqueaderoZonasSuscripciones.Api.Seguridad;
using ParqueaderoZonasSuscripciones.Modelos;
using ParqueaderoZonasSuscripciones.Servicios;

namespace ParqueaderoZonasSuscripciones.Api.Controllers
{
    // Novedades, cierre de caja y auditoría.
    [ApiController]
    [Route("api")]
    public class OperacionController : ControllerBase
    {
        private readonly IParqueaderoServicio _servicio;

        public OperacionController(IParqueaderoServicio servicio)
        {
            _servicio = servicio;
        }

        // POST /api/novedades -> 201 | 400 | 401 | 403
        [HttpPost("novedades")]
        [Autorizar(Rol.Operario, Rol.Cajero)]
        public ActionResult<AuditoriaDto> ReportarNovedad([FromBody] NovedadSolicitud solicitud)
        {
            string actor = HttpContext.SesionActual().NombreUsuario;
            var registro = _servicio.RegistrarNovedad(actor, solicitud.Placa ?? "", solicitud.Detalle);
            return StatusCode(StatusCodes.Status201Created, registro.ADto());
        }

        // POST /api/cajas/cierre -> 201 | 400 | 401 | 403 | 409
        [HttpPost("cajas/cierre")]
        [Autorizar(Rol.Cajero)]
        public ActionResult<CierreCajaDto> CerrarCaja([FromBody] CierreCajaSolicitud solicitud)
        {
            var sesion = HttpContext.SesionActual();
            string cajero = sesion.Rol == Rol.Cajero ? sesion.NombreUsuario : solicitud.Cajero ?? "";
            var cierre = _servicio.CerrarCaja(cajero, solicitud.Fecha, solicitud.Turno, solicitud.ValorDeclarado);
            return StatusCode(StatusCodes.Status201Created, cierre.ADto());
        }

        // GET /api/auditoria?maximo=100 -> 200 | 401 | 403
        [HttpGet("auditoria")]
        [Autorizar(Rol.Administrador)]
        public ActionResult<IEnumerable<AuditoriaDto>> Auditoria([FromQuery] int maximo = 100)
        {
            return Ok(_servicio.ListarAuditoria(maximo).Select(a => a.ADto()).ToList());
        }
    }
}
