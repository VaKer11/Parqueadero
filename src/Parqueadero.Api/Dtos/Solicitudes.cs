using System.ComponentModel.DataAnnotations;
using ParqueaderoZonasSuscripciones.Modelos;

namespace ParqueaderoZonasSuscripciones.Api.Dtos
{
    // DTOs de entrada: solo validan la FORMA de los datos (obligatorios, longitud).
    // Las reglas del negocio se validan en la capa de negocio.

    public class CrearUsuarioSolicitud
    {
        [Required(ErrorMessage = "El documento es obligatorio.")]
        [StringLength(20, ErrorMessage = "El documento admite máximo 20 caracteres.")]
        public string Documento { get; set; } = "";

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(80, ErrorMessage = "El nombre admite máximo 80 caracteres.")]
        public string Nombre { get; set; } = "";

        [StringLength(20, ErrorMessage = "El teléfono admite máximo 20 caracteres.")]
        public string? Telefono { get; set; }

        public TipoUsuario TipoUsuario { get; set; }
    }

    public class CrearVehiculoSolicitud
    {
        [Required(ErrorMessage = "La placa es obligatoria.")]
        [StringLength(10, ErrorMessage = "La placa admite máximo 10 caracteres.")]
        public string Placa { get; set; } = "";

        public TipoVehiculo TipoVehiculo { get; set; }

        [Required(ErrorMessage = "El documento del propietario es obligatorio.")]
        public string DocumentoPropietario { get; set; } = "";
    }

    public class CrearSuscripcionSolicitud
    {
        [Required(ErrorMessage = "El documento del titular es obligatorio.")]
        public string DocumentoTitular { get; set; } = "";

        [Required(ErrorMessage = "La zona es obligatoria.")]
        public string Zona { get; set; } = "";

        public DateTime FechaInicio { get; set; }
    }

    // El operario y el cajero NO se piden en el formulario: salen de la sesión iniciada.
    public class IngresoSolicitud
    {
        [Required(ErrorMessage = "La placa es obligatoria.")]
        public string Placa { get; set; } = "";

        [Required(ErrorMessage = "La zona es obligatoria.")]
        public string Zona { get; set; } = "";
    }

    public class SalidaSolicitud
    {
        [Required(ErrorMessage = "La placa es obligatoria.")]
        public string Placa { get; set; } = "";

        [Required(ErrorMessage = "La forma de pago es obligatoria.")]
        public string FormaPago { get; set; } = "";

        public string? DocumentoRetira { get; set; }

        public bool TiquetePerdido { get; set; }
    }

    public class IniciarSesionSolicitud
    {
        [Required(ErrorMessage = "El usuario es obligatorio.")]
        public string NombreUsuario { get; set; } = "";

        [Required(ErrorMessage = "La clave es obligatoria.")]
        public string Clave { get; set; } = "";
    }

    public class AnularTiqueteSolicitud
    {
        [Required(ErrorMessage = "El motivo de la anulación es obligatorio.")]
        [StringLength(200, ErrorMessage = "El motivo admite máximo 200 caracteres.")]
        public string Motivo { get; set; } = "";
    }

    public class IngresoManualSolicitud
    {
        [Required(ErrorMessage = "La placa es obligatoria.")]
        public string Placa { get; set; } = "";

        [Required(ErrorMessage = "La zona es obligatoria.")]
        public string Zona { get; set; } = "";

        [Required(ErrorMessage = "El operario que registró el ingreso en papel es obligatorio.")]
        public string Operario { get; set; } = "";

        public DateTime HoraIngreso { get; set; }
    }

    public class RestriccionSolicitud
    {
        [Required(ErrorMessage = "La placa es obligatoria.")]
        public string Placa { get; set; } = "";

        [Required(ErrorMessage = "El motivo es obligatorio.")]
        [StringLength(200, ErrorMessage = "El motivo admite máximo 200 caracteres.")]
        public string Motivo { get; set; } = "";
    }

    public class NovedadSolicitud
    {
        public string? Placa { get; set; }

        [Required(ErrorMessage = "Describa la novedad.")]
        [StringLength(300, ErrorMessage = "La novedad admite máximo 300 caracteres.")]
        public string Detalle { get; set; } = "";
    }

    public class CierreCajaSolicitud
    {
        // Solo lo usa el administrador; si el que cierra es un cajero se toma de su sesión.
        public string? Cajero { get; set; }

        public DateTime Fecha { get; set; }

        public Turno Turno { get; set; }

        [Range(0.0, 1000000000.0, ErrorMessage = "El valor declarado debe ser mayor o igual a cero.")]
        public decimal ValorDeclarado { get; set; }
    }
}
