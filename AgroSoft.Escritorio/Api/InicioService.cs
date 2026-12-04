using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public class PersonaResumen
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
    }

    public class ActividadResumen
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
        public string? Subtipo { get; set; }
        public int LoteId { get; set; }
        public int CultivoId { get; set; }
        public string Estado { get; set; } = string.Empty;
    }

    public class Asignacion
    {
        public int Id { get; set; }
        public string Estado { get; set; } = string.Empty;
        public bool Vencida { get; set; }
        public string? FechaLimite { get; set; }
        public double? HorasTrabajadas { get; set; }
        public PersonaResumen? AsignadoPor { get; set; }
        public ActividadResumen? Actividad { get; set; }
    }

    public class ResumenAprendiz
    {
        public int Id { get; set; }
        public int Vencidas { get; set; }
    }

    public class ProximaFechaLimite
    {
        public int ActividadId { get; set; }
        public string Actividad { get; set; } = string.Empty;
        public int Aprendices { get; set; }
        public string FechaLimite { get; set; } = string.Empty;
        public int DiasRestantes { get; set; }
    }

    public class AprobadasPorSemana
    {
        public string Semana { get; set; } = string.Empty;
        public double Aprobadas { get; set; }
    }

    public class ElementoConId
    {
        public int Id { get; set; }
    }

    public class Notificacion
    {
        public int Id { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Mensaje { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
        public bool Leida { get; set; }
        public string CreadoEn { get; set; } = string.Empty;
    }

    public class SensorDto
    {
        public int Id { get; set; }
        public string? NombreSensor { get; set; }
        public JsonElement Tipo { get; set; }
        public string? Unidad { get; set; }
        public double? UltimoValor { get; set; }
        public string? EstadoConexion { get; set; }
        public double? ValorMinimoSensor { get; set; }
        public double? ValorMaximoSensor { get; set; }
        public int? LoteId { get; set; }

        public int? TipoSensorId { get; set; }
        public string? Protocolo { get; set; }
        public string? EndpointUrl { get; set; }
        public string? MqttTopic { get; set; }
        public bool Activo { get; set; } = true;
        public int? Decimales { get; set; }
        public string? UltimaMedicion { get; set; }
        public string? UltimaVistaEn { get; set; }
        public int? SubLoteId { get; set; }
        public int? CultivoId { get; set; }

        public string Nombre => string.IsNullOrWhiteSpace(NombreSensor) ? "Sensor" : NombreSensor;

        public string Medida
        {
            get
            {
                var texto = Tipo.ValueKind switch
                {
                    JsonValueKind.String => Tipo.GetString() ?? string.Empty,
                    JsonValueKind.Number => Tipo.GetRawText(),
                    _ => string.Empty,
                };
                if (texto.Length == 0) texto = Nombre;
                var v = texto.ToLowerInvariant();
                if (v.Contains("temp")) return "temperatura";
                if (v.Contains("hum") && (v.Contains("suelo") || v.Contains("soil"))) return "humedad_suelo";
                if (v.Contains("hum")) return "humedad";
                if (v.Contains("ph")) return "ph";
                if (v.Contains("uv") || v.Contains("ultraviolet")) return "uv";
                if (v.Contains("lumin") || v.Contains("lux") || v.Contains("luz")) return "luminosidad";
                return "otro";
            }
        }

        public bool EnLinea => string.Equals(EstadoConexion, "conectado", StringComparison.OrdinalIgnoreCase);

        public bool Alerta => EnLinea && UltimoValor is double v &&
            ((ValorMinimoSensor is double min && v < min) || (ValorMaximoSensor is double max && v > max));
    }

    public class Estacion
    {
        public int? LoteId { get; init; }
        public string NombreLote { get; init; } = string.Empty;
        public List<SensorDto> Sensores { get; init; } = new();

        public int EnLinea => Sensores.Count(s => s.EnLinea);
        public int Alertas => Sensores.Count(s => s.Alerta);
        public string Estado => EnLinea == 0 ? "desconectada" : Alertas > 0 ? "alerta" : "conectada";

        public SensorDto? Medida(string tipo) => Sensores.FirstOrDefault(s => s.Medida == tipo);
    }

    public class UsuarioResumen
    {
        public int Id { get; set; }
        public string Estado { get; set; } = string.Empty;
        public string CreadoEn { get; set; } = string.Empty;
    }

    public class ProgramaResumen
    {
        public int Id { get; set; }
        public string Estado { get; set; } = string.Empty;
        public int TotalAprendices { get; set; }
    }

    public class ResumenReporte
    {
        public double ProduccionTotalKg { get; set; }
        public double Ingresos { get; set; }
        public double Egresos { get; set; }
        public double Rentabilidad { get; set; }
        public int UnidadesActivas { get; set; }
    }

    public class FilaFinanzas
    {
        public string Periodo { get; set; } = string.Empty;
        public double Ingresos { get; set; }
        public double Egresos { get; set; }
    }

    public class ReporteGeneral
    {
        public string Periodo { get; set; } = "mensual";
        public ResumenReporte? Resumen { get; set; }
        public List<string> Cultivos { get; set; } = new();
        public List<Dictionary<string, JsonElement>> Produccion { get; set; } = new();
        public List<DistribucionReporte> Distribucion { get; set; } = new();
        public List<FilaFinanzas> Finanzas { get; set; } = new();
    }

    public class IncidenciaResumen
    {
        public int Id { get; set; }
        public string Estado { get; set; } = string.Empty;
    }

    public static class InicioService
    {
        public static Task<RespuestaApi<List<Asignacion>>> MisTareasAsync() =>
            ApiCliente.GetAsync<List<Asignacion>>("mis-tareas");

        public static Task<RespuestaApi<List<Asignacion>>> PorRevisarAsync() =>
            ApiCliente.GetAsync<List<Asignacion>>("asignaciones/por-revisar");

        public static Task<RespuestaApi<List<ResumenAprendiz>>> ResumenAprendicesAsync() =>
            ApiCliente.GetAsync<List<ResumenAprendiz>>("aprendices/resumen");

        public static Task<RespuestaApi<List<ElementoConId>>> NovedadesPendientesAsync() =>
            ApiCliente.GetAsync<List<ElementoConId>>("novedades?estado=pendiente");

        public static Task<RespuestaApi<List<ElementoConId>>> InsumosBajoStockAsync() =>
            ApiCliente.GetAsync<List<ElementoConId>>("inventario/insumos/bajo-stock-minimo");

        public static Task<RespuestaApi<List<ProximaFechaLimite>>> ProximasFechasAsync() =>
            ApiCliente.GetAsync<List<ProximaFechaLimite>>("instructor/panel/proximas-fechas");

        public static Task<RespuestaApi<List<AprobadasPorSemana>>> AprobadasPorSemanaAsync() =>
            ApiCliente.GetAsync<List<AprobadasPorSemana>>("instructor/panel/aprobadas-por-semana");

        public static Task<RespuestaApi<List<Notificacion>>> NotificacionesAsync(int usuarioId) =>
            ApiCliente.GetAsync<List<Notificacion>>($"notificaciones/{usuarioId}");

        public static Task<RespuestaApi<List<SensorDto>>> SensoresAsync() =>
            ApiCliente.GetAsync<List<SensorDto>>("sensores");

        public static Task<RespuestaApi<List<UsuarioResumen>>> UsuariosAsync() =>
            ApiCliente.GetAsync<List<UsuarioResumen>>("usuarios");

        public static Task<RespuestaApi<List<ProgramaResumen>>> ProgramasResumenAsync() =>
            ApiCliente.GetAsync<List<ProgramaResumen>>("programas-formacion/resumen");

        public static Task<RespuestaApi<ReporteGeneral>> ReporteMensualAsync() =>
            ApiCliente.GetAsync<ReporteGeneral>("reportes?periodo=mensual");

        public static Task<RespuestaApi<List<IncidenciaResumen>>> IncidenciasAsync() =>
            ApiCliente.GetAsync<List<IncidenciaResumen>>("incidencias");

        public static List<Estacion> Estaciones(IEnumerable<SensorDto> sensores, IEnumerable<Lote> lotes)
        {
            var nombres = lotes.ToDictionary(l => l.Id, l => l.Nombre);
            return sensores
                .GroupBy(s => s.LoteId)
                .Select(g => new Estacion
                {
                    LoteId = g.Key,
                    NombreLote = g.Key is int id ? (nombres.TryGetValue(id, out var n) ? n : $"Lote {id}") : "Sin lote asignado",
                    Sensores = g.OrderBy(s => s.Nombre, StringComparer.Create(new System.Globalization.CultureInfo("es-CO"), true)).ToList(),
                })
                .OrderBy(e => e.LoteId == null ? 1 : 0)
                .ThenBy(e => e.NombreLote, StringComparer.Create(new System.Globalization.CultureInfo("es-CO"), true))
                .ToList();
        }
    }
}
