using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Incidencias;

public static class UiIncidencia
{
    public static readonly string[] Tipos =
    {
        "Enfermedad fúngica", "Enfermedad bacteriana", "Plaga de insectos", "Arvense", "Deficiencia nutricional", "Otro",
    };

    public static string EtiquetaSeveridad(string severidad) => severidad switch
    {
        "high" => "Alta",
        "medium" => "Media",
        _ => "Baja",
    };

    public static string EtiquetaEstado(string estado) => estado switch
    {
        "in_treatment" => "En tratamiento",
        "resolved" => "Resuelta",
        _ => "Abierta",
    };

    public static (string Fondo, string Tinta) ColorSeveridad(string severidad) => severidad switch
    {
        // Como la web: baja amarillo pollo, media naranja, alta rojo
        "high" => ("#FEE2E2", "#B91C1C"),
        "medium" => ("#FFF3E0", "#F16C07"),
        _ => ("#FFFAD1", "#E6B800"),
    };

    public static Border Severidad(string severidad)
    {
        var (fondo, tinta) = ColorSeveridad(severidad);
        return UiDron.Badge(EtiquetaSeveridad(severidad), fondo, tinta);
    }

    public static Border Estado(string estado) => estado switch
    {
        "in_treatment" => UiDron.Badge("En tratamiento", "#FFF3E0", "#F16C07"),
        "resolved" => UiDron.Badge("Resuelta", "#D1FAE5", "#047857"),
        _ => UiDron.Badge("Abierta", "#FFFAD1", "#E6B800"),
    };

    public static int OrdenEstado(string estado) => estado switch
    {
        "open" => 0,
        "in_treatment" => 1,
        _ => 2,
    };

    public static int OrdenSeveridad(string severidad) => severidad switch
    {
        "high" => 0,
        "medium" => 1,
        _ => 2,
    };
}

public class IncidenciasView : UserControl
{
    private static readonly string[] Filtros = { "Todas", "Abiertas", "En tratamiento", "Resueltas" };

    // Filtro elegido difuminado con el color del estado (abierta amarillo, tratamiento naranja, resuelta verde)
    private static readonly Dictionary<string, (string, string, string)> ColorFiltro = new()
    {
        ["Todas"] = ("#F0F9FF", "#7DD3FC", "#0369A1"),
        ["Abiertas"] = ("#FFFAD1", "#80E6B800", "#B08D00"),
        ["En tratamiento"] = ("#FFF3E0", "#66F16C07", "#F16C07"),
        ["Resueltas"] = ("#ECFDF5", "#6EE7B7", "#047857"),
    };

    private readonly StackPanel raiz = new() { Spacing = 0 };
    private readonly StackPanel lista = new();
    private readonly bool puedeGestionar;

    private List<Incidencia> incidencias = new();
    private List<Cultivo> cultivos = new();

    private string filtro = "Todas";
    private bool cargando = true;
    private string? error;
    private bool visible = true;

    public IncidenciasView()
    {
        Content = raiz;
        puedeGestionar = SesionActual.Usuario?.Puede(PermisosIncidencias.Gestionar) == true;
        DetachedFromVisualTree += (_, _) => visible = false;
        Pintar();
        _ = CargarAsync();
    }

    private async Task CargarAsync()
    {
        var tIncidencias = IncidenciasService.ListarAsync();
        var tTerritorio = TerritorioService.CargarTodoAsync();

        var rIncidencias = await tIncidencias;
        var (lotes, _, errorTerritorio) = await tTerritorio;
        cultivos = await CultivosService.ListarDeLotesAsync(lotes.Select(l => l.Id));
        incidencias = rIncidencias.Dato ?? new List<Incidencia>();

        var falla = !rIncidencias.Ok ? rIncidencias.Mensaje : errorTerritorio;
        error = falla == null ? null : string.IsNullOrWhiteSpace(falla) ? "No se pudieron cargar las incidencias." : falla;
        cargando = false;
        if (!visible) return;
        Pintar();
    }

    private Window? Ventana() => TopLevel.GetTopLevel(this) as Window;

    private async Task NuevaAsync()
    {
        if (Ventana() is not Window ventana) return;
        var guardado = await new NuevaIncidenciaWindow(cultivos).ShowDialog<bool>(ventana);
        if (guardado) await CargarAsync();
    }

    private async Task AbrirAsync(Incidencia incidencia)
    {
        if (Ventana() is not Window ventana) return;
        await new IncidenciaDetalleWindow(incidencia, NombreCultivo(incidencia.CultivoId), puedeGestionar).ShowDialog(ventana);
        await CargarAsync();
    }

    private void Pintar()
    {
        raiz.Children.Clear();

        Control[] acciones = puedeGestionar
            ? new Control[] { UiDron.Btn("Nueva", "primary", Ico.Mas, clic: () => _ = NuevaAsync()) }
            : Array.Empty<Control>();
        var cabecera = UiDron.Cabecera("Incidencias", "Plagas, enfermedades y eventos", null, acciones);
        cabecera.Margin = new Thickness(0, 0, 0, 20);
        raiz.Children.Add(cabecera);

        raiz.Children.Add(AgroSoft.Escritorio.Vistas.Actividades.UiActividad.Pildoras(Filtros, filtro, ColorFiltro, f =>
        {
            filtro = f;
            Pintar();
        }));

        if (error != null)
        {
            var t = UiDron.T(error, 14, "#DC2626");
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }

        raiz.Children.Add(lista);
        PintarLista();
    }

    private IEnumerable<Incidencia> Filtradas() => incidencias
        .Where(i => filtro switch
        {
            "Abiertas" => i.Estado == "open",
            "En tratamiento" => i.Estado == "in_treatment",
            "Resueltas" => i.Estado == "resolved",
            _ => true,
        })
        .OrderByDescending(i => i.Fecha ?? string.Empty, StringComparer.Ordinal);

    private void PintarLista()
    {
        lista.Children.Clear();
        if (cargando)
        {
            lista.Children.Add(UiDron.T("Cargando incidencias...", 14, UiDron.Muted));
            return;
        }

        var items = Filtradas().ToList();
        if (items.Count == 0)
        {
            lista.Children.Add(UiDron.T(filtro == "Todas" ? "Aún no hay incidencias registradas." : "Ninguna incidencia coincide con el filtro.", 14, UiDron.Muted));
            return;
        }

        lista.Children.Add(UiDron.Rejilla(4, 12, items.Select(Tarjeta)));
    }

    /// <summary>El icono dice qué pasó: bicho, enfermedad, nutrición, maleza o clima.</summary>
    private static string IconoTipo(string tipo)
    {
        var t = AgroSoft.Escritorio.Vistas.Actividades.UiActividad.Normalizar(tipo);
        if (t.Contains("plaga") || t.Contains("insect")) return "Bug";
        if (t.Contains("enfermedad") || t.Contains("hongo") || t.Contains("fung") || t.Contains("bacter") || t.Contains("virus")) return "Microscope";
        if (t.Contains("nutri")) return "Leaf";
        if (t.Contains("arvense") || t.Contains("maleza")) return "Sprout";
        if (t.Contains("ambient") || t.Contains("clima") || t.Contains("lluvia")) return "CloudRain";
        return Ico.Alerta;
    }

    private Control Tarjeta(Incidencia i)
    {
        var (fondoSeveridad, tintaSeveridad) = UiIncidencia.ColorSeveridad(i.Severidad);

        // Arriba: icono del tipo (con el color de la severidad) y el estado
        var arriba = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(0, 0, 0, 8) };
        arriba.Children.Add(new Border
        {
            Background = UiDron.C(fondoSeveridad),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(6),
            Child = UiDron.I(IconoTipo(i.Tipo), tintaSeveridad, 14),
        });
        var estado = UiIncidencia.Estado(i.Estado);
        estado.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(estado, 2);
        arriba.Children.Add(estado);

        var panel = new StackPanel();
        panel.Children.Add(arriba);
        panel.Children.Add(UiDron.T(i.Titulo, 14, UiDron.Texto, FontWeight.SemiBold));
        var tipo = UiDron.T(i.Tipo, 12, UiDron.Muted);
        tipo.Margin = new Thickness(0, 2, 0, 0);
        panel.Children.Add(tipo);
        panel.Children.Add(UiDron.T(UiCultivo.Fecha(i.Fecha), 12, UiDron.Muted));

        var severidad = UiDron.Badge($"Sev. {UiIncidencia.EtiquetaSeveridad(i.Severidad)}", fondoSeveridad, tintaSeveridad);
        severidad.Margin = new Thickness(0, 8, 0, 0);
        panel.Children.Add(severidad);

        if (!string.IsNullOrWhiteSpace(i.Descripcion))
        {
            var descripcion = UiDron.T(i.Descripcion, 12, UiDron.Muted);
            descripcion.MaxLines = 2;
            descripcion.TextTrimming = TextTrimming.CharacterEllipsis;
            descripcion.Margin = new Thickness(0, 8, 0, 0);
            panel.Children.Add(descripcion);
        }

        var tarjeta = UiDron.Card(panel, new Thickness(12), () => _ = AbrirAsync(i));
        tarjeta.VerticalAlignment = VerticalAlignment.Stretch;
        return tarjeta;
    }

    private string NombreCultivo(int? id) =>
        id is int cultivoId ? cultivos.FirstOrDefault(c => c.Id == cultivoId)?.NombreCultivo ?? $"Cultivo #{cultivoId}" : "Sin cultivo";

    private static string Normalizar(string? texto)
    {
        var d = (texto ?? string.Empty).Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        return new string(d.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
    }
}
