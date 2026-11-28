namespace ParqueaderoZonasSuscripciones.Modelos
{
    public class Camioneta : Vehiculo
    {
        public Camioneta(string placa, Usuario propietario, bool tieneCondicionEspecial = false)
            : base(placa, propietario, tieneCondicionEspecial) { }

        public override string NombreTipo => "Camioneta";
        public override TipoVehiculo Tipo => TipoVehiculo.Camioneta;
        public override decimal EspacioQueOcupa() => 1.5m;
        public override decimal TarifaBase() => 4800m;
        public override decimal TopeDiario() => 30000m;
        public override decimal TarifaMensualBase() => 240000m;

        // Usa las zonas de automóviles, pero no las de altura restringida (nivel 3).
        public override bool PuedeUsar(Zona zona)
        {
            return base.PuedeUsar(zona) && !zona.RestriccionAltura;
        }
    }
}
