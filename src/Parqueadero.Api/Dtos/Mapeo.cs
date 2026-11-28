using ParqueaderoZonasSuscripciones.Modelos;
using ParqueaderoZonasSuscripciones.Servicios;

namespace ParqueaderoZonasSuscripciones.Api.Dtos
{
    // Convierte entidades del dominio en DTOs. Solo copia datos: no toma decisiones de negocio.
    public static class Mapeo
    {
        public static ZonaDto ADto(this Zona zona)
        {
            DateTime ahora = DateTime.Now;
            return new ZonaDto(zona.Nombre, zona.Nivel, zona.Capacidad, zona.EspacioOcupado(),
                zona.PuestosReservados(ahora), zona.EspacioDisponible(ahora),
                zona.RestriccionAltura, zona.EsZonaMotos);
        }

        public static UsuarioDto ADto(this Usuario usuario)
        {
            return new UsuarioDto(usuario.Documento, usuario.Nombre, usuario.Telefono,
                usuario.TipoUsuario.ToString(),
                usuario.Vehiculos.Select(v => v.Placa).ToList(),
                usuario.Suscripcion?.Estado.ToString());
        }

        public static VehiculoDto ADto(this Vehiculo vehiculo)
        {
            return new VehiculoDto(vehiculo.Placa, vehiculo.Tipo.ToString(),
                vehiculo.Propietario.Documento, vehiculo.Propietario.Nombre,
                vehiculo.TieneCondicionEspecial);
        }

        public static SuscripcionDto ADto(this Suscripcion suscripcion)
        {
            return new SuscripcionDto(suscripcion.Titular.Documento, suscripcion.Titular.Nombre,
                suscripcion.Titular.TipoUsuario.ToString(), suscripcion.ZonaAsignada.Nombre,
                suscripcion.FechaInicio, suscripcion.FechaFin, suscripcion.Estado.ToString(),
                suscripcion.CupoGarantizado, suscripcion.ValorPrimerPeriodoEstimado());
        }

        public static TiqueteDto ADto(this Tiquete tiquete)
        {
            // En un tiquete abierto se muestra el valor acumulado hasta este momento.
            decimal valor = tiquete.Estado == EstadoTiquete.Abierto
                ? tiquete.CalcularValor()
                : tiquete.ValorCalculado;

            return new TiqueteDto(tiquete.CodigoId, tiquete.Vehiculo.Placa,
                tiquete.Vehiculo.Tipo.ToString(), tiquete.Vehiculo.Propietario.TipoUsuario.ToString(),
                tiquete.Zona.Nombre, tiquete.HoraIngreso, tiquete.HoraSalida,
                tiquete.Estado.ToString(), valor, tiquete.FormaPago,
                tiquete.OperarioIngreso, tiquete.CajeroSalida, tiquete.MotivoAnulacion);
        }

        public static SalidaDto ADto(this ResultadoSalida resultado)
        {
            return new SalidaDto(resultado.Valor, resultado.SinRegistroDeIngreso,
                resultado.Tiquete?.ADto());
        }

        public static SesionDto ADto(this SesionActiva sesion)
        {
            return new SesionDto(sesion.Token, sesion.NombreUsuario, sesion.NombreCompleto,
                sesion.Rol.ToString(), sesion.Expira);
        }

        public static TarifaDto ADto(this TarifaVehiculo tarifa)
        {
            return new TarifaDto(tarifa.Tipo.ToString(), tarifa.Nombre, tarifa.TarifaPorHora, tarifa.TopeDiario,
                tarifa.TarifaMensual, tarifa.TarifaMensualResidente, tarifa.EspacioQueOcupa);
        }

        public static ConsultaUsuarioDto ADto(this ConsultaUsuario consulta)
        {
            return new ConsultaUsuarioDto(consulta.Usuario.ADto(), consulta.Usuario.Suscripcion?.ADto(),
                consulta.Historial.Select(t => t.ADto()).ToList());
        }

        public static RestriccionDto ADto(this Restriccion restriccion)
        {
            return new RestriccionDto(restriccion.Placa, restriccion.Motivo, restriccion.FechaRegistro,
                restriccion.Resuelta, restriccion.FechaResolucion);
        }

        public static AuditoriaDto ADto(this RegistroAuditoria registro)
        {
            return new AuditoriaDto(registro.Fecha, registro.Actor, registro.Accion, registro.Detalle);
        }

        public static CierreCajaDto ADto(this CierreCaja cierre)
        {
            return new CierreCajaDto(cierre.Cajero, cierre.Fecha, cierre.Turno.ToString(),
                cierre.ValorEsperado, cierre.ValorDeclarado, cierre.Diferencia, cierre.FechaCierre);
        }
    }
}
