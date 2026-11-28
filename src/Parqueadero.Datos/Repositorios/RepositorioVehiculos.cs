using ParqueaderoZonasSuscripciones.Contratos;
using ParqueaderoZonasSuscripciones.Excepciones;
using ParqueaderoZonasSuscripciones.Modelos;

namespace ParqueaderoZonasSuscripciones.Datos.Repositorios
{
    public class RepositorioVehiculos : RepositorioSqlite, IRepositorioVehiculos
    {
        public RepositorioVehiculos(ConexionSqlite conexion) : base(conexion) { }

        public List<Vehiculo> ObtenerTodos(IReadOnlyDictionary<string, Usuario> usuariosPorDocumento)
        {
            return Consultar(conexion =>
            {
                List<Vehiculo> vehiculos = new List<Vehiculo>();

                using (var comando = conexion.CreateCommand())
                {
                    comando.CommandText =
                        "SELECT Placa, Tipo, DocumentoPropietario, TieneCondicionEspecial FROM Vehiculos ORDER BY Placa";

                    using (var lector = comando.ExecuteReader())
                    {
                        while (lector.Read())
                        {
                            string documento = lector.GetString(2);
                            if (!usuariosPorDocumento.TryGetValue(documento, out Usuario? propietario))
                                throw new PersistenciaException("Hay un vehículo guardado sin propietario válido: " + lector.GetString(0));

                            TipoVehiculo tipo = Enum.Parse<TipoVehiculo>(lector.GetString(1));
                            vehiculos.Add(Vehiculo.Crear(tipo, lector.GetString(0), propietario,
                                lector.GetInt32(3) == 1));
                        }
                    }
                }

                return vehiculos;
            });
        }

        public void Guardar(Vehiculo vehiculo)
        {
            Ejecutar(conexion =>
            {
                using (var comando = conexion.CreateCommand())
                {
                    comando.CommandText = @"
INSERT INTO Vehiculos (Placa, Tipo, DocumentoPropietario, TieneCondicionEspecial)
VALUES ($placa, $tipo, $propietario, $condicion)
ON CONFLICT(Placa) DO UPDATE SET
    Tipo = $tipo, DocumentoPropietario = $propietario, TieneCondicionEspecial = $condicion";
                    comando.Parameters.AddWithValue("$placa", vehiculo.Placa);
                    comando.Parameters.AddWithValue("$tipo", vehiculo.Tipo.ToString());
                    comando.Parameters.AddWithValue("$propietario", vehiculo.Propietario.Documento);
                    comando.Parameters.AddWithValue("$condicion", Entero(vehiculo.TieneCondicionEspecial));
                    comando.ExecuteNonQuery();
                }
            });
        }
    }
}
