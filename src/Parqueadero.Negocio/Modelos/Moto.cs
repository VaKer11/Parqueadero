namespace ParqueaderoZonasSuscripciones.Modelos
{
    public class Moto : Vehiculo
    {
        public Moto(string placa, Usuario propietario, bool tieneCondicionEspecial = false)
            : base(placa, propietario, tieneCondicionEspecial) { }

        public override string NombreTipo => "Moto";
        public override TipoVehiculo Tipo => TipoVehiculo.Moto;
        public override decimal EspacioQueOcupa() => 1m;
        public override decimal TarifaBase() => 1200m;
        public override decimal TopeDiario() => 8000m;
        public override decimal TarifaMensualBase() => 70000m;

        // La moto solo puede usar la zona de motos, aunque haya puestos de automóvil libres.
        public override bool PuedeUsar(Zona zona)
        {
            return zona != null && zona.EsZonaMotos;
        }
    }
}
