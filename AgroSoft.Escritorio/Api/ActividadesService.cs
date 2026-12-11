using System.Collections.Generic;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api
{
    public class Actividad
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
        public string? Subtipo { get; set; }
        public int LoteId { get; set; }
        public int? SubLoteId { get; set; }
        public int CultivoId { get; set; }
        public string? Fecha { get; set; }
        public double HorasActividad { get; set; }
        public double PrecioHoraActividad { get; set; }
        public double CostoManoObra { get; set; }
        public string? Descripcion { get; set; }
        public string Estado { get; set; } = "Pendiente";
        public int? CantidadPlantas { get; set; }
        public double? KgRecolectados { get; set; }
    }

    public class AprendizFicha
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
        public string? Identificacion { get; set; }
        public string? IdFicha { get; set; }
        public int Tareas { get; set; }
        public int Aprobadas { get; set; }
        public int Entregadas { get; set; }
        public int Vencidas { get; set; }

        public string NombreCompleto => $"{Nombre} {Apellido}".Trim();
    }

    public class OmisionAsignacion
    {
        public int AprendizId { get; set; }
        public string Motivo { get; set; } = string.Empty;
    }

    public class ResultadoAsignacion
    {
        public List<TareaAsignada> Asignadas { get; set; } = new();
        public List<OmisionAsignacion> Omitidas { get; set; } = new();
    }

    public class ReservaInsumo
    {
        public int Id { get; set; }
        public int ActividadId { get; set; }
        public int InsumoId { get; set; }
        public double CantidadReservada { get; set; }
    }

    public static class PermisosActividades
    {
        public const string Gestionar = "actividades.gestionar";
        public const string Asignar = "actividades.asignar";
    }

    public static class ActividadesService
    {
        public static Task<RespuestaApi<List<Actividad>>> ListarAsync() =>
            ApiCliente.GetAsync<List<Actividad>>("actividades");

        public static Task<RespuestaApi<Actividad>> CrearAsync(object datos) =>
            ApiCliente.PostAsync<Actividad>("actividades", datos);

        public static Task<RespuestaApi<Actividad>> CambiarEstadoAsync(int id, string estado) =>
            ApiCliente.PatchAsync<Actividad>($"actividades/{id}/estado", new { estado });

        public static Task<RespuestaApi<object>> EliminarAsync(int id) =>
            ApiCliente.DeleteAsync<object>($"actividades/{id}");

        public static Task<RespuestaApi<List<TareaAsignada>>> AsignacionesAsync(int actividadId) =>
            ApiCliente.GetAsync<List<TareaAsignada>>($"actividades/{actividadId}/asignaciones");

        public static Task<RespuestaApi<ResultadoAsignacion>> AsignarAsync(int actividadId, IEnumerable<int> aprendizIds, string? fechaLimite) =>
            ApiCliente.PostAsync<ResultadoAsignacion>($"actividades/{actividadId}/asignaciones", new
            {
                aprendizIds,
                fechaLimite,
            });

        public static Task<RespuestaApi<object>> QuitarAsignacionAsync(int actividadId, int asignacionId) =>
            ApiCliente.DeleteAsync<object>($"actividades/{actividadId}/asignaciones/{asignacionId}");

        public static Task<RespuestaApi<List<ReservaInsumo>>> ReservasAsync(int actividadId) =>
            ApiCliente.GetAsync<List<ReservaInsumo>>($"actividad/{actividadId}/insumoReserva");

        public static Task<RespuestaApi<ReservaInsumo>> ReservarAsync(int actividadId, int insumoId, double cantidad) =>
            ApiCliente.PostAsync<ReservaInsumo>($"actividad/{actividadId}/insumoReserva", new
            {
                insumoId,
                cantidadReservada = cantidad,
            });

        public static Task<RespuestaApi<List<AprendizFicha>>> AprendicesAsync() =>
            ApiCliente.GetAsync<List<AprendizFicha>>("aprendices/resumen");
    }
}
