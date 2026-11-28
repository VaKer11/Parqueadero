namespace ParqueaderoZonasSuscripciones.Api.Dtos
{
    // DTOs de salida: lo que ve el front. Son distintos de las entidades del dominio,
    // así el front no depende de la estructura interna del negocio.

    public record ZonaDto(string Nombre, int Nivel, decimal Capacidad, decimal Ocupado,
        decimal Reservado, decimal Disponible, bool RestriccionAltura, bool EsZonaMotos);

    public record UsuarioDto(string Documento, string Nombre, string Telefono, string TipoUsuario,
        IReadOnlyList<string> Placas, string? EstadoSuscripcion);

    public record VehiculoDto(string Placa, string TipoVehiculo, string DocumentoPropietario,
        string NombrePropietario, bool TieneCondicionEspecial);

    public record SuscripcionDto(string DocumentoTitular, string NombreTitular, string TipoUsuario,
        string Zona, DateTime FechaInicio, DateTime FechaFin, string Estado,
        bool CupoGarantizado, decimal? ValorPrimerPeriodo);

    public record TiqueteDto(string Codigo, string Placa, string TipoVehiculo, string TipoUsuario,
        string Zona, DateTime HoraIngreso, DateTime? HoraSalida, string Estado, decimal Valor,
        string FormaPago, string Operario, string Cajero, string MotivoAnulacion);

    public record SalidaDto(decimal Valor, bool SinRegistroDeIngreso, TiqueteDto? Tiquete);

    public record ErrorDto(string Codigo, string Mensaje);

    public record SesionDto(string Token, string NombreUsuario, string NombreCompleto, string Rol, DateTime Expira);

    public record TarifaDto(string TipoVehiculo, string Nombre, decimal TarifaPorHora, decimal TopeDiario,
        decimal TarifaMensual, decimal TarifaMensualResidente, decimal EspacioQueOcupa);

    public record ConsultaUsuarioDto(UsuarioDto Usuario, SuscripcionDto? Suscripcion,
        IReadOnlyList<TiqueteDto> Historial);

    public record RestriccionDto(string Placa, string Motivo, DateTime FechaRegistro, bool Resuelta,
        DateTime? FechaResolucion);

    public record AuditoriaDto(DateTime Fecha, string Actor, string Accion, string Detalle);

    public record CierreCajaDto(string Cajero, DateTime Fecha, string Turno, decimal ValorEsperado,
        decimal ValorDeclarado, decimal Diferencia, DateTime FechaCierre);

    public record AbandonadosDto(int Marcados, IReadOnlyList<TiqueteDto> Tiquetes);
}
