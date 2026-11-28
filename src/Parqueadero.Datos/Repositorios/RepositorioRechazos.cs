using ParqueaderoZonasSuscripciones.Contratos;
using ParqueaderoZonasSuscripciones.Modelos;

namespace ParqueaderoZonasSuscripciones.Datos.Repositorios
{
    public class RepositorioRechazos : RepositorioSqlite, IRepositorioRechazos
    {
        public RepositorioRechazos(ConexionSqlite conexion) : base(conexion) { }

        public List<RechazoCupo> ObtenerTodos()
        {
            return Consultar(conexion =>
            {
                List<RechazoCupo> rechazos = new List<RechazoCupo>();

                using (var comando = conexion.CreateCommand())
                {
                    comando.CommandText = "SELECT Id, Fecha, Placa, TipoVehiculo, Zona FROM Rechazos ORDER BY Fecha";

                    using (var lector = comando.ExecuteReader())
                    {
                        while (lector.Read())
                        {
                            rechazos.Add(new RechazoCupo(lector.GetString(2),
                                Enum.Parse<TipoVehiculo>(lector.GetString(3)), lector.GetString(4),
                                FechaDeTexto(lector.GetString(1)), lector.GetString(0)));
                        }
                    }
                }

                return rechazos;
            });
        }

        public void Guardar(RechazoCupo rechazo)
        {
            Ejecutar(conexion =>
            {
                using (var comando = conexion.CreateCommand())
                {
                    comando.CommandText = @"
INSERT INTO Rechazos (Id, Fecha, Placa, TipoVehiculo, Zona)
VALUES ($id, $fecha, $placa, $tipo, $zona)
ON CONFLICT(Id) DO NOTHING";
                    comando.Parameters.AddWithValue("$id", rechazo.Id);
                    comando.Parameters.AddWithValue("$fecha", TextoDeFecha(rechazo.Fecha));
                    comando.Parameters.AddWithValue("$placa", rechazo.Placa);
                    comando.Parameters.AddWithValue("$tipo", rechazo.TipoVehiculo.ToString());
                    comando.Parameters.AddWithValue("$zona", rechazo.Zona);
                    comando.ExecuteNonQuery();
                }
            });
        }
    }
}
