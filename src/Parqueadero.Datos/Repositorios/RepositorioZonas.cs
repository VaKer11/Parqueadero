using ParqueaderoZonasSuscripciones.Contratos;
using ParqueaderoZonasSuscripciones.Modelos;

namespace ParqueaderoZonasSuscripciones.Datos.Repositorios
{
    public class RepositorioZonas : RepositorioSqlite, IRepositorioZonas
    {
        public RepositorioZonas(ConexionSqlite conexion) : base(conexion) { }

        public List<Zona> ObtenerTodas()
        {
            return Consultar(conexion =>
            {
                List<Zona> zonas = new List<Zona>();

                using (var comando = conexion.CreateCommand())
                {
                    comando.CommandText =
                        "SELECT Nombre, Nivel, Capacidad, RestriccionAltura, EsZonaMotos FROM Zonas ORDER BY Nivel, Nombre";

                    using (var lector = comando.ExecuteReader())
                    {
                        while (lector.Read())
                        {
                            zonas.Add(new Zona(
                                lector.GetString(0),
                                lector.GetInt32(1),
                                (decimal)lector.GetDouble(2),
                                lector.GetInt32(3) == 1,
                                lector.GetInt32(4) == 1));
                        }
                    }
                }

                return zonas;
            });
        }

        public void Guardar(Zona zona)
        {
            Ejecutar(conexion =>
            {
                using (var comando = conexion.CreateCommand())
                {
                    comando.CommandText = @"
INSERT INTO Zonas (Nombre, Nivel, Capacidad, RestriccionAltura, EsZonaMotos)
VALUES ($nombre, $nivel, $capacidad, $restriccion, $motos)
ON CONFLICT(Nombre) DO UPDATE SET
    Nivel = $nivel, Capacidad = $capacidad,
    RestriccionAltura = $restriccion, EsZonaMotos = $motos";
                    comando.Parameters.AddWithValue("$nombre", zona.Nombre);
                    comando.Parameters.AddWithValue("$nivel", zona.Nivel);
                    comando.Parameters.AddWithValue("$capacidad", (double)zona.Capacidad);
                    comando.Parameters.AddWithValue("$restriccion", Entero(zona.RestriccionAltura));
                    comando.Parameters.AddWithValue("$motos", Entero(zona.EsZonaMotos));
                    comando.ExecuteNonQuery();
                }
            });
        }
    }
}
