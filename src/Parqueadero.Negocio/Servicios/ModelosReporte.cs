using ParqueaderoZonasSuscripciones.Modelos;

namespace ParqueaderoZonasSuscripciones.Servicios
{
    // Resultados de los reportes. Son solo datos de lectura (no son entidades del dominio).

    public record FilaOcupacion(string Zona, string Franja, decimal PromedioOcupado,
        decimal Capacidad, decimal PorcentajePromedio);

    public record FilaIngresos(string TipoVehiculo, string TipoUsuario, int Cantidad, decimal Valor);

    public record ResumenIngresosDiarios(DateTime Dia, decimal Total, IReadOnlyList<FilaIngresos> Filas);

    public record DetalleSinTiquete(string Placa, DateTime Fecha, decimal Valor,
        bool TeniaRegistroDeIngreso, string DocumentoRetira, string Cajero);

    public record ResumenSinTiquete(int Anio, int Mes, int Cantidad, decimal Valor,
        IReadOnlyList<DetalleSinTiquete> Detalle);

    public record FilaRechazos(string Zona, string TipoVehiculo, int Cantidad);

    public record ResumenRechazos(DateTime Desde, DateTime Hasta, int Total, IReadOnlyList<FilaRechazos> Filas);

    // Consulta del usuario (cliente): su información, su suscripción y su historial de ingresos.
    public record ConsultaUsuario(Usuario Usuario, IReadOnlyList<Tiquete> Historial);

    // Tarifas vigentes por tipo de vehículo.
    public record TarifaVehiculo(TipoVehiculo Tipo, string Nombre, decimal TarifaPorHora, decimal TopeDiario,
        decimal TarifaMensual, decimal TarifaMensualResidente, decimal EspacioQueOcupa);
}
