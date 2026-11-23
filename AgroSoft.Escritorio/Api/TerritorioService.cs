using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public class Punto
    {
        public double Lat { get; set; }
        public double Lng { get; set; }

        public Punto()
        {
        }

        public Punto(double lat, double lng)
        {
            Lat = lat;
            Lng = lng;
        }
    }

    public class Lote
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public double AreaM2 { get; set; }
        public double AreaHa { get; set; }
        public Punto? Centroide { get; set; }
        public List<Punto> Vertices { get; set; } = new();
        public int CantidadVertices { get; set; }
        public string? Descripcion { get; set; }
        public string Estado { get; set; } = "activo";
        public int? ProgramaFormacionId { get; set; }
    }

    public class SubLote
    {
        public int Id { get; set; }
        public int LoteId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public double AreaM2 { get; set; }
        public double AreaHa { get; set; }
        public Punto? Centroide { get; set; }
        public List<Punto> Vertices { get; set; } = new();
        public string? Descripcion { get; set; }
        public string Estado { get; set; } = "activo";
    }

    public class ProgramaFormacion
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Ficha { get; set; } = string.Empty;

        public string Etiqueta => $"{Nombre} — Ficha {Ficha}";
    }

    public class MejorCultivo
    {
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public double Puntaje { get; set; }
    }

    public class ResumenEvaluacion
    {
        public int Id { get; set; }
        public int? LoteId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public MejorCultivo? MejorCultivo { get; set; }
        public string CreadoEn { get; set; } = string.Empty;
    }

    public static class PermisosTerreno
    {
        public const string GestionarLotes = "lotes.gestionar";
        public const string Evaluar = "terreno.evaluar";
        public const string Ver = "terreno.ver";
    }

    public static class Geo
    {
        private const double MetrosPorGradoLat = 110540;
        private const double MetrosPorGradoLng = 111320;

        public static Punto Centroide(IReadOnlyList<Punto> vertices) =>
            new(vertices.Average(v => v.Lat), vertices.Average(v => v.Lng));

        public static double AreaM2(IReadOnlyList<Punto> vertices)
        {
            if (vertices.Count < 3) return 0;
            var origen = Centroide(vertices);
            var cosLat = Math.Cos(origen.Lat * Math.PI / 180);
            var locales = vertices
                .Select(p => ((p.Lng - origen.Lng) * MetrosPorGradoLng * cosLat, (p.Lat - origen.Lat) * MetrosPorGradoLat))
                .ToList();
            var doble = 0.0;
            for (var i = 0; i < locales.Count; i++)
            {
                var a = locales[i];
                var b = locales[(i + 1) % locales.Count];
                doble += a.Item1 * b.Item2 - b.Item1 * a.Item2;
            }
            return Math.Abs(doble) / 2;
        }
    }

    public static class TerritorioService
    {
        public static Task<RespuestaApi<List<Lote>>> ListarLotesAsync() =>
            ApiCliente.GetAsync<List<Lote>>("territorio/lotes");

        public static Task<RespuestaApi<List<SubLote>>> SublotesDeLoteAsync(int loteId) =>
            ApiCliente.GetAsync<List<SubLote>>($"territorio/sublotes/por-lote/{loteId}");

        public static async Task<(List<Lote> Lotes, List<SubLote> Sublotes, string? Error)> CargarTodoAsync()
        {
            var r = await ListarLotesAsync();
            if (!r.Ok) return (new List<Lote>(), new List<SubLote>(), string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo cargar el territorio" : r.Mensaje);
            var lotes = r.Dato ?? new List<Lote>();
            var tareas = lotes.Select(l => SublotesDeLoteAsync(l.Id)).ToList();
            var respuestas = await Task.WhenAll(tareas);
            var sublotes = respuestas.SelectMany(x => x.Dato ?? new List<SubLote>()).ToList();
            var fallo = respuestas.FirstOrDefault(x => !x.Ok);
            return (lotes, sublotes, fallo == null ? null : $"No se pudieron cargar los sublotes. {fallo.Mensaje}");
        }

        public static Task<RespuestaApi<Lote>> CrearLoteAsync(string nombre, List<Punto> vertices, string? descripcion, int? programaFormacionId) =>
            ApiCliente.PostAsync<Lote>("territorio/lotes", new
            {
                nombre,
                vertices,
                centroide = Geo.Centroide(vertices),
                areaM2 = Math.Round(Geo.AreaM2(vertices)),
                descripcion,
                programaFormacionId,
            });

        public static Task<RespuestaApi<SubLote>> CrearSubloteAsync(int loteId, string nombre, List<Punto> vertices, string? descripcion) =>
            ApiCliente.PostAsync<SubLote>("territorio/sublotes", new
            {
                loteId,
                nombre,
                vertices,
                centroide = Geo.Centroide(vertices),
                areaM2 = Math.Round(Geo.AreaM2(vertices)),
                descripcion,
            });

        public static Task<RespuestaApi<object>> ActualizarAsync(bool esSublote, int id, string nombre, string descripcion, List<Punto>? vertices)
        {
            var cuerpo = new
            {
                nombre,
                descripcion,
                vertices,
                centroide = vertices == null ? null : Geo.Centroide(vertices),
                areaM2 = vertices == null ? (double?)null : Math.Round(Geo.AreaM2(vertices)),
            };
            return ApiCliente.PatchAsync<object>(esSublote ? $"territorio/sublotes/{id}" : $"territorio/lotes/{id}", cuerpo);
        }

        public static Task<RespuestaApi<List<ProgramaFormacion>>> ProgramasAsignablesAsync() =>
            ApiCliente.GetAsync<List<ProgramaFormacion>>("mi-acceso/programas");

        public static Task<RespuestaApi<List<ResumenEvaluacion>>> EvaluacionesAsync(int loteId) =>
            ApiCliente.GetAsync<List<ResumenEvaluacion>>($"diseno-terreno/evaluaciones?loteId={loteId}");

        public static Task<RespuestaApi<ResumenEvaluacion>> EvaluarLoteAsync(int loteId) =>
            ApiCliente.PostAsync<ResumenEvaluacion>("diseno-terreno/evaluaciones", new { loteId });

        public static Task<RespuestaApi<ResumenEvaluacion>> EvaluarPoligonoAsync(List<Punto> poligono, string nombre) =>
            ApiCliente.PostAsync<ResumenEvaluacion>("diseno-terreno/evaluaciones", new { poligono, nombre });
    }
}
