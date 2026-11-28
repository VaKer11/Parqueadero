using ParqueaderoZonasSuscripciones.Modelos;

namespace ParqueaderoZonasSuscripciones.Contratos
{
    // Contratos que define la capa de negocio y que implementa la capa de datos.
    // El negocio solo conoce estas interfaces: nunca sabe que por debajo hay SQLite.

    public interface IRepositorioZonas
    {
        List<Zona> ObtenerTodas();
        void Guardar(Zona zona);
    }

    public interface IRepositorioUsuarios
    {
        List<Usuario> ObtenerTodos();
        void Guardar(Usuario usuario);
    }

    public interface IRepositorioVehiculos
    {
        List<Vehiculo> ObtenerTodos(IReadOnlyDictionary<string, Usuario> usuariosPorDocumento);
        void Guardar(Vehiculo vehiculo);
    }

    public interface IRepositorioSuscripciones
    {
        List<Suscripcion> ObtenerTodas(IReadOnlyDictionary<string, Usuario> usuariosPorDocumento,
            IReadOnlyDictionary<string, Zona> zonasPorNombre);
        void Guardar(Suscripcion suscripcion);
    }

    public interface IRepositorioTiquetes
    {
        List<Tiquete> ObtenerTodos(IReadOnlyDictionary<string, Vehiculo> vehiculosPorPlaca,
            IReadOnlyDictionary<string, Zona> zonasPorNombre);
        void Guardar(Tiquete tiquete);
        long UltimoConsecutivo();
    }

    public interface IRepositorioRestricciones
    {
        List<Restriccion> ObtenerTodas();
        void Guardar(Restriccion restriccion);
    }

    public interface IRepositorioSalidasSinRegistro
    {
        List<SalidaSinRegistro> ObtenerTodas();
        void Guardar(SalidaSinRegistro salida);
    }

    public interface IRepositorioRechazos
    {
        List<RechazoCupo> ObtenerTodos();
        void Guardar(RechazoCupo rechazo);
    }

    public interface IRepositorioCierresCaja
    {
        List<CierreCaja> ObtenerTodos();
        void Guardar(CierreCaja cierre);
    }

    public interface IRepositorioAuditoria
    {
        List<RegistroAuditoria> ObtenerUltimos(int maximo);
        void Guardar(RegistroAuditoria registro);
    }

    public interface IRepositorioPersonal
    {
        List<CuentaPersonal> ObtenerTodas();
        void Guardar(CuentaPersonal cuenta);
    }
}
