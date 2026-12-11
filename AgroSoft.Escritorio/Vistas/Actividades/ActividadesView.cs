using System;
using System.Collections.Generic;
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
using System.Globalization;

namespace AgroSoft.Escritorio.Vistas.Actividades;

public static class UiActividad
{
    public static readonly string[] Tipos =
    {
        "Siembra", "Riego", "Fertilización", "Control de plagas", "Poda", "Deshierbe", "Cosecha", "Mantenimiento", "Otro",
    };

    /// <summary>El backend guarda "Completada"; en pantalla se dice "Finalizada", como en la web.</summary>
    public static string Etiqueta(string estado) => estado switch
    {
        "Completada" or "Finalizada" => "Finalizada",
        "En_progreso" => "En progreso",
        _ => estado.Replace('_', ' '),
    };

    // Los colores salen de UiDron.ColoresWeb según la etiqueta (amarillo, naranja, verde, rojo)
    public static Border Estado(string estado) => UiDron.Badge(Etiqueta(estado), UiDron.MutedFondo, UiDron.Muted);

    /// <summary>Icono y color según el tipo de actividad, los mismos de la web.</summary>
    public static (string Icono, string Fondo, string Tinta) Icono(string? tipo)
    {
        var t = Normalizar(tipo);
        bool Tiene(params string[] claves) => claves.Any(t.Contains);
        return Tiene("cosecha", "recolec") ? ("Wheat", "#FFF3E0", "#F16C07")
            : Tiene("riego") ? ("Droplets", "#E0F2FE", "#0369A1")
            : Tiene("fitosanit", "fumig", "fungic", "control") ? ("SprayCan", "#EDE9FE", "#6D28D9")
            : Tiene("fertiliz", "siembra", "resiembra", "abono") ? ("Sprout", "#D1FAE5", "#047857")
            : Tiene("monitoreo", "muestreo", "inspecc") ? ("ScanSearch", "#DBEAFE", "#1D4ED8")
            : Tiene("labor", "poda", "desyerba", "deshije", "deshierbe", "tutorado", "plateo") ? ("Scissors", "#FEF3C7", "#92400E")
            : ("ClipboardList", "#EBF3ED", "#2D7A3E");
    }

    /// <summary>
    /// Filtros en píldora como la web: el elegido va difuminado con su color (fondo, borde, texto),
    /// los demás en gris.
    /// </summary>
    public static Control Pildoras(IEnumerable<string> opciones, string activo,
        IReadOnlyDictionary<string, (string Fondo, string Borde, string Texto)> colores, Action<string> elegir)
    {
        var fila = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 0, 16) };
        foreach (var f in opciones)
        {
            var esActivo = f == activo;
            var (fondo, borde, texto) = colores.TryGetValue(f, out var c) ? c : ("#F0F9FF", "#7DD3FC", "#0369A1");
            var pildora = new Border
            {
                CornerRadius = new CornerRadius(999),
                Padding = new Thickness(12, 6),
                BorderThickness = new Thickness(1),
                Background = esActivo ? UiDron.C(fondo) : UiDron.C(UiDron.MutedFondo),
                BorderBrush = esActivo ? UiDron.C(borde) : Brushes.Transparent,
                Child = UiDron.T(f, 12, esActivo ? texto : UiDron.Muted, FontWeight.SemiBold, false),
            };
            var elegido = f;
            fila.Children.Add(UiCultivo.Clic(pildora, () => elegir(elegido)));
        }
        return fila;
    }

    public static string Normalizar(string? texto)
    {
        var d = (texto ?? string.Empty).Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        return new string(d.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
    }
}

public class ActividadesView : UserControl
{
    private sealed record Progreso(int Total, int Aprobadas, List<string> Iniciales);

    private static readonly string[] Filtros = { "Todas", "Pendiente", "En progreso", "Finalizada" };

    // El filtro elegido va difuminado con el color de su estado: (fondo, borde, texto)
    private static readonly Dictionary<string, (string, string, string)> ColorFiltro = new()
    {
        ["Todas"] = ("#F0F9FF", "#7DD3FC", "#0369A1"),
        ["Pendiente"] = ("#FFFAD1", "#80E6B800", "#B08D00"),
        ["En progreso"] = ("#FFF3E0", "#66F16C07", "#F16C07"),
        ["Finalizada"] = ("#ECFDF5", "#6EE7B7", "#047857"),
    };

    // Los avatares rotan de color, como en la web: (fondo, letra)
    private static readonly (string, string)[] ColoresAvatar =
    {
        ("#332D7A3E", "#2D7A3E"), ("#DBEAFE", "#1D4ED8"), ("#FEF3C7", "#B45309"), ("#F3E8FF", "#7E22CE"),
    };

    private readonly Action<string>? abrir;
    private readonly StackPanel raiz = new() { Spacing = 0 };
    private readonly StackPanel lista = new();
    private readonly bool puedeGestionar;
    private readonly bool puedeAsignar;

    private List<Actividad> actividades = new();
    private List<Cultivo> cultivos = new();
    private List<Lote> lotes = new();
    private List<SubLote> sublotes = new();
    private Dictionary<int, Progreso> progreso = new();
    private int tareasPendientes;

    private string filtro = "Todas";
    private bool cargando = true;
    private string? error;
    private bool visible = true;

    public ActividadesView(Action<string>? abrir = null)
    {
        this.abrir = abrir;
        Content = raiz;
        puedeGestionar = SesionActual.Usuario?.Puede(PermisosActividades.Gestionar) == true;
        puedeAsignar = SesionActual.Usuario?.Puede(PermisosActividades.Asignar) == true;

        DetachedFromVisualTree += (_, _) => visible = false;
        Pintar();
        _ = CargarAsync();
    }

    private async Task CargarAsync()
    {
        var tActividades = ActividadesService.ListarAsync();
        var tTerritorio = TerritorioService.CargarTodoAsync();
        var tTareas = puedeGestionar ? null : TareasService.MisTareasAsync();

        var rActividades = await tActividades;
        var (l, s, errorTerritorio) = await tTerritorio;
        var listaCultivos = await CultivosService.ListarDeLotesAsync(l.Select(x => x.Id));

        actividades = rActividades.Dato ?? new List<Actividad>();
        lotes = l;
        sublotes = s;
        cultivos = listaCultivos;

        if (tTareas != null)
        {
            var rTareas = await tTareas;
            tareasPendientes = (rTareas.Dato ?? new List<TareaAsignada>())
                .Count(t => t.Estado is "ASIGNADA" or "EN_PROGRESO" or "DEVUELTA");
        }

        // Avance de cada actividad: aprendices asignados y cuántos van aprobados
        var consultas = actividades.Select(async a => (a.Id, r: await ActividadesService.AsignacionesAsync(a.Id))).ToList();
        var nuevos = new Dictionary<int, Progreso>();
        foreach (var (id, r) in await Task.WhenAll(consultas))
        {
            var asignaciones = r.Dato ?? new List<TareaAsignada>();
            if (asignaciones.Count == 0) continue;
            var iniciales = asignaciones
                .Select(t => t.Aprendiz?.Nombre ?? string.Empty)
                .Where(n => n.Length > 0)
                .Select(n => n[..1].ToUpperInvariant())
                .ToList();
            nuevos[id] = new Progreso(asignaciones.Count, asignaciones.Count(t => t.Estado == "APROBADA"), iniciales);
        }
        progreso = nuevos;

        var falla = !rActividades.Ok ? rActividades.Mensaje : errorTerritorio;
        error = falla == null ? null : string.IsNullOrWhiteSpace(falla) ? "No se pudieron cargar las actividades." : falla;
        cargando = false;
        if (!visible) return;
        Pintar();
    }

    private Window? Ventana() => TopLevel.GetTopLevel(this) as Window;

    private async Task NuevaAsync()
    {
        if (Ventana() is not Window ventana) return;
        var guardado = await new NuevaActividadWindow(cultivos).ShowDialog<bool>(ventana);
        if (guardado) await CargarAsync();
    }

    private async Task AbrirAsync(Actividad actividad)
    {
        if (Ventana() is not Window ventana) return;
        await new ActividadDetalleWindow(actividad, NombreCultivo(actividad.CultivoId), NombreLote(actividad), puedeGestionar, puedeAsignar).ShowDialog(ventana);
        await CargarAsync();
    }

    /// <summary>Apartar insumos: desde una tarjeta para esa actividad, desde el encabezado se elige.</summary>
    private async Task InsumosAsync(Actividad? actividad)
    {
        if (Ventana() is not Window ventana) return;
        var lista = actividades.Where(x => UiActividad.Etiqueta(x.Estado) != "Finalizada" && x.Estado != "Cancelada").ToList();
        await new InsumosActividadWindow(actividad, lista).ShowDialog<bool>(ventana);
    }

    private void Pintar()
    {
        raiz.Children.Clear();

        var acciones = new List<Control>
        {
            UiDron.Btn("Insumos", "outline", "PackagePlus", clic: () => _ = InsumosAsync(null)),
        };
        if (puedeGestionar) acciones.Add(UiDron.Btn("Nueva Actividad", "primary", Ico.Mas, clic: () => _ = NuevaAsync()));
        var cabecera = UiDron.Cabecera("Actividades Agrícolas", "Labores y Tareas de Campo", null, acciones.ToArray());
        cabecera.Margin = new Thickness(0, 0, 0, 20);
        raiz.Children.Add(cabecera);

        if (tareasPendientes > 0) raiz.Children.Add(AvisoPendientes());
        raiz.Children.Add(BarraFiltros());

        if (error != null)
        {
            var t = UiDron.T(error, 14, "#DC2626");
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }

        raiz.Children.Add(lista);
        PintarLista();
    }

    /// <summary>El aviso amarillo del aprendiz, como "Tareas pendientes" del Inicio.</summary>
    private Control AvisoPendientes()
    {
        var plural = tareasPendientes == 1 ? string.Empty : "s";
        var textos = new StackPanel { Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        textos.Children.Add(UiDron.T($"{tareasPendientes} tarea{plural} pendiente{plural}", 14, UiDron.Texto, FontWeight.SemiBold));
        textos.Children.Add(UiDron.T("Tienes actividades asignadas por tu instructor", 12, UiDron.Muted));

        var boton = new Button
        {
            Content = "Ver tareas",
            Padding = new Thickness(14, 6),
            CornerRadius = new CornerRadius(8),
            FontSize = 13,
            FontWeight = FontWeight.SemiBold,
            Background = Brushes.Transparent,
            Foreground = UiDron.Tc("#B08D00"),
            BorderBrush = UiDron.C("#80E6B800"),
            BorderThickness = new Thickness(1),
            VerticalAlignment = VerticalAlignment.Center,
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
        };
        boton.Click += (_, _) => abrir?.Invoke("mis-tareas");

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 12 };
        grid.Children.Add(new Border
        {
            Width = 32,
            Height = 32,
            CornerRadius = new CornerRadius(8),
            Background = UiDron.C("#FFF0A0"),
            VerticalAlignment = VerticalAlignment.Center,
            Child = UiDron.I("ClipboardList", "#B08D00", 16),
        });
        Grid.SetColumn(textos, 1);
        grid.Children.Add(textos);
        Grid.SetColumn(boton, 2);
        grid.Children.Add(boton);

        return new Border
        {
            Background = UiDron.C("#99FFFAD1"),
            BorderBrush = UiDron.C("#66E6B800"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12),
            Margin = new Thickness(0, 0, 0, 16),
            Child = grid,
        };
    }

    private Control BarraFiltros() => UiActividad.Pildoras(Filtros, filtro, ColorFiltro, f =>
    {
        filtro = f;
        Pintar();
    });

    private IEnumerable<Actividad> Filtradas() => actividades
        .Where(a => filtro == "Todas" || UiActividad.Etiqueta(a.Estado) == filtro)
        .OrderByDescending(a => a.Fecha ?? string.Empty, StringComparer.Ordinal);

    private void PintarLista()
    {
        lista.Children.Clear();
        if (cargando)
        {
            lista.Children.Add(UiDron.T("Cargando actividades…", 14, UiDron.Muted));
            return;
        }

        var items = Filtradas().ToList();
        if (items.Count == 0)
        {
            lista.Children.Add(UiCultivo.Vacio(IcoCultivo.Tareas, "No hay actividades en esta categoría",
                "Las actividades que se registren para tus lotes aparecerán aquí."));
            return;
        }

        lista.Children.Add(UiDron.Rejilla(3, 16, items.Select(Tarjeta)));
    }

    private Control Tarjeta(Actividad a)
    {
        var (icono, fondo, tinta) = UiActividad.Icono($"{a.Tipo} {a.Subtipo}");
        var titulo = string.IsNullOrWhiteSpace(a.Subtipo) ? a.Tipo : $"{a.Tipo} — {a.Subtipo}";

        // Encabezado: icono + título a la izquierda, estado a la derecha
        var cabeza = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 8, Margin = new Thickness(0, 0, 0, 8) };
        cabeza.Children.Add(new Border
        {
            Width = 30,
            Height = 30,
            CornerRadius = new CornerRadius(8),
            Background = UiDron.C(fondo),
            VerticalAlignment = VerticalAlignment.Center,
            Child = UiDron.I(icono, tinta, 16),
        });
        var tTitulo = UiDron.T(titulo, 15, UiDron.Texto, FontWeight.SemiBold);
        tTitulo.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(tTitulo, 1);
        cabeza.Children.Add(tTitulo);
        var estado = UiActividad.Estado(a.Estado);
        estado.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(estado, 2);
        cabeza.Children.Add(estado);

        var cuerpo = new StackPanel { Spacing = 0 };
        cuerpo.Children.Add(cabeza);

        var descripcion = UiDron.T(string.IsNullOrWhiteSpace(a.Descripcion) ? "Sin descripción registrada." : a.Descripcion, 13, UiDron.Muted);
        descripcion.MaxLines = 2;
        descripcion.TextTrimming = TextTrimming.CharacterEllipsis;
        descripcion.Margin = new Thickness(0, 0, 0, 12);
        cuerpo.Children.Add(descripcion);

        if (progreso.TryGetValue(a.Id, out var p)) cuerpo.Children.Add(Avance(p));

        // Pie: fecha a la izquierda y Asignar (instructor) o Insumos (aprendiz) a la derecha
        var pie = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        pie.Children.Add(UiDron.T(UiCultivo.Fecha(a.Fecha), 12, UiDron.Muted));
        var enlace = puedeAsignar
            ? UiDron.Fila(4, UiDron.I("UserCheck", UiDron.Primario, 12), UiDron.T("Asignar", 12, UiDron.Primario, FontWeight.SemiBold, false))
            : UiDron.Fila(4, UiDron.I("PackagePlus", "#0369A1", 12), UiDron.T("Insumos", 12, "#0369A1", FontWeight.SemiBold, false));
        Grid.SetColumn(enlace, 1);
        pie.Children.Add(UiCultivo.Clic(enlace, () => _ = puedeAsignar ? AbrirAsync(a) : InsumosAsync(a)));

        var contenedor = new DockPanel();
        var bordePie = new Border
        {
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(0, 8, 0, 0),
            Child = pie,
        };
        DockPanel.SetDock(bordePie, Dock.Bottom);
        contenedor.Children.Add(bordePie);
        contenedor.Children.Add(cuerpo);

        var tarjeta = UiDron.Card(contenedor, new Thickness(16), () => _ = AbrirAsync(a));
        tarjeta.VerticalAlignment = VerticalAlignment.Stretch;
        return tarjeta;
    }

    /// <summary>Avatares de los aprendices, "x de y aprobadas" y la barra verde.</summary>
    private static Control Avance(Progreso p)
    {
        var avatares = new StackPanel { Orientation = Orientation.Horizontal };
        var visibles = p.Iniciales.Take(4).ToList();
        for (var i = 0; i < visibles.Count; i++)
        {
            var (fondo, letra) = ColoresAvatar[i % ColoresAvatar.Length];
            avatares.Children.Add(Avatar(visibles[i], fondo, letra, i == 0 ? 0 : -6));
        }
        if (p.Iniciales.Count > 4) avatares.Children.Add(Avatar($"+{p.Iniciales.Count - 4}", UiDron.MutedFondo, UiDron.Muted, -6));

        var fila = UiDron.Fila(8, avatares, UiDron.T($"{p.Aprobadas} de {p.Total} aprobadas", 12, UiDron.Muted, null, false));
        fila.Margin = new Thickness(0, 0, 0, 8);

        var panel = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        panel.Children.Add(fila);
        panel.Children.Add(UiDron.BarraSimple(p.Total == 0 ? 0 : p.Aprobadas * 100.0 / p.Total, "#22A55A"));
        return panel;
    }

    private static Control Avatar(string texto, string fondo, string letra, double margenIzq) => new Border
    {
        Width = 28,
        Height = 28,
        CornerRadius = new CornerRadius(999),
        Background = UiDron.C(fondo),
        BorderBrush = UiDron.C("#FFFFFF"),
        BorderThickness = new Thickness(2),
        Margin = new Thickness(margenIzq, 0, 0, 0),
        Child = new TextBlock
        {
            Text = texto,
            FontSize = 11,
            FontWeight = FontWeight.Bold,
            Foreground = UiDron.Tc(letra),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        },
    };

    private string NombreCultivo(int id) => cultivos.FirstOrDefault(c => c.Id == id)?.NombreCultivo ?? $"Cultivo #{id}";

    private string NombreLote(Actividad a)
    {
        var lote = lotes.FirstOrDefault(l => l.Id == a.LoteId)?.Nombre ?? $"Lote #{a.LoteId}";
        var sublote = a.SubLoteId is int sid ? sublotes.FirstOrDefault(s => s.Id == sid)?.Nombre : null;
        return sublote == null ? lote : $"{lote} › {sublote}";
    }
}
