namespace ParqueaderoZonasSuscripciones.Modelos
{
    public class Automovil : Vehiculo
    {
        public Automovil(string placa, Usuario propietario, bool tieneCondicionEspecial = false)
            : base(placa, propietario, tieneCondicionEspecial) { }

        public override string NombreTipo => "Automóvil";
        public override TipoVehiculo Tipo => TipoVehiculo.Automovil;
        public override decimal EspacioQueOcupa() => 1m;
        public override decimal TarifaBase() => 3500m;
        public override decimal TopeDiario() => 22000m;
        public override decimal TarifaMensualBase() => 180000m;
    }
}
