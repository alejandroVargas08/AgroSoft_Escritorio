using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public class ArchivoBanda
    {
        public string Ruta { get; set; } = string.Empty;
        public string NombreOriginal { get; set; } = string.Empty;
    }

    public class Captura
    {
        public int Id { get; set; }
        public int VueloId { get; set; }
        public string ClaveCaptura { get; set; } = string.Empty;
        public int NumeroCaptura { get; set; }
        public double? AltitudRelativaM { get; set; }
        public string? TomadaEn { get; set; }
        public Ubicacion? Ubicacion { get; set; }
        public Dictionary<string, ArchivoBanda> Archivos { get; set; } = new();
        public bool Completa { get; set; }
        public List<string> BandasFaltantes { get; set; } = new();
    }

    public class ArchivoRechazado
    {
        public string Archivo { get; set; } = string.Empty;
        public string Motivo { get; set; } = string.Empty;
    }

    public class ResultadoCarga
    {
        public int Recibidos { get; set; }
        public int Aceptados { get; set; }
        public List<ArchivoRechazado> Rechazados { get; set; } = new();
        public int CapturasActualizadas { get; set; }
        public int CapturasCompletas { get; set; }
        public int TotalCapturasVuelo { get; set; }
    }

    public class EstadisticasIndice
    {
        public double Promedio { get; set; }
        public double Minimo { get; set; }
        public double Maximo { get; set; }
        public double Desviacion { get; set; }
        public double PixelesValidos { get; set; }
    }

    public class SintesisVuelo
    {
        public string Resumen { get; set; } = string.Empty;
        public List<string> HallazgosPrincipales { get; set; } = new();
        public string ZonasCandidatasSiembra { get; set; } = string.Empty;
        public List<string> Recomendaciones { get; set; } = new();
        public List<string> Advertencias { get; set; } = new();
    }

    public class IaResumen
    {
        public string Estado { get; set; } = string.Empty;
        public int CapturasInterpretadas { get; set; }
        public int CapturasConError { get; set; }
        public SintesisVuelo? Sintesis { get; set; }
        public string? Mensaje { get; set; }
    }

    public class ResumenAnalisis
    {
        public EstadisticasIndice? Ndvi { get; set; }
        public EstadisticasIndice? Ndre { get; set; }
        public EstadisticasIndice? Gndvi { get; set; }
        public EstadisticasIndice? Ndwi { get; set; }
        public Dictionary<string, double>? Cobertura { get; set; }
        public Dictionary<string, double> DistribucionNdvi { get; set; } = new();
        public int CapturasAnalizadas { get; set; }
        public int CapturasCriticas { get; set; }
        public int CapturasOmitidas { get; set; }
        public IaResumen? Ia { get; set; }
    }

    public class Umbrales
    {
        public double SinVegetacion { get; set; } = 0.2;
        public double EstresAlto { get; set; } = 0.4;
        public double Saludable { get; set; } = 0.6;
        public double PorcentajeCritico { get; set; } = 30;
    }

    public class Ubicacion
    {
        public double Latitud { get; set; }
        public double Longitud { get; set; }
    }

    public class HallazgoVisual
    {
        public string Tipo { get; set; } = string.Empty;
        public string Severidad { get; set; } = "MEDIA";
        public string UbicacionEnImagen { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
    }

    public class ZonaSiembra
    {
        public bool HayZonas { get; set; }
        public string Descripcion { get; set; } = string.Empty;
    }

    public class InterpretacionCaptura
    {
        public List<string> CultivosVisibles { get; set; } = new();
        public List<HallazgoVisual> Hallazgos { get; set; } = new();
        public ZonaSiembra? ZonaCandidataSiembra { get; set; }
        public string? Recomendacion { get; set; }
        public string Confianza { get; set; } = "MEDIA";
    }

    public class ResultadoCaptura
    {
        public int Id { get; set; }
        public int AnalisisId { get; set; }
        public int CapturaId { get; set; }
        public Ubicacion? Ubicacion { get; set; }
        public EstadisticasIndice? Ndvi { get; set; }
        public EstadisticasIndice? Ndre { get; set; }
        public EstadisticasIndice? Gndvi { get; set; }
        public EstadisticasIndice? Ndwi { get; set; }
        public Dictionary<string, double> DistribucionNdvi { get; set; } = new();
        public string Clasificacion { get; set; } = "SALUDABLE";
        public bool EsCritica { get; set; }
        public InterpretacionCaptura? InterpretacionIa { get; set; }
    }

    public class Analisis
    {
        public int Id { get; set; }
        public int VueloId { get; set; }
        public string Estado { get; set; } = string.Empty;
        public string? Etapa { get; set; }
        public bool UsarIa { get; set; }
        public string? Contexto { get; set; }
        public int CapturasTotales { get; set; }
        public int CapturasProcesadas { get; set; }
        public int CapturasAInterpretar { get; set; }
        public int CapturasInterpretadas { get; set; }
        public ResumenAnalisis? Resumen { get; set; }
        public string? MensajeError { get; set; }
        public string? IniciadoEn { get; set; }
        public string? FinalizadoEn { get; set; }
        public double Progreso { get; set; }
        public Umbrales? Umbrales { get; set; }
        public bool EnCurso => Estado is "PENDIENTE" or "PROCESANDO";
    }

    public static class AnalisisService
    {
        public static Task<RespuestaApi<Vuelo>> ObtenerVueloAsync(int vueloId) =>
            ApiCliente.GetAsync<Vuelo>($"vuelos/{vueloId}");

        public static Task<RespuestaApi<List<Captura>>> CapturasAsync(int vueloId) =>
            ApiCliente.GetAsync<List<Captura>>($"vuelos/{vueloId}/capturas");

        public static Task<RespuestaApi<List<Analisis>>> AnalisisDelVueloAsync(int vueloId) =>
            ApiCliente.GetAsync<List<Analisis>>($"vuelos/{vueloId}/analisis");

        public static Task<RespuestaApi<Analisis>> ObtenerAnalisisAsync(int analisisId) =>
            ApiCliente.GetAsync<Analisis>($"analisis-vuelo/{analisisId}");

        public static Task<RespuestaApi<Analisis>> SolicitarAsync(int vueloId, bool usarIa, string? contexto,
            double umbralSinVegetacion, double umbralEstresAlto, double umbralSaludable, double porcentajeCritico) =>
            ApiCliente.PostAsync<Analisis>($"vuelos/{vueloId}/analisis",
                new { usarIa, contexto, umbralSinVegetacion, umbralEstresAlto, umbralSaludable, porcentajeCritico });

        public static Task<RespuestaApi<List<ResultadoCaptura>>> ResultadosAsync(int analisisId) =>
            ApiCliente.GetAsync<List<ResultadoCaptura>>($"analisis-vuelo/{analisisId}/resultados");

        public static Task<byte[]?> ImagenAsync(int vueloId, int capturaId, string capa, string banda = "RGB") =>
            ApiCliente.BytesAsync(capa == "RGB"
                ? $"vuelos/{vueloId}/capturas/{capturaId}/imagen?banda={banda}&tamano=completa"
                : $"vuelos/{vueloId}/capturas/{capturaId}/capa?indice={capa}");

        public static Task<byte[]?> MiniaturaAsync(int vueloId, int capturaId, string banda) =>
            ApiCliente.BytesAsync($"vuelos/{vueloId}/capturas/{capturaId}/imagen?banda={banda}&tamano=miniatura");

        public static async Task<RespuestaApi<ResultadoCarga>> SubirAsync(int vueloId, IReadOnlyList<(string Nombre, Stream Datos)> archivos)
        {
            using var formulario = new MultipartFormDataContent();
            foreach (var (nombre, datos) in archivos)
            {
                var contenido = new StreamContent(datos);
                var extension = Path.GetExtension(nombre).ToLowerInvariant();
                contenido.Headers.ContentType = new MediaTypeHeaderValue(extension is ".tif" or ".tiff" ? "image/tiff" : "image/jpeg");
                formulario.Add(contenido, "archivos", nombre);
            }
            return await ApiCliente.PostAsync<ResultadoCarga>($"vuelos/{vueloId}/archivos", formulario);
        }
    }
}
