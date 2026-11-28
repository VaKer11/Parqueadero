using ParqueaderoZonasSuscripciones.Contratos;
using ParqueaderoZonasSuscripciones.Excepciones;
using ParqueaderoZonasSuscripciones.Modelos;

namespace ParqueaderoZonasSuscripciones.Datos.Repositorios
{
    public class RepositorioSuscripciones : RepositorioSqlite, IRepositorioSuscripciones
    {
        public RepositorioSuscripciones(ConexionSqlite conexion) : base(conexion) { }

        public List<Suscripcion> ObtenerTodas(IReadOnlyDictionary<string, Usuario> usuariosPorDocumento,
            IReadOnlyDictionary<string, Zona> zonasPorNombre)
        {
            return Consultar(conexion =>
            {
                List<Suscripcion> suscripciones = new List<Suscripcion>();

                using (var comando = conexion.CreateCommand())
                {
                    comando.CommandText = @"
SELECT DocumentoTitular, ZonaNombre, FechaInicio, FechaFin, CupoGarantizado, EstadoForzado
FROM Suscripciones ORDER BY DocumentoTitular";

                    using (var lector = comando.ExecuteReader())
                    {
                        while (lector.Read())
                        {
                            if (!usuariosPorDocumento.TryGetValue(lector.GetString(0), out Usuario? titular)
                                || !zonasPorNombre.TryGetValue(lector.GetString(1), out Zona? zona))
                                throw new PersistenciaException("Hay una suscripción guardada con titular o zona inválidos.");

                            // El constructor enlaza la suscripción con el titular y con la zona.
                            Suscripcion suscripcion = new Suscripcion(titular,
                                FechaDeTexto(lector.GetString(2)), FechaDeTexto(lector.GetString(3)),
                                zona, lector.GetInt32(4) == 1);

                            if (!lector.IsDBNull(5))
                                suscripcion.RestaurarEstadoForzado(Enum.Parse<EstadoSuscripcion>(lector.GetString(5)));

                            suscripciones.Add(suscripcion);
                        }
                    }
                }

                return suscripciones;
            });
        }

        public void Guardar(Suscripcion suscripcion)
        {
            Ejecutar(conexion =>
            {
                using (var comando = conexion.CreateCommand())
                {
                    comando.CommandText = @"
INSERT INTO Suscripciones (DocumentoTitular, ZonaNombre, FechaInicio, FechaFin, CupoGarantizado, EstadoForzado)
VALUES ($titular, $zona, $inicio, $fin, $cupo, $estado)
ON CONFLICT(DocumentoTitular) DO UPDATE SET
    ZonaNombre = $zona, FechaInicio = $inicio, FechaFin = $fin,
    CupoGarantizado = $cupo, EstadoForzado = $estado";
                    comando.Parameters.AddWithValue("$titular", suscripcion.Titular.Documento);
                    comando.Parameters.AddWithValue("$zona", suscripcion.ZonaAsignada.Nombre);
                    comando.Parameters.AddWithValue("$inicio", TextoDeFecha(suscripcion.FechaInicio));
                    comando.Parameters.AddWithValue("$fin", TextoDeFecha(suscripcion.FechaFin));
                    comando.Parameters.AddWithValue("$cupo", Entero(suscripcion.CupoGarantizado));
                    comando.Parameters.AddWithValue("$estado",
                        suscripcion.EstadoForzado.HasValue
                            ? suscripcion.EstadoForzado.Value.ToString()
                            : (object)DBNull.Value);
                    comando.ExecuteNonQuery();
                }
            });
        }
    }
}
