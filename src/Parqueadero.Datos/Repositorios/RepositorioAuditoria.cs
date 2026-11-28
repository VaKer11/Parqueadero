using ParqueaderoZonasSuscripciones.Contratos;
using ParqueaderoZonasSuscripciones.Modelos;

namespace ParqueaderoZonasSuscripciones.Datos.Repositorios
{
    public class RepositorioAuditoria : RepositorioSqlite, IRepositorioAuditoria
    {
        public RepositorioAuditoria(ConexionSqlite conexion) : base(conexion) { }

        // Los registros más recientes primero.
        public List<RegistroAuditoria> ObtenerUltimos(int maximo)
        {
            return Consultar(conexion =>
            {
                List<RegistroAuditoria> registros = new List<RegistroAuditoria>();

                using (var comando = conexion.CreateCommand())
                {
                    comando.CommandText = @"
SELECT Id, Fecha, Actor, Accion, Detalle FROM Auditoria
ORDER BY Fecha DESC, rowid DESC LIMIT $maximo";
                    comando.Parameters.AddWithValue("$maximo", maximo);

                    using (var lector = comando.ExecuteReader())
                    {
                        while (lector.Read())
                        {
                            registros.Add(new RegistroAuditoria(lector.GetString(2), lector.GetString(3),
                                lector.GetString(4), FechaDeTexto(lector.GetString(1)), lector.GetString(0)));
                        }
                    }
                }

                return registros;
            });
        }

        public void Guardar(RegistroAuditoria registro)
        {
            Ejecutar(conexion =>
            {
                using (var comando = conexion.CreateCommand())
                {
                    comando.CommandText = @"
INSERT INTO Auditoria (Id, Fecha, Actor, Accion, Detalle)
VALUES ($id, $fecha, $actor, $accion, $detalle)
ON CONFLICT(Id) DO NOTHING";
                    comando.Parameters.AddWithValue("$id", registro.Id);
                    comando.Parameters.AddWithValue("$fecha", TextoDeFecha(registro.Fecha));
                    comando.Parameters.AddWithValue("$actor", registro.Actor);
                    comando.Parameters.AddWithValue("$accion", registro.Accion);
                    comando.Parameters.AddWithValue("$detalle", registro.Detalle);
                    comando.ExecuteNonQuery();
                }
            });
        }
    }
}
