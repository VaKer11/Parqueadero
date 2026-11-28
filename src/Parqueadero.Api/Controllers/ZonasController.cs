using Microsoft.AspNetCore.Mvc;
using ParqueaderoZonasSuscripciones.Api.Dtos;
using ParqueaderoZonasSuscripciones.Servicios;

namespace ParqueaderoZonasSuscripciones.Api.Controllers
{
    [ApiController]
    [Route("api/zonas")]
    public class ZonasController : ControllerBase
    {
        private readonly IParqueaderoServicio _servicio;

        public ZonasController(IParqueaderoServicio servicio)
        {
            _servicio = servicio;
        }

        // GET /api/zonas -> ocupación y espacio disponible por zona
        [HttpGet]
        public ActionResult<IEnumerable<ZonaDto>> Listar()
        {
            return Ok(_servicio.ListarZonas().Select(z => z.ADto()).ToList());
        }
    }
}
