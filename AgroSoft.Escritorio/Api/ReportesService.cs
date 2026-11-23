using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public class DistribucionReporte
    {
        public string Name { get; set; } = string.Empty;
        public double Value { get; set; }
    }

    public static class ReportesService
    {
        public static Task<RespuestaApi<ReporteGeneral>> ObtenerAsync(string periodo) =>
            ApiCliente.GetAsync<ReporteGeneral>($"reportes?periodo={periodo}");

        public static string Etiqueta(Dictionary<string, JsonElement> fila) =>
            fila.TryGetValue("periodo", out var e) && e.ValueKind == JsonValueKind.String ? e.GetString() ?? string.Empty : string.Empty;

        public static double Valor(Dictionary<string, JsonElement> fila, string clave)
        {
            if (!fila.TryGetValue(clave, out var e)) return 0;
            if (e.ValueKind == JsonValueKind.Number) return e.GetDouble();
            if (e.ValueKind == JsonValueKind.String &&
                double.TryParse(e.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var n)) return n;
            return 0;
        }
    }
}