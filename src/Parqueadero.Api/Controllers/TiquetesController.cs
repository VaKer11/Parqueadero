using Microsoft.AspNetCore.Mvc;
using ParqueaderoZonasSuscripciones.Api.Dtos;
using ParqueaderoZonasSuscripciones.Api.Seguridad;
using ParqueaderoZonasSuscripciones.Modelos;
using ParqueaderoZonasSuscripciones.Servicios;

namespace ParqueaderoZonasSuscripciones.Api.Controllers
{
    [ApiController]
    [Route("api/tiquetes")]
    public class TiquetesController : ControllerBase
    {
        private readonly IParqueaderoServicio _servicio;

        public TiquetesController(IParqueaderoServicio servicio)
        {
            _servicio = servicio;
        }

        // GET /api/tiquetes?abiertos=true -> vehículos adentro (abiertos y abandonados)
        [HttpGet]
        [Autorizar(Rol.Operario, Rol.Cajero)]
        public ActionResult<IEnumerable<TiqueteDto>> Listar([FromQuery] bool abiertos = false)
        {
            return Ok(_servicio.ListarTiquetes(abiertos).Select(t => t.ADto()).ToList());
        }

        // POST /api/tiquetes/ingreso -> 201 | 400 | 401 | 403 | 404 | 409 | 422
        [HttpPost("ingreso")]
        [Autorizar(Rol.Operario)]
        public ActionResult<TiqueteDto> RegistrarIngreso([FromBody] IngresoSolicitud solicitud)
        {
            string operario = HttpContext.SesionActual().NombreUsuario;
            var tiquete = _servicio.RegistrarIngreso(solicitud.Placa, solicitud.Zona, operario);
            return StatusCode(StatusCodes.Status201Created, tiquete.ADto());
        }

        // POST /api/tiquetes/salida -> 200 | 400 | 401 | 403 | 404
        [HttpPost("salida")]
        [Autorizar(Rol.Cajero)]
        public ActionResult<SalidaDto> RegistrarSalida([FromBody] SalidaSolicitud solicitud)
        {
            string cajero = HttpContext.SesionActual().NombreUsuario;
            var resultado = _servicio.RegistrarSalida(solicitud.Placa, cajero,
                solicitud.DocumentoRetira ?? "", solicitud.FormaPago, solicitud.TiquetePerdido);
            return Ok(resultado.ADto());
        }

        // PUT /api/tiquetes/{codigo}/anular -> 200 | 400 | 401 | 403 | 404 | 409
        [HttpPut("{codigo}/anular")]
        [Autorizar(Rol.Administrador)]
        public ActionResult<TiqueteDto> Anular(string codigo, [FromBody] AnularTiqueteSolicitud solicitud)
        {
            string actor = HttpContext.SesionActual().NombreUsuario;
            return Ok(_servicio.AnularTiquete(codigo, solicitud.Motivo, actor).ADto());
        }

        // POST /api/tiquetes/ingreso-manual -> 201 | 400 | 401 | 403 | 404 | 409 | 422
        [HttpPost("ingreso-manual")]
        [Autorizar(Rol.Administrador)]
        public ActionResult<TiqueteDto> RegistrarIngresoManual([FromBody] IngresoManualSolicitud solicitud)
        {
            string actor = HttpContext.SesionActual().NombreUsuario;
            var tiquete = _servicio.RegistrarIngresoManual(solicitud.Placa, solicitud.Zona,
                solicitud.Operario, solicitud.HoraIngreso, actor);
            return StatusCode(StatusCodes.Status201Created, tiquete.ADto());
        }

        // POST /api/tiquetes/abandonados/revisar -> 200 | 401 | 403
        [HttpPost("abandonados/revisar")]
        [Autorizar(Rol.Administrador)]
        public ActionResult<AbandonadosDto> RevisarAbandonados()
        {
            string actor = HttpContext.SesionActual().NombreUsuario;
            var marcados = _servicio.RevisarAbandonados(actor);
            return Ok(new AbandonadosDto(marcados.Count, marcados.Select(t => t.ADto()).ToList()));
        }
    }
}
