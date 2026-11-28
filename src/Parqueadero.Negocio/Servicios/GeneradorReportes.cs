using ParqueaderoZonasSuscripciones.Modelos;

namespace ParqueaderoZonasSuscripciones.Servicios
{
    // Cálculo de los reportes pedidos por el documento de dominio (sección 10)
    // sobre el estado del motor de reglas. No modifica nada.
    public static class GeneradorReportes
    {
        private static readonly string[] Franjas =
        {
            "Madrugada (0:00 - 6:00)", "Mañana (6:00 - 12:00)", "Tarde (12:00 - 18:00)", "Noche (18:00 - 24:00)"
        };

        // 1. Ocupación promedio por zona y por franja horaria.
        // Se toma una muestra cada hora en punto y se promedia el espacio ocupado por franja.
        public static List<FilaOcupacion> OcupacionPromedio(Parqueadero motor, DateTime desde, DateTime hasta,
            DateTime ahora)
        {
            List<FilaOcupacion> filas = new List<FilaOcupacion>();
            DateTime limite = hasta < ahora ? hasta : ahora;

            foreach (Zona zona in motor.Zonas)
            {
                List<Tiquete> tiquetes = zona.Tiquetes.Where(t => t.Estado != EstadoTiquete.Anulado).ToList();
                decimal[] suma = new decimal[Franjas.Length];
                int[] muestras = new int[Franjas.Length];

                for (DateTime instante = desde; instante < limite; instante = instante.AddHours(1))
                {
                    DateTime momento = instante;
                    decimal ocupado = tiquetes
                        .Where(t => t.HoraIngreso <= momento && (!t.HoraSalida.HasValue || t.HoraSalida.Value > momento))
                        .Sum(t => t.Vehiculo.EspacioQueOcupa());

                    int franja = momento.Hour / 6;
                    suma[franja] += ocupado;
                    muestras[franja]++;
                }

                for (int f = 0; f < Franjas.Length; f++)
                {
                    if (muestras[f] == 0)
                        continue;

                    decimal promedio = Math.Round(suma[f] / muestras[f], 1);
                    decimal porcentaje = zona.Capacidad > 0 ? Math.Round(promedio / zona.Capacidad * 100m, 1) : 0m;
                    filas.Add(new FilaOcupacion(zona.Nombre, Franjas[f], promedio, zona.Capacidad, porcentaje));
                }
            }

            return filas;
        }

        // 2. Ingresos de un día, por tipo de vehículo y tipo de usuario.
        public static ResumenIngresosDiarios IngresosDiarios(Parqueadero motor, DateTime dia)
        {
            List<FilaIngresos> filas = motor.Tiquetes
                .Where(t => (t.Estado == EstadoTiquete.Cerrado || t.Estado == EstadoTiquete.CerradoSinTiquete)
                    && t.HoraSalida.HasValue && t.HoraSalida.Value.Date == dia.Date)
                .GroupBy(t => new
                {
                    Vehiculo = t.Vehiculo.Tipo.ToString(),
                    Usuario = t.Vehiculo.Propietario.TipoUsuario.ToString()
                })
                .Select(g => new FilaIngresos(g.Key.Vehiculo, g.Key.Usuario, g.Count(), g.Sum(t => t.ValorCalculado)))
                .ToList();

            // Tiquetes perdidos sin registro de ingreso: no se sabe el tipo de usuario.
            filas.AddRange(motor.SalidasSinRegistro
                .Where(s => s.Fecha.Date == dia.Date)
                .GroupBy(s => s.TipoVehiculo.ToString())
                .Select(g => new FilaIngresos(g.Key, "Sin registro de ingreso", g.Count(), g.Sum(s => s.Valor))));

            filas = filas.OrderBy(f => f.TipoVehiculo).ThenBy(f => f.TipoUsuario).ToList();
            return new ResumenIngresosDiarios(dia.Date, filas.Sum(f => f.Valor), filas);
        }

        // 3. Suscripciones que vencen en los próximos N días (sin contar las canceladas).
        public static List<Suscripcion> SuscripcionesPorVencer(Parqueadero motor, DateTime hoy, int dias)
        {
            return motor.Usuarios
                .Where(u => u.Suscripcion != null)
                .Select(u => u.Suscripcion!)
                .Where(s => s.EstadoForzado != EstadoSuscripcion.Cancelada
                    && s.FechaFin.Date >= hoy.Date && s.FechaFin.Date <= hoy.Date.AddDays(dias))
                .OrderBy(s => s.FechaFin)
                .ToList();
        }

        // 4. Tiquetes cerrados sin tiquete en el mes y su valor.
        public static ResumenSinTiquete SinTiquete(Parqueadero motor, int anio, int mes)
        {
            List<DetalleSinTiquete> detalle = new List<DetalleSinTiquete>();

            detalle.AddRange(motor.Tiquetes
                .Where(t => t.Estado == EstadoTiquete.CerradoSinTiquete && t.HoraSalida.HasValue
                    && t.HoraSalida.Value.Year == anio && t.HoraSalida.Value.Month == mes)
                .Select(t => new DetalleSinTiquete(t.Vehiculo.Placa, t.HoraSalida!.Value, t.ValorCalculado,
                    true, t.DocumentoRetira, t.CajeroSalida)));

            detalle.AddRange(motor.SalidasSinRegistro
                .Where(s => s.Fecha.Year == anio && s.Fecha.Month == mes)
                .Select(s => new DetalleSinTiquete(s.Placa, s.Fecha, s.Valor, false, s.DocumentoRetira, s.Cajero)));

            detalle = detalle.OrderBy(d => d.Fecha).ToList();
            return new ResumenSinTiquete(anio, mes, detalle.Count, detalle.Sum(d => d.Valor), detalle);
        }

        // 5. Vehículos adentro con permanencia superior a N horas.
        public static List<Tiquete> PermanenciaMayorA(Parqueadero motor, DateTime ahora, int horas)
        {
            return motor.TiquetesAdentro()
                .Where(t => (ahora - t.HoraIngreso).TotalHours > horas)
                .OrderBy(t => t.HoraIngreso)
                .ToList();
        }

        // 6. Diferencias de caja por cajero y por turno.
        public static List<CierreCaja> DiferenciasDeCaja(Parqueadero motor, DateTime desde, DateTime hasta)
        {
            return motor.CierresCaja
                .Where(c => c.Fecha >= desde.Date && c.Fecha <= hasta.Date)
                .OrderBy(c => c.Fecha).ThenBy(c => c.Turno).ThenBy(c => c.Cajero)
                .ToList();
        }

        // 7. Rechazos por falta de cupo, para evaluar una ampliación.
        public static ResumenRechazos Rechazos(Parqueadero motor, DateTime desde, DateTime hasta)
        {
            List<RechazoCupo> rechazos = motor.Rechazos
                .Where(r => r.Fecha.Date >= desde.Date && r.Fecha.Date <= hasta.Date)
                .ToList();

            List<FilaRechazos> filas = rechazos
                .GroupBy(r => new { r.Zona, Tipo = r.TipoVehiculo.ToString() })
                .Select(g => new FilaRechazos(g.Key.Zona, g.Key.Tipo, g.Count()))
                .OrderByDescending(f => f.Cantidad)
                .ToList();

            return new ResumenRechazos(desde.Date, hasta.Date, rechazos.Count, filas);
        }
    }
}
