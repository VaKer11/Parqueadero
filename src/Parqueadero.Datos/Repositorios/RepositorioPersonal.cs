using ParqueaderoZonasSuscripciones.Contratos;
using ParqueaderoZonasSuscripciones.Modelos;

namespace ParqueaderoZonasSuscripciones.Datos.Repositorios
{
    public class RepositorioPersonal : RepositorioSqlite, IRepositorioPersonal
    {
        public RepositorioPersonal(ConexionSqlite conexion) : base(conexion) { }

        public List<CuentaPersonal> ObtenerTodas()
        {
            return Consultar(conexion =>
            {
                List<CuentaPersonal> cuentas = new List<CuentaPersonal>();

                using (var comando = conexion.CreateCommand())
                {
                    comando.CommandText =
                        "SELECT NombreUsuario, NombreCompleto, Rol, ClaveHash, Sal FROM Personal ORDER BY NombreUsuario";

                    using (var lector = comando.ExecuteReader())
                    {
                        while (lector.Read())
                        {
                            cuentas.Add(CuentaPersonal.Restaurar(lector.GetString(0), lector.GetString(1),
                                Enum.Parse<Rol>(lector.GetString(2)), lector.GetString(3), lector.GetString(4)));
                        }
                    }
                }

                return cuentas;
            });
        }

        public void Guardar(CuentaPersonal cuenta)
        {
            Ejecutar(conexion =>
            {
                using (var comando = conexion.CreateCommand())
                {
                    comando.CommandText = @"
INSERT INTO Personal (NombreUsuario, NombreCompleto, Rol, ClaveHash, Sal)
VALUES ($usuario, $nombre, $rol, $hash, $sal)
ON CONFLICT(NombreUsuario) DO UPDATE SET
    NombreCompleto = $nombre, Rol = $rol, ClaveHash = $hash, Sal = $sal";
                    comando.Parameters.AddWithValue("$usuario", cuenta.NombreUsuario);
                    comando.Parameters.AddWithValue("$nombre", cuenta.NombreCompleto);
                    comando.Parameters.AddWithValue("$rol", cuenta.Rol.ToString());
                    comando.Parameters.AddWithValue("$hash", cuenta.ClaveHash);
                    comando.Parameters.AddWithValue("$sal", cuenta.Sal);
                    comando.ExecuteNonQuery();
                }
            });
        }
    }
}
