namespace ParqueaderoZonasSuscripciones.Modelos
{
    // Cualquiera que llega sin vínculo previo: paga por tiempo, sin cupo garantizado.
    public class UsuarioOcasional : Usuario
    {
        public UsuarioOcasional(string documento, string nombre, string telefono)
            : base(documento, nombre, telefono) { }

        public override TipoUsuario TipoUsuario => TipoUsuario.Ocasional;
        public override bool PuedeTenerSuscripcion => false;
        protected override int LimiteVehiculos => int.MaxValue;

        public override bool CubreHorarioDeCupo(DateTime hora) => false;
    }
}
