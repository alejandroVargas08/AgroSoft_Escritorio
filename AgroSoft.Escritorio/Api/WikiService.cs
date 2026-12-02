using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public class EpaWiki
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string TipoEpa { get; set; } = "ENFERMEDAD";
        public string Descripcion { get; set; } = string.Empty;
        public string Sintomas { get; set; } = string.Empty;
        public string ManejoYControl { get; set; } = string.Empty;
        public List<int>? MesesProbables { get; set; }
        public List<string>? Temporadas { get; set; }
        public string? NotasEstacionalidad { get; set; }
        public List<string>? FotosSintomas { get; set; }
        public List<string>? FotosGenerales { get; set; }
        public List<string>? Etiquetas { get; set; }
        public List<CultivoSusceptibleWiki>? CultivosSusceptibles { get; set; }
        public int CreadoPorUsuarioId { get; set; }
    }

    public class CultivoSusceptibleWiki
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
    }

    public class CatalogoWiki
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string? TipoEpaEnum { get; set; }
    }

    public static class WikiService
    {
        public const string RutaEpas = "epas";
        public const string RutaTiposEpa = "wiki-tipo-epa";
        public const string RutaTiposCultivo = "tipos-cultivos-wiki";

        private static JsonElement Desenvolver(JsonElement e) =>
            e.ValueKind == JsonValueKind.Object && e.TryGetProperty("props", out var p) ? p : e;

        private static async Task<RespuestaApi<List<T>>> ListarAsync<T>(string ruta) where T : class
        {
            var r = await ApiCliente.GetAsync<List<JsonElement>>(ruta);
            if (!r.Ok) return RespuestaApi<List<T>>.Falla(r.Mensaje, r.Estado);
            try
            {
                var lista = (r.Dato ?? new List<JsonElement>())
                    .Select(e => Desenvolver(e).Deserialize<T>(ApiCliente.Json))
                    .Where(x => x != null)
                    .Select(x => x!)
                    .ToList();
                return RespuestaApi<List<T>>.Exito(lista, r.Estado);
            }
            catch (JsonException)
            {
                return RespuestaApi<List<T>>.Falla("El servidor respondió con datos que no se entienden.", r.Estado);
            }
        }

        public static Task<RespuestaApi<List<EpaWiki>>> EpasAsync() => ListarAsync<EpaWiki>(RutaEpas);

        public static Task<RespuestaApi<object>> CrearEpaAsync(object datos) =>
            ApiCliente.PostAsync<object>(RutaEpas, datos);

        public static Task<RespuestaApi<object>> ActualizarEpaAsync(int id, object datos) =>
            ApiCliente.PatchAsync<object>($"{RutaEpas}/{id}", datos);

        public static Task<RespuestaApi<object>> EliminarEpaAsync(int id) =>
            ApiCliente.DeleteAsync<object>($"{RutaEpas}/{id}");

        public static Task<RespuestaApi<List<CatalogoWiki>>> CatalogoAsync(string ruta) => ListarAsync<CatalogoWiki>(ruta);

        public static Task<RespuestaApi<object>> CrearCatalogoAsync(string ruta, object datos) =>
            ApiCliente.PostAsync<object>(ruta, datos);

        public static Task<RespuestaApi<object>> ActualizarCatalogoAsync(string ruta, int id, object datos) =>
            ApiCliente.PatchAsync<object>($"{ruta}/{id}", datos);

        public static Task<RespuestaApi<object>> EliminarCatalogoAsync(string ruta, int id) =>
            ApiCliente.DeleteAsync<object>($"{ruta}/{id}");
    }
}
