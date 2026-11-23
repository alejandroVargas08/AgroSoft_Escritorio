using System.Collections.Generic;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public class Dron
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Modelo { get; set; } = string.Empty;
        public string? NumeroSerie { get; set; }
        public string TipoCamara { get; set; } = "RGB";
        public bool TieneRtk { get; set; }
        public bool Activo { get; set; }
    }

    public class ResumenUltimoAnalisis
    {
        public int Id { get; set; }
        public string Estado { get; set; } = string.Empty;
        public double Progreso { get; set; }
        public double? SaludablePct { get; set; }
        public int? CapturasCriticas { get; set; }
        public string? FinalizadoEn { get; set; }
    }

    public class Vuelo
    {
        public int Id { get; set; }
        public int DronId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string FechaVuelo { get; set; } = string.Empty;
        public double? AlturaVueloM { get; set; }
        public int LoteId { get; set; }
        public int? SubLoteId { get; set; }
        public int? CultivoId { get; set; }
        public string? Observaciones { get; set; }
        public string Estado { get; set; } = "REGISTRADO";
        public int TotalCapturas { get; set; }
        public ResumenUltimoAnalisis? UltimoAnalisis { get; set; }
    }

    public class LoteSimple
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
    }

    public class CultivoSimple
    {
        public int Id { get; set; }
        public string NombreCultivo { get; set; } = string.Empty;
        public int? SubLoteId { get; set; }
    }

    public static class Permisos
    {
        public const string GestionarDrones = "drones.gestionar";
        public const string GestionarVuelos = "vuelos.gestionar";
        public const string CargarImagenes = "vuelos.cargar_imagenes";
        public const string SolicitarAnalisis = "analisis.solicitar";
    }

    public static class DronesService
    {
        public static Task<RespuestaApi<List<Dron>>> ListarDronesAsync() =>
            ApiCliente.GetAsync<List<Dron>>("drones");

        public static Task<RespuestaApi<Dron>> CrearDronAsync(string nombre, string modelo, string? numeroSerie, string tipoCamara, bool tieneRtk) =>
            ApiCliente.PostAsync<Dron>("drones", new { nombre, modelo, numeroSerie, tipoCamara, tieneRtk });

        public static Task<RespuestaApi<Dron>> ActualizarDronAsync(int id, string nombre, string modelo, string? numeroSerie, string tipoCamara, bool tieneRtk) =>
            ApiCliente.PatchAsync<Dron>($"drones/{id}", new { nombre, modelo, numeroSerie, tipoCamara, tieneRtk });

        public static Task<RespuestaApi<Dron>> CambiarEstadoDronAsync(int id, bool activo) =>
            ApiCliente.PatchAsync<Dron>($"drones/{id}", new { activo });

        public static Task<RespuestaApi<object>> EliminarDronAsync(int id) =>
            ApiCliente.DeleteAsync<object>($"drones/{id}");

        public static Task<RespuestaApi<List<Vuelo>>> ListarVuelosAsync(int? dronId = null, int? loteId = null)
        {
            var filtros = new List<string>();
            if (dronId is int d) filtros.Add($"dronId={d}");
            if (loteId is int l) filtros.Add($"loteId={l}");
            return ApiCliente.GetAsync<List<Vuelo>>(filtros.Count == 0 ? "vuelos" : $"vuelos?{string.Join("&", filtros)}");
        }

        public static Task<RespuestaApi<Vuelo>> CrearVueloAsync(int dronId, string nombre, string fechaVuelo, double? alturaVueloM,
            int loteId, int? subLoteId, int? cultivoId, string? observaciones) =>
            ApiCliente.PostAsync<Vuelo>("vuelos", new { dronId, nombre, fechaVuelo, alturaVueloM, loteId, subLoteId, cultivoId, observaciones });

        public static Task<RespuestaApi<object>> EliminarVueloAsync(int id) =>
            ApiCliente.DeleteAsync<object>($"vuelos/{id}");

        public static Task<RespuestaApi<List<LoteSimple>>> ListarLotesAsync() =>
            ApiCliente.GetAsync<List<LoteSimple>>("territorio/lotes");

        public static Task<RespuestaApi<List<LoteSimple>>> ListarSublotesAsync(int loteId) =>
            ApiCliente.GetAsync<List<LoteSimple>>($"territorio/sublotes/por-lote/{loteId}");

        public static Task<RespuestaApi<List<CultivoSimple>>> ListarCultivosAsync(int loteId) =>
            ApiCliente.GetAsync<List<CultivoSimple>>($"cultivos?loteId={loteId}");
    }
}
