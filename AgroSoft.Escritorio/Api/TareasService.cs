using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public class ActividadTarea
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
        public string? Subtipo { get; set; }
        public string? Descripcion { get; set; }
    }

    public class TareaAsignada
    {
        public int Id { get; set; }
        public string Estado { get; set; } = string.Empty;
        public bool Vencida { get; set; }
        public string? FechaLimite { get; set; }
        public double? HorasTrabajadas { get; set; }
        public string? ComentarioAprendiz { get; set; }
        public string? ComentarioInstructor { get; set; }
        public string? EntregadaEn { get; set; }
        public string? RevisadaEn { get; set; }
        public PersonaResumen? AsignadoPor { get; set; }
        public PersonaResumen? Aprendiz { get; set; }
        public ActividadTarea? Actividad { get; set; }

        public string NombreActividad => Actividad?.Nombre ?? "Actividad";

        public string NombreAprendiz => Aprendiz == null ? "Aprendiz" : $"{Aprendiz.Nombre} {Aprendiz.Apellido}".Trim();

        public string NombreAsignadoPor => AsignadoPor == null ? "—" : $"{AsignadoPor.Nombre} {AsignadoPor.Apellido}".Trim();
    }

    public class EvidenciaTarea
    {
        public int Id { get; set; }
        public string? Descripcion { get; set; }
        public List<string> Imagenes { get; set; } = new();
    }

    public static class TareasService
    {
        public const long TamanoMaximoFoto = 10 * 1024 * 1024;

        public static Task<RespuestaApi<List<TareaAsignada>>> MisTareasAsync() =>
            ApiCliente.GetAsync<List<TareaAsignada>>("mis-tareas");

        public static Task<RespuestaApi<object>> IniciarAsync(int id) =>
            ApiCliente.PatchAsync<object>($"mis-tareas/{id}/iniciar", new { });

        public static Task<RespuestaApi<object>> EntregarAsync(int id, double horas, string? comentario) =>
            ApiCliente.PatchAsync<object>($"mis-tareas/{id}/entregar", new
            {
                horasTrabajadas = Math.Round(horas, 2),
                comentario = string.IsNullOrWhiteSpace(comentario) ? null : comentario.Trim(),
            });

        public static Task<RespuestaApi<List<TareaAsignada>>> PorRevisarAsync() =>
            ApiCliente.GetAsync<List<TareaAsignada>>("asignaciones/por-revisar");

        public static Task<RespuestaApi<object>> AprobarAsync(int id, string? comentario) =>
            ApiCliente.PatchAsync<object>($"asignaciones/{id}/aprobar", new
            {
                comentario = string.IsNullOrWhiteSpace(comentario) ? null : comentario.Trim(),
            });

        public static Task<RespuestaApi<object>> DevolverAsync(int id, string comentario) =>
            ApiCliente.PatchAsync<object>($"asignaciones/{id}/devolver", new { comentario = comentario.Trim() });

        public static Task<RespuestaApi<List<EvidenciaTarea>>> EvidenciasAsync(int actividadId) =>
            ApiCliente.GetAsync<List<EvidenciaTarea>>($"actividades/{actividadId}/evidencias");

        public static async Task<RespuestaApi<object>> SubirFotoAsync(int actividadId, byte[] bytes, string nombre)
        {
            using var formulario = new MultipartFormDataContent();
            var contenido = new ByteArrayContent(bytes);
            contenido.Headers.ContentType = new MediaTypeHeaderValue(TipoImagen(nombre));
            formulario.Add(contenido, "foto", nombre);
            return await ApiCliente.PostAsync<object>($"actividades/{actividadId}/evidencias/fotos", formulario);
        }

        public static Task<byte[]?> ImagenAsync(string url) => ApiCliente.BytesAsync(UrlImagen(url));

        public static string TipoImagen(string nombre) => Path.GetExtension(nombre).ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg",
        };

        public static string UrlImagen(string url)
        {
            var origen = ApiCliente.Configurado ? new Uri(ApiCliente.UrlBase).GetLeftPart(UriPartial.Authority) : string.Empty;
            if (Uri.TryCreate(url, UriKind.Absolute, out var absoluta) && absoluta.Scheme.StartsWith("http"))
            {
                var indice = absoluta.AbsolutePath.IndexOf("/uploads/", StringComparison.Ordinal);
                return indice >= 0 ? origen + absoluta.AbsolutePath[indice..] : url;
            }
            return origen + (url.StartsWith('/') ? url : "/" + url);
        }
    }
}
