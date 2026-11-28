namespace ParqueaderoZonasSuscripciones.Modelos
{
    // Habitante del edificio contiguo: hasta dos vehículos (solo uno adentro a la vez),
    // cupo reservado las 24 horas y 70 % de la tarifa mensual.
    public class UsuarioResidente : Usuario
    {
        public UsuarioResidente(string documento, string nombre, string telefono)
            : base(documento, nombre, telefono) { }

        public override TipoUsuario TipoUsuario => TipoUsuario.Residente;
        public override bool PuedeTenerSuscripcion => true;
        protected override int LimiteVehiculos => 2;
        public override bool SoloUnVehiculoAdentro => true;

        public override bool CubreHorarioDeCupo(DateTime hora) => true;

        public override decimal FactorTarifa() => 0.70m;
    }
}
