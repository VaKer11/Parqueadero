using ParqueaderoZonasSuscripciones.Modelos;

namespace ParqueaderoZonasSuscripciones.Servicios
{
    // Contrato de la capa de negocio hacia la presentación (la API).
    // Los controladores solo conocen esta interfaz.
    public interface IParqueaderoServicio
    {
        // ---------- Consultas ----------
        IReadOnlyList<Zona> ListarZonas();
        IReadOnlyList<Usuario> ListarUsuarios();
        IReadOnlyList<Vehiculo> ListarVehiculos();
        IReadOnlyList<Suscripcion> ListarSuscripciones();
        IReadOnlyList<Tiquete> ListarTiquetes(bool soloAdentro);
        IReadOnlyList<Restriccion> ListarRestricciones();
        IReadOnlyList<RegistroAuditoria> ListarAuditoria(int maximo);
        IReadOnlyList<TarifaVehiculo> ListarTarifas();
        ConsultaUsuario ConsultarUsuario(string documento);

        // ---------- Usuarios, vehículos y suscripciones ----------
        Usuario RegistrarUsuario(string documento, string nombre, string telefono, TipoUsuario tipo);
        Vehiculo RegistrarVehiculo(string placa, TipoVehiculo tipo, string documentoPropietario);

        Suscripcion RegistrarSuscripcion(string documentoTitular, string nombreZona, DateTime fechaInicio);
        Suscripcion SuspenderSuscripcion(string documentoTitular);
        Suscripcion ReactivarSuscripcion(string documentoTitular);
        Suscripcion CancelarSuscripcion(string documentoTitular);

        // ---------- Operación ----------
        Tiquete RegistrarIngreso(string placa, string nombreZona, string operario);
        ResultadoSalida RegistrarSalida(string placa, string cajero, string documentoRetira,
            string formaPago, bool tiquetePerdido);
        RegistroAuditoria RegistrarNovedad(string actor, string placa, string detalle);
        CierreCaja CerrarCaja(string cajero, DateTime fecha, Turno turno, decimal valorDeclarado);

        // ---------- Administración ----------
        Tiquete AnularTiquete(string codigo, string motivo, string actor);
        IReadOnlyList<Tiquete> RevisarAbandonados(string actor);
        Tiquete RegistrarIngresoManual(string placa, string nombreZona, string operario,
            DateTime horaIngreso, string autorizadoPor);
        Restriccion RegistrarRestriccion(string placa, string motivo, string actor);
        IReadOnlyList<Restriccion> ResolverRestricciones(string placa, string actor);

        // ---------- Reportes ----------
        IReadOnlyList<FilaOcupacion> ReporteOcupacionPromedio(DateTime desde, DateTime hasta);
        ResumenIngresosDiarios ReporteIngresosDiarios(DateTime dia);
        IReadOnlyList<Suscripcion> ReporteSuscripcionesPorVencer(int dias);
        ResumenSinTiquete ReporteSinTiquete(int anio, int mes);
        IReadOnlyList<Tiquete> ReportePermanencia(int horas);
        IReadOnlyList<CierreCaja> ReporteDiferenciasDeCaja(DateTime desde, DateTime hasta);
        ResumenRechazos ReporteRechazos(DateTime desde, DateTime hasta);

        void CargarDatosDePruebaSiVacio();
    }
}
