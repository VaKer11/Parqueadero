using ParqueaderoZonasSuscripciones.Contratos;
using ParqueaderoZonasSuscripciones.Modelos;

namespace ParqueaderoZonasSuscripciones.Datos.Repositorios
{
    public class RepositorioCierresCaja : RepositorioSqlite, IRepositorioCierresCaja
    {
        public RepositorioCierresCaja(ConexionSqlite conexion) : base(conexion) { }

        public List<CierreCaja> ObtenerTodos()
        {
            return Consultar(conexion =>
            {
                List<CierreCaja> cierres = new List<CierreCaja>();

                using (var comando = conexion.CreateCommand())
                {
                    comando.CommandText = @"
SELECT Id, Cajero, Fecha, Turno, ValorEsperado, ValorDeclarado, FechaCierre
FROM CierresCaja ORDER BY Fecha, Turno";

                    using (var lector = comando.ExecuteReader())
                    {
                        while (lector.Read())
                        {
                            cierres.Add(new CierreCaja(lector.GetString(1), FechaDeTexto(lector.GetString(2)),
                                Enum.Parse<Turno>(lector.GetString(3)), (decimal)lector.GetDouble(4),
                                (decimal)lector.GetDouble(5), FechaDeTexto(lector.GetString(6)), lector.GetString(0)));
                        }
                    }
                }

                return cierres;
            });
        }

        public void Guardar(CierreCaja cierre)
        {
            Ejecutar(conexion =>
            {
                using (var comando = conexion.CreateCommand())
                {
                    comando.CommandText = @"
INSERT INTO CierresCaja (Id, Cajero, Fecha, Turno, ValorEsperado, ValorDeclarado, FechaCierre)
VALUES ($id, $cajero, $fecha, $turno, $esperado, $declarado, $cierre)
ON CONFLICT(Id) DO NOTHING";
                    comando.Parameters.AddWithValue("$id", cierre.Id);
                    comando.Parameters.AddWithValue("$cajero", cierre.Cajero);
                    comando.Parameters.AddWithValue("$fecha", TextoDeFecha(cierre.Fecha));
                    comando.Parameters.AddWithValue("$turno", cierre.Turno.ToString());
                    comando.Parameters.AddWithValue("$esperado", (double)cierre.ValorEsperado);
                    comando.Parameters.AddWithValue("$declarado", (double)cierre.ValorDeclarado);
                    comando.Parameters.AddWithValue("$cierre", TextoDeFecha(cierre.FechaCierre));
                    comando.ExecuteNonQuery();
                }
            });
        }
    }
}
