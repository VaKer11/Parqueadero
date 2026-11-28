namespace ParqueaderoZonasSuscripciones.Excepciones
{
    // Excepción base del dominio. La capa de API podrá traducir cada subclase
    // a un código HTTP distinto (404, 409, 403, 422...).
    public class ParqueaderoException : Exception
    {
        public ParqueaderoException(string mensaje) : base(mensaje) { }
    }

    public class NoEncontradoException : ParqueaderoException
    {
        public NoEncontradoException(string mensaje) : base(mensaje) { }
    }

    public class SinCupoException : ParqueaderoException
    {
        public SinCupoException(string mensaje) : base(mensaje) { }
    }

    public class VehiculoYaDentroException : ParqueaderoException
    {
        public VehiculoYaDentroException(string mensaje) : base(mensaje) { }
    }

    public class ZonaNoPermitidaException : ParqueaderoException
    {
        public ZonaNoPermitidaException(string mensaje) : base(mensaje) { }
    }

    public class SuscripcionSuspendidaException : ParqueaderoException
    {
        public SuscripcionSuspendidaException(string mensaje) : base(mensaje) { }
    }

    public class RegistroDuplicadoException : ParqueaderoException
    {
        public RegistroDuplicadoException(string mensaje) : base(mensaje) { }
    }

    // La lanza la capa de datos cuando falla SQLite; la API la traduce a un error 500 claro.
    public class PersistenciaException : ParqueaderoException
    {
        public PersistenciaException(string mensaje, Exception? interna = null) : base(mensaje)
        {
            Interna = interna;
        }

        public Exception? Interna { get; }
    }

    public class PlacaRestringidaException : ParqueaderoException
    {
        public PlacaRestringidaException(string mensaje) : base(mensaje) { }
    }

    public class NoAutenticadoException : ParqueaderoException
    {
        public NoAutenticadoException(string mensaje) : base(mensaje) { }
    }

    public class AccesoDenegadoException : ParqueaderoException
    {
        public AccesoDenegadoException(string mensaje) : base(mensaje) { }
    }

    public class LimiteVehiculosException : ParqueaderoException
    {
        public LimiteVehiculosException(string mensaje) : base(mensaje) { }
    }
}
