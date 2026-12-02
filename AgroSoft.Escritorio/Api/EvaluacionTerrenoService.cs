using System.Collections.Generic;
using System.Threading.Tasks;

namespace AgroSoft.Escritorio.Api;

public class EvalTopografiaDto
{
    public double AltitudPromedioM { get; set; }
    public double AltitudMinM { get; set; }
    public double AltitudMaxM { get; set; }
    public double PendientePct { get; set; }
    public string? Fuente { get; set; }
}

public class EvalClimaDto
{
    public double TemperaturaMediaC { get; set; }
    public double TemperaturaMinMediaC { get; set; }
    public double TemperaturaMaxMediaC { get; set; }
    public double PrecipitacionAnualMm { get; set; }
    public string? Fuente { get; set; }
}

public class EvalSueloDto
{
    public double? Ph { get; set; }
    public double? ArcillaPct { get; set; }
    public double? ArenaPct { get; set; }
    public double? CarbonoOrganicoGKg { get; set; }
    public string? Textura { get; set; }
    public string? Fuente { get; set; }
}

public class EvalZonaDto
{
    public Punto Centro { get; set; } = new();
    public double RadioM { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public string? Tipo { get; set; }
}

public class EvalCultivoExistenteDto
{
    public string Nombre { get; set; } = string.Empty;
    public int Capturas { get; set; }
}

public class EvalCoberturaDto
{
    public string Fuente { get; set; } = string.Empty;
    public Dictionary<string, double> Porcentajes { get; set; } = new();
    public double PorcentajeSembrable { get; set; }
    public double? AreaVerificadaPct { get; set; }
    public List<string> Observaciones { get; set; } = new();
    public List<EvalZonaDto>? Zonas { get; set; }
    public List<EvalCultivoExistenteDto>? CultivosExistentes { get; set; }
    public string? Referencia { get; set; }
}

public class EvalObjetoDto
{
    public string Tipo { get; set; } = string.Empty;
    public string Forma { get; set; } = string.Empty;
    public List<Punto> Puntos { get; set; } = new();
    public double AnchoM { get; set; }
    public string? Nombre { get; set; }
    public string? Fuente { get; set; }
    public bool ConfirmadoIa { get; set; }
}

public class EvalResumenObjetosDto
{
    public Dictionary<string, double> Porcentajes { get; set; } = new();
    public double PorcentajeOcupado { get; set; }
}

public class EvalPerfilDto
{
    public double AreaM2 { get; set; }
    public EvalTopografiaDto? Topografia { get; set; }
    public EvalClimaDto? Clima { get; set; }
    public EvalSueloDto? Suelo { get; set; }
    public EvalCoberturaDto? Cobertura { get; set; }
    public List<EvalObjetoDto>? Objetos { get; set; }
    public EvalResumenObjetosDto? ResumenObjetos { get; set; }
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

public class EvalDisenoDto
{
    public string CultivoCodigo { get; set; } = string.Empty;
    public string CultivoNombre { get; set; } = string.Empty;
    public double AreaEfectivaM2 { get; set; }
    public double PorcentajeCaminos { get; set; }
    public double DistanciaSurcosM { get; set; }
    public double DistanciaPlantasM { get; set; }
    public double DensidadPlantasHa { get; set; }
    public double PlantasEstimadas { get; set; }
    public double SurcosEstimados { get; set; }
    public string SistemaTrazado { get; set; } = string.Empty;
    public List<string> Recomendaciones { get; set; } = new();
    public List<List<Punto>> Surcos { get; set; } = new();
    public int SurcosPorLinea { get; set; } = 1;
    public List<EvalZonaDto> ZonasExcluidas { get; set; } = new();
    public double? PorcentajeYaSembrado { get; set; }
}

public class EvalDisenoRespuestaDto
{
    public EvalDisenoDto? Diseno { get; set; }
}

public class EvaluacionDetalleDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public List<Punto> Poligono { get; set; } = new();
    public string Estado { get; set; } = string.Empty;
    public string? Etapa { get; set; }
    public int Progreso { get; set; }
    public EvalPerfilDto? Perfil { get; set; }
    public List<EvalAptitudDto>? Ranking { get; set; }
    public List<EvalDisenoDto>? Disenos { get; set; }
    public List<string> Advertencias { get; set; } = new();
    public string? MensajeError { get; set; }
}

public static class EvaluacionTerrenoService
{
    public static Task<RespuestaApi<EvaluacionDetalleDto>> ObtenerAsync(int id) =>
        ApiCliente.GetAsync<EvaluacionDetalleDto>($"diseno-terreno/evaluaciones/{id}");

    public static Task<RespuestaApi<EvalDisenoRespuestaDto>> DisenarAsync(int id, string codigo) =>
        ApiCliente.GetAsync<EvalDisenoRespuestaDto>($"diseno-terreno/evaluaciones/{id}/diseno/{codigo}");
}
