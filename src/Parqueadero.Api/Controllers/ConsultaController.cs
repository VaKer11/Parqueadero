using Microsoft.AspNetCore.Mvc;
using ParqueaderoZonasSuscripciones.Api.Dtos;
using ParqueaderoZonasSuscripciones.Servicios;

namespace ParqueaderoZonasSuscripciones.Api.Controllers
{
    // Consultas públicas del cliente (rol "usuario" del dominio): no requieren sesión.
    [ApiController]
    [Route("api")]
    public class ConsultaController : ControllerBase
    {
        private readonly IParqueaderoServicio _servicio;

        public ConsultaController(IParqueaderoServicio servicio)
        {
            _servicio = servicio;
        }

        // GET /api/tarifas
        [HttpGet("tarifas")]
        public ActionResult<IEnumerable<TarifaDto>> Tarifas()
        {
            return Ok(_servicio.ListarTarifas().Select(t => t.ADto()).ToList());
        }

        // GET /api/consulta/{documento} -> 200 | 404
        [HttpGet("consulta/{documento}")]
        public ActionResult<ConsultaUsuarioDto> Consultar(string documento)
        {
            return Ok(_servicio.ConsultarUsuario(documento).ADto());
        }
    }
}
