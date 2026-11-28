using ParqueaderoZonasSuscripciones.Contratos;
using ParqueaderoZonasSuscripciones.Modelos;

namespace ParqueaderoZonasSuscripciones.Datos.Repositorios
{
    public class RepositorioUsuarios : RepositorioSqlite, IRepositorioUsuarios
    {
        public RepositorioUsuarios(ConexionSqlite conexion) : base(conexion) { }

        public List<Usuario> ObtenerTodos()
        {
            return Consultar(conexion =>
            {
                List<Usuario> usuarios = new List<Usuario>();

                using (var comando = conexion.CreateCommand())
                {
                    comando.CommandText = "SELECT Documento, Nombre, Telefono, Tipo FROM Usuarios ORDER BY Nombre";

                    using (var lector = comando.ExecuteReader())
                    {
                        while (lector.Read())
                        {
                            TipoUsuario tipo = Enum.Parse<TipoUsuario>(lector.GetString(3));
                            usuarios.Add(Usuario.Crear(lector.GetString(0), lector.GetString(1),
                                lector.GetString(2), tipo));
                        }
                    }
                }

                return usuarios;
            });
        }

        public void Guardar(Usuario usuario)
        {
            Ejecutar(conexion =>
            {
                using (var comando = conexion.CreateCommand())
                {
                    comando.CommandText = @"
INSERT INTO Usuarios (Documento, Nombre, Telefono, Tipo)
VALUES ($documento, $nombre, $telefono, $tipo)
ON CONFLICT(Documento) DO UPDATE SET
    Nombre = $nombre, Telefono = $telefono, Tipo = $tipo";
                    comando.Parameters.AddWithValue("$documento", usuario.Documento);
                    comando.Parameters.AddWithValue("$nombre", usuario.Nombre);
                    comando.Parameters.AddWithValue("$telefono", usuario.Telefono);
                    comando.Parameters.AddWithValue("$tipo", usuario.TipoUsuario.ToString());
                    comando.ExecuteNonQuery();
                }
            });
        }
    }
}
