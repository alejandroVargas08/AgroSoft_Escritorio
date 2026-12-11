using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;

namespace AgroSoft.Escritorio.Mqtt
{
    /// <summary>Una lectura recibida por MQTT. Solo contiene las medidas que llegaron con un número válido.</summary>
    public sealed record LecturaTelemetria(string Topico, DateTime Fecha, IReadOnlyDictionary<string, double> Valores)
    {
        /// <summary>El DHT22 aporta temperatura y humedad; si no llega ninguna de las dos, el sensor falló.</summary>
        public bool TieneDht22 => Valores.ContainsKey("temperatura") || Valores.ContainsKey("humedad");
    }

    /// <summary>
    /// Interpreta el JSON que publica la estación Arduino, por ejemplo
    /// {"temperatura":26.9,"humedad":54.6,"uv":0.0,"suelo":45}.
    /// Si falla el DHT22 solo llegan uv y suelo; los campos ausentes, nulos o no numéricos se ignoran.
    /// Las claves se traducen a los nombres de medida de <see cref="Api.SensorDto.Medida"/>
    /// (el firmware envía "suelo"; en la app esa medida se llama "humedad_suelo").
    /// No se exige fecha en el payload: la lectura se fecha al recibirla.
    /// </summary>
    public static class TelemetriaArduino
    {
        private static readonly Dictionary<string, string> Claves = new(StringComparer.OrdinalIgnoreCase)
        {
            ["temperatura"] = "temperatura",
            ["humedad"] = "humedad",
            ["uv"] = "uv",
            ["suelo"] = "humedad_suelo",
            ["humedad_suelo"] = "humedad_suelo",
        };

        public static LecturaTelemetria? Interpretar(string topico, string payload)
        {
            try
            {
                using var doc = JsonDocument.Parse(payload);
                if (doc.RootElement.ValueKind != JsonValueKind.Object)
                {
                    MqttDiag.Error($"Payload de '{topico}' no es un objeto JSON: {payload}");
                    return null;
                }

                var valores = new Dictionary<string, double>();
                foreach (var propiedad in doc.RootElement.EnumerateObject())
                {
                    if (!Claves.TryGetValue(propiedad.Name, out var medida)) continue;
                    if (Numero(propiedad.Value) is double v) valores[medida] = v;
                }
                if (valores.Count == 0)
                {
                    MqttDiag.Error($"Payload de '{topico}' sin claves reconocidas (temperatura, humedad, uv, suelo): {payload}");
                    return null;
                }
                return new LecturaTelemetria(topico, DateTime.Now, valores);
            }
            catch (JsonException ex)
            {
                MqttDiag.Error($"JSON inválido en '{topico}': {ex.Message} · Payload={payload}");
                return null;
            }
        }

        private static double? Numero(JsonElement valor)
        {
            double v;
            switch (valor.ValueKind)
            {
                case JsonValueKind.Number when valor.TryGetDouble(out v):
                case JsonValueKind.String when double.TryParse(valor.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out v):
                    return double.IsFinite(v) ? v : null;
                default:
                    return null;
            }
        }

        /// <summary>Compara un filtro MQTT (admite + y #) con un tópico concreto.</summary>
        public static bool CoincideTopico(string? filtro, string topico)
        {
            if (string.IsNullOrWhiteSpace(filtro)) return false;
            var f = filtro.Trim().Split('/');
            var t = topico.Split('/');
            for (var i = 0; i < f.Length; i++)
            {
                if (f[i] == "#") return true;
                if (i >= t.Length) return false;
                if (f[i] != "+" && !string.Equals(f[i], t[i], StringComparison.Ordinal)) return false;
            }
            return f.Length == t.Length;
        }
    }
}
