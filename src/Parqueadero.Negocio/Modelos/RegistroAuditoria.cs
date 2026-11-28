namespace ParqueaderoZonasSuscripciones.Modelos
{
    // Rastro de las acciones sensibles: anulaciones, abandonos, cargas manuales,
    // restricciones, salidas sin registro, novedades y cierres de caja.
    public class RegistroAuditoria
    {
        public string Id { get; private set; }
        public DateTime Fecha { get; private set; }
        public string Actor { get; private set; }
        public string Accion { get; private set; }
        public string Detalle { get; private set; }

        public RegistroAuditoria(string actor, string accion, string detalle, DateTime? fecha = null, string? id = null)
        {
            Id = id ?? Guid.NewGuid().ToString("N");
            Fecha = fecha ?? DateTime.Now;
            Actor = string.IsNullOrWhiteSpace(actor) ? "sistema" : actor.Trim();
            Accion = accion;
            Detalle = detalle ?? "";
        }
    }
}
