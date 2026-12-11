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
    public static readonly string[] Tipos = { "Plaga", "Enfermedad", "Arvense", "Deficiencia nutricional", "Daño climático", "Otro" };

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
    private static readonly CultureInfo Colombia = new("es-CO");

    private readonly StackPanel raiz = new() { Spacing = 0 };
    private readonly StackPanel barra = new() { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 0, 16) };
    private readonly StackPanel lista = new();
    private readonly TextBox txtBusqueda = VentanaModal.Texto("Buscar incidencia...");
    private readonly bool puedeGestionar;

    private List<Incidencia> incidencias = new();
    private List<Cultivo> cultivos = new();

    private string filtro = "Todas";
    private string busqueda = string.Empty;
    private int? filtroCultivo;
    private string? filtroSeveridad;
    private bool cargando = true;
    private string? error;
    private bool visible = true;

    public IncidenciasView()
    {
        Content = raiz;
        puedeGestionar = SesionActual.Usuario?.Puede(PermisosIncidencias.Gestionar) == true;

        txtBusqueda.Width = 260;
        txtBusqueda.PropertyChanged += (_, e) =>
        {
            if (e.Property != TextBox.TextProperty) return;
            busqueda = txtBusqueda.Text ?? string.Empty;
            PintarLista();
        };

        DetachedFromVisualTree += (_, _) => visible = false;
        ArmarFiltros();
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
        ArmarFiltros();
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

    private void ArmarFiltros()
    {
        barra.Children.Clear();
        barra.Children.Add(txtBusqueda);

        var opcionesCultivo = new List<(string, object?)> { ("Todos los cultivos", null) };
        opcionesCultivo.AddRange(cultivos.OrderBy(c => c.NombreCultivo, StringComparer.Create(Colombia, true)).Select(c => (c.NombreCultivo, (object?)c.Id)));
        var comboCultivo = VentanaModal.Opciones(opcionesCultivo, filtroCultivo);
        comboCultivo.Width = 220;
        comboCultivo.SelectionChanged += (_, _) =>
        {
            filtroCultivo = VentanaModal.Valor(comboCultivo) as int?;
            PintarLista();
        };
        barra.Children.Add(comboCultivo);

        var opcionesSeveridad = new (string, object?)[]
        {
            ("Todas las severidades", null), ("Alta", "high"), ("Media", "medium"), ("Baja", "low"),
        };
        var comboSeveridad = VentanaModal.Opciones(opcionesSeveridad, filtroSeveridad);
        comboSeveridad.Width = 200;
        comboSeveridad.SelectionChanged += (_, _) =>
        {
            filtroSeveridad = VentanaModal.Valor(comboSeveridad) as string;
            PintarLista();
        };
        barra.Children.Add(comboSeveridad);
    }

    private void Pintar()
    {
        raiz.Children.Clear();

        Control[] acciones = puedeGestionar
            ? new Control[] { UiDron.Btn("Reportar incidencia", "primary", Ico.Mas, clic: () => _ = NuevaAsync()) }
            : Array.Empty<Control>();
        var cabecera = UiDron.Cabecera("Incidencias", "Plagas y enfermedades reportadas en los cultivos", null, acciones);
        cabecera.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(cabecera);

        raiz.Children.Add(Resumen());

        var segmentos = UiCultivo.Segmentos(new[] { "Todas", "Abiertas", "En tratamiento", "Resueltas" }, filtro, elegido =>
        {
            filtro = elegido;
            Pintar();
        });
        segmentos.Margin = new Thickness(0, 0, 0, 20);
        raiz.Children.Add(segmentos);

        if (error != null)
        {
            var t = UiDron.T(error, 14, "#DC2626");
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }
        if (cargando)
        {
            var t = UiDron.T("Cargando incidencias...", 14, UiDron.Muted);
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }

        raiz.Children.Add(barra);
        raiz.Children.Add(lista);
        PintarLista();
    }

    private Control Resumen()
    {
        var abiertas = incidencias.Count(i => i.Estado == "open");
        var enTratamiento = incidencias.Count(i => i.Estado == "in_treatment");
        var resueltas = incidencias.Count(i => i.Estado == "resolved");

        var grid = UiDron.Rejilla(4, 12, new Control[]
        {
            UiDron.StatCard(Ico.Alerta, "Total", UiDron.T(incidencias.Count.ToString(), 20, UiDron.Texto, FontWeight.Bold)),
            UiDron.StatCard(Ico.Alerta, "Abiertas", UiDron.T(abiertas.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, abiertas > 0 ? "red" : "emerald"),
            UiDron.StatCard(Ico.Info, "En tratamiento", UiDron.T(enTratamiento.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "blue"),
            UiDron.StatCard(Ico.CheckCirculo, "Resueltas", UiDron.T(resueltas.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "emerald"),
        });
        grid.Margin = new Thickness(0, 0, 0, 24);
        return grid;
    }

    private IEnumerable<Incidencia> Filtradas()
    {
        var q = Normalizar(busqueda);
        return incidencias
            .Where(i => filtro switch
            {
                "Abiertas" => i.Estado == "open",
                "En tratamiento" => i.Estado == "in_treatment",
                "Resueltas" => i.Estado == "resolved",
                _ => true,
            })
            .Where(i => filtroCultivo == null || i.CultivoId == filtroCultivo)
            .Where(i => filtroSeveridad == null || i.Severidad == filtroSeveridad)
            .Where(i => q.Length == 0 || Normalizar($"{i.Titulo} {i.Tipo} {i.Descripcion}").Contains(q))
            .OrderBy(i => UiIncidencia.OrdenEstado(i.Estado))
            .ThenBy(i => UiIncidencia.OrdenSeveridad(i.Severidad))
            .ThenByDescending(i => i.Fecha ?? string.Empty, StringComparer.Ordinal);
    }

    private void PintarLista()
    {
        lista.Children.Clear();
        var items = Filtradas().ToList();

        var conteo = UiDron.T($"{items.Count} incidencia{(items.Count != 1 ? "s" : string.Empty)}", 14, UiDron.Muted);
        conteo.Margin = new Thickness(0, 0, 0, 12);
        lista.Children.Add(conteo);

        if (!cargando && items.Count == 0)
        {
            lista.Children.Add(UiCultivo.Vacio(Ico.Alerta,
                incidencias.Count == 0 ? "Sin incidencias" : "Sin resultados",
                incidencias.Count == 0 ? "No se ha reportado ninguna incidencia en los cultivos." : "Prueba cambiando la búsqueda o los filtros."));
            return;
        }

        lista.Children.Add(UiDron.Rejilla(3, 12, items.Select(Tarjeta)));
    }

    private Control Tarjeta(Incidencia i)
    {
        var (fondoSeveridad, tintaSeveridad) = UiIncidencia.ColorSeveridad(i.Severidad);

        var arriba = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(0, 0, 0, 8) };
        arriba.Children.Add(new Border
        {
            Background = UiDron.C(fondoSeveridad),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(6),
            Child = UiDron.I(Ico.Alerta, tintaSeveridad, 16),
        });
        var severidad = UiIncidencia.Severidad(i.Severidad);
        severidad.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(severidad, 2);
        arriba.Children.Add(severidad);

        var titulo = UiDron.T(i.Titulo, 14, UiDron.Texto, FontWeight.SemiBold);
        titulo.Margin = new Thickness(0, 0, 0, 2);
        var tipo = UiDron.T($"{i.Tipo} · {NombreCultivo(i.CultivoId)}", 12, UiDron.Primario, FontWeight.Medium);
        tipo.Margin = new Thickness(0, 0, 0, 6);

        var panel = new StackPanel();
        panel.Children.Add(arriba);
        panel.Children.Add(titulo);
        panel.Children.Add(tipo);

        if (!string.IsNullOrWhiteSpace(i.Descripcion))
        {
            var descripcion = UiDron.T(i.Descripcion, 12, UiDron.Muted);
            descripcion.MaxLines = 2;
            descripcion.TextTrimming = TextTrimming.CharacterEllipsis;
            descripcion.Margin = new Thickness(0, 0, 0, 8);
            panel.Children.Add(descripcion);
        }

        var pie = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        pie.Children.Add(UiDron.IconoTexto(Ico.Calendario, UiCultivo.Fecha(i.Fecha), UiDron.Muted, 12));
        var estado = UiIncidencia.Estado(i.Estado);
        Grid.SetColumn(estado, 1);
        pie.Children.Add(estado);
        panel.Children.Add(new Border
        {
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(0, 8, 0, 0),
            Child = pie,
        });

        var tarjeta = new Border
        {
            Background = UiDron.C("#FFFFFF"),
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12),
            Child = panel,
        };
        tarjeta.PointerEntered += (_, _) => tarjeta.BoxShadow = BoxShadows.Parse("0 4 6 -1 #1A000000");
        tarjeta.PointerExited += (_, _) => tarjeta.BoxShadow = default;
        return UiCultivo.Clic(tarjeta, () => _ = AbrirAsync(i));
    }

    private string NombreCultivo(int? id) =>
        id is int cultivoId ? cultivos.FirstOrDefault(c => c.Id == cultivoId)?.NombreCultivo ?? $"Cultivo #{cultivoId}" : "Sin cultivo";

    private static string Normalizar(string? texto)
    {
        var d = (texto ?? string.Empty).Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        return new string(d.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
    }
}
