namespace ParqueaderoZonasSuscripciones.Modelos
{
    // Contrató un cupo por mes: un solo vehículo y cupo reservado de 6 a. m. a 10 p. m.
    public class UsuarioMensualista : Usuario
    {
        public UsuarioMensualista(string documento, string nombre, string telefono)
            : base(documento, nombre, telefono) { }

        public override TipoUsuario TipoUsuario => TipoUsuario.Mensualista;
        public override bool PuedeTenerSuscripcion => true;
        protected override int LimiteVehiculos => 1;

        public override bool CubreHorarioDeCupo(DateTime hora)
        {
            return hora.Hour >= 6 && hora.Hour < 22;
        }

        // Fuera de su horario paga como ocasional con 50 % de descuento (si la suscripción está vigente).
        protected override decimal FactorFueraDeCupo(DateTime hora)
        {
            bool vigente = Suscripcion != null && Suscripcion.EstaVigente(hora);
            return vigente ? 0.5m : 1m;
        }
    }
}
