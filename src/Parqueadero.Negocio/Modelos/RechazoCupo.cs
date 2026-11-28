namespace ParqueaderoZonasSuscripciones.Modelos
{
    // Ingreso rechazado por falta de cupo: sirve para evaluar si hay que ampliar el parqueadero.
    public class RechazoCupo
    {
        public string Id { get; private set; }
        public DateTime Fecha { get; private set; }
        public string Placa { get; private set; }
        public TipoVehiculo TipoVehiculo { get; private set; }
        public string Zona { get; private set; }

        public RechazoCupo(string placa, TipoVehiculo tipoVehiculo, string zona, DateTime fecha, string? id = null)
        {
            Id = id ?? Guid.NewGuid().ToString("N");
            Fecha = fecha;
            Placa = placa;
            TipoVehiculo = tipoVehiculo;
            Zona = zona;
        }
    }
}
