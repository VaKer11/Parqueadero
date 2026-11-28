using ParqueaderoZonasSuscripciones.Contratos;
using ParqueaderoZonasSuscripciones.Modelos;

namespace ParqueaderoZonasSuscripciones.Datos.Repositorios
{
    public class RepositorioRestricciones : RepositorioSqlite, IRepositorioRestricciones
    {
        public RepositorioRestricciones(ConexionSqlite conexion) : base(conexion) { }

        public List<Restriccion> ObtenerTodas()
        {
            return Consultar(conexion =>
            {
                List<Restriccion> restricciones = new List<Restriccion>();

                using (var comando = conexion.CreateCommand())
                {
                    comando.CommandText = @"
SELECT Id, Placa, Motivo, FechaRegistro, Resuelta, FechaResolucion
FROM Restricciones ORDER BY FechaRegistro";

                    using (var lector = comando.ExecuteReader())
                    {
                        while (lector.Read())
                        {
                            DateTime? resolucion = lector.IsDBNull(5) ? null : FechaDeTexto(lector.GetString(5));
                            restricciones.Add(new Restriccion(lector.GetString(1), lector.GetString(2),
                                FechaDeTexto(lector.GetString(3)), lector.GetString(0),
                                lector.GetInt32(4) == 1, resolucion));
                        }
                    }
                }

                return restricciones;
            });
        }

        public void Guardar(Restriccion restriccion)
        {
            Ejecutar(conexion =>
            {
                using (var comando = conexion.CreateCommand())
                {
                    comando.CommandText = @"
INSERT INTO Restricciones (Id, Placa, Motivo, FechaRegistro, Resuelta, FechaResolucion)
VALUES ($id, $placa, $motivo, $registro, $resuelta, $resolucion)
ON CONFLICT(Id) DO UPDATE SET Resuelta = $resuelta, FechaResolucion = $resolucion";
                    comando.Parameters.AddWithValue("$id", restriccion.Id);
                    comando.Parameters.AddWithValue("$placa", restriccion.Placa);
                    comando.Parameters.AddWithValue("$motivo", restriccion.Motivo);
                    comando.Parameters.AddWithValue("$registro", TextoDeFecha(restriccion.FechaRegistro));
                    comando.Parameters.AddWithValue("$resuelta", Entero(restriccion.Resuelta));
                    comando.Parameters.AddWithValue("$resolucion",
                        restriccion.FechaResolucion.HasValue
                            ? TextoDeFecha(restriccion.FechaResolucion.Value)
                            : (object)DBNull.Value);
                    comando.ExecuteNonQuery();
                }
            });
        }
    }
}
