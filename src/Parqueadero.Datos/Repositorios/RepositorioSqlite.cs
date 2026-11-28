using System.Globalization;
using Microsoft.Data.Sqlite;
using ParqueaderoZonasSuscripciones.Excepciones;

namespace ParqueaderoZonasSuscripciones.Datos.Repositorios
{
    // Base de los repositorios: abre la conexión, ejecuta la acción, traduce los errores de
    // SQLite a PersistenciaException y SIEMPRE cierra la conexión (try-catch-finally).
    public abstract class RepositorioSqlite
    {
        private readonly ConexionSqlite _conexion;

        protected RepositorioSqlite(ConexionSqlite conexion)
        {
            _conexion = conexion ?? throw new ArgumentNullException(nameof(conexion));
        }

        protected T Consultar<T>(Func<SqliteConnection, T> accion)
        {
            SqliteConnection? conexion = null;

            try
            {
                conexion = _conexion.Abrir();
                return accion(conexion);
            }
            catch (SqliteException ex)
            {
                throw new PersistenciaException("Error al acceder a la base de datos: " + ex.Message, ex);
            }
            finally
            {
                conexion?.Dispose();
            }
        }

        protected void Ejecutar(Action<SqliteConnection> accion)
        {
            Consultar<object?>(conexion =>
            {
                accion(conexion);
                return null;
            });
        }

        // Fechas como texto ISO (yyyy-MM-ddTHH:mm:ss), independiente de la cultura del equipo.
        protected static string TextoDeFecha(DateTime fecha)
        {
            return fecha.ToString("s", CultureInfo.InvariantCulture);
        }

        protected static DateTime FechaDeTexto(string texto)
        {
            return DateTime.ParseExact(texto, "s", CultureInfo.InvariantCulture);
        }

        protected static int Entero(bool valor)
        {
            return valor ? 1 : 0;
        }
    }
}
