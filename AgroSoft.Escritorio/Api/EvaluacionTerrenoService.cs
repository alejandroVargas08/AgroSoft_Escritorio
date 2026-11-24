using System.Collections.Generic;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api;

public class EvalTopografiaDto
{
    public double AltitudPromedioM { get; set; }
    public double AltitudMinM { get; set; }
    public double AltitudMaxM { get; set; }
    public double PendientePct { get; set; }
}

public class EvalClimaDto
{
    public double TemperaturaMediaC { get; set; }
    public double PrecipitacionAnualMm { get; set; }
}

public class EvalSueloDto
{
    public double? Ph { get; set; }
    public string? Textura { get; set; }
}

public class EvalCoberturaDto
{
    public string Fuente { get; set; } = string.Empty;
    public double PorcentajeSembrable { get; set; }
    public double AreaVerificadaPct { get; set; }
    public List<string> Observaciones { get; set; } = new();
}

public class EvalPerfilDto
{
    public double AreaM2 { get; set; }
    public EvalTopografiaDto? Topografia { get; set; }
    public EvalClimaDto? Clima { get; set; }
    public EvalSueloDto? Suelo { get; set; }
    public EvalCoberturaDto? Cobertura { get; set; }
    public List<string> FuentesFallidas { get; set; } = new();
}

public class EvalAptitudDto
{
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public double Puntaje { get; set; }
    public string Clase { get; set; } = string.Empty;
    public double ConfianzaPct { get; set; }
    public List<string> Limitantes { get; set; } = new();
}

public class EvaluacionDetalleDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public string? Etapa { get; set; }
    public int Progreso { get; set; }
    public EvalPerfilDto? Perfil { get; set; }
    public List<EvalAptitudDto>? Ranking { get; set; }
    public List<string> Advertencias { get; set; } = new();
    public string? MensajeError { get; set; }
}

public static class EvaluacionTerrenoService
{
    public static Task<RespuestaApi<EvaluacionDetalleDto>> ObtenerAsync(int id) =>
        ApiCliente.GetAsync<EvaluacionDetalleDto>($"diseno-terreno/evaluaciones/{id}");
}
