namespace ParqueaderoZonasSuscripciones.Servicios
{
    // Contrato para generar el consecutivo de los tiquetes. Parqueadero depende de esta
    // interfaz y no de una clase concreta: se puede cambiar el generador (por ejemplo,
    // por uno que lea el último número de la base de datos) sin tocar la lógica de ingreso.
    public interface IGeneradorCodigos
    {
        string SiguienteCodigoTiquete();
    }
}
