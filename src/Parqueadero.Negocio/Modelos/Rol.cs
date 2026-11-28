namespace ParqueaderoZonasSuscripciones.Modelos
{
    // Roles del personal. El "usuario" del documento de dominio (cliente) no inicia sesión:
    // solo consulta tarifas y su propia suscripción.
    public enum Rol
    {
        Operario,
        Cajero,
        Administrador
    }
}
