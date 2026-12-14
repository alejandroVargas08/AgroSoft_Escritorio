using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using AgroSoft.Escritorio.Vistas.Inicio;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace AgroSoft.Escritorio.Vistas.Notificaciones;

public class NotificacionesView : UserControl
{
    private readonly StackPanel raiz = new() { Spacing = 0 };
    private readonly StackPanel lista = new() { Spacing = 8 };

    private List<Notificacion> notificaciones = new();
    private string filtro = "Todas";
    private string? error;
    private string firma = string.Empty;
    private bool cargando = true;
    private bool visible = true;

    public NotificacionesView()
    {
        Content = raiz;

        AttachedToVisualTree += (_, _) =>
        {
            visible = true;
            AvisosEnVivo.Cambio -= AlCambiar;
            AvisosEnVivo.Cambio += AlCambiar;
        };
        DetachedFromVisualTree += (_, _) =>
        {
            visible = false;
            AvisosEnVivo.Cambio -= AlCambiar;
        };

        Pintar();
        _ = CargarAsync();
    }

    private async Task CargarAsync()
    {
        if (SesionActual.Usuario is not { } sesion)
        {
            error = "Tu sesión expiró. Vuelve a iniciar sesión.";
            cargando = false;
            Pintar();
            return;
        }

        var r = await NotificacionesService.ListarAsync(sesion.Id);
        if (!visible) return;

        notificaciones = Ordenar(r.Dato);
        firma = Firma();
        error = r.Ok ? null : string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudieron cargar las notificaciones." : r.Mensaje;
        cargando = false;
        Pintar();
    }

    private void AlCambiar() => _ = RefrescarAsync();

    private async Task RefrescarAsync()
    {
        if (SesionActual.Usuario is not { } sesion) return;
        var r = await NotificacionesService.ListarAsync(sesion.Id);
        if (!visible || !r.Ok) return;

        var nuevas = Ordenar(r.Dato);
        notificaciones = nuevas;
        var nueva = Firma();
        if (nueva == firma) return;
        firma = nueva;
        error = null;
        Pintar();
    }

    private static List<Notificacion> Ordenar(List<Notificacion>? origen) =>
        (origen ?? new List<Notificacion>()).OrderByDescending(n => n.CreadoEn, StringComparer.Ordinal).ToList();

    private string Firma() => string.Join(",", notificaciones.Select(n => $"{n.Id}{(n.Leida ? "l" : "n")}"));

    private async Task MarcarLeidaAsync(Notificacion n)
    {
        if (n.Leida) return;
        n.Leida = true;
        firma = Firma();
        Pintar();
        var r = await NotificacionesService.MarcarLeidaAsync(n.Id);
        if (!r.Ok) await CargarAsync();
        await AvisosEnVivo.RefrescarAsync();
    }

    private async Task MarcarTodasAsync()
    {
        var pendientes = notificaciones.Where(n => !n.Leida).ToList();
        if (pendientes.Count == 0) return;
        foreach (var n in pendientes) n.Leida = true;
        firma = Firma();
        Pintar();
        var respuestas = await Task.WhenAll(pendientes.Select(n => NotificacionesService.MarcarLeidaAsync(n.Id)));
        if (respuestas.Any(x => !x.Ok)) await CargarAsync();
        await AvisosEnVivo.RefrescarAsync();
    }

    private async Task EliminarAsync(Notificacion n)
    {
        notificaciones.Remove(n);
        firma = Firma();
        Pintar();
        var r = await NotificacionesService.EliminarAsync(n.Id);
        await AvisosEnVivo.RefrescarAsync();
        if (r.Ok) return;
        await CargarAsync();
        error = string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo eliminar la notificación." : r.Mensaje;
        Pintar();
    }

    private string filtroTipo = "Todos los tipos";

    // Categorías de la web: cada una agrupa los tipos que manda el backend
    private static readonly (string Etiqueta, string[] Tipos)[] Categorias =
    {
        ("Sensor", new[] { "alerta_sensor" }),
        ("Stock", new[] { "stock_bajo" }),
        ("Tarea", new[] { "tarea", "tarea_proxima" }),
        ("Diagnóstico", new[] { "diagnostico_completado" }),
        ("Novedad", new[] { "novedad" }),
        ("Solicitud", new[] { "solicitud" }),
    };

    // Chip elegido difuminado con su color: (fondo, borde, texto)
    private static readonly Dictionary<string, (string, string, string)> ColorChip = new()
    {
        ["Todas"] = ("#F0F9FF", "#7DD3FC", "#0369A1"),
        ["Sin leer"] = ("#ECFDF5", "#6EE7B7", "#047857"),
        ["Leídas"] = ("#F1F5F9", "#CBD5E1", "#334155"),
        ["Todos los tipos"] = ("#F0F9FF", "#7DD3FC", "#0369A1"),
        ["Sensor"] = ("#FEF2F2", "#FECACA", "#DC2626"),
        ["Stock"] = ("#FFF3E0", "#66F16C07", "#F16C07"),
        ["Tarea"] = ("#FFFAD1", "#80E6B800", "#B08D00"),
        ["Diagnóstico"] = ("#FAF5FF", "#E9D5FF", "#9333EA"),
        ["Novedad"] = ("#FFFBEB", "#FCD34D", "#B45309"),
        ["Solicitud"] = ("#ECFEFF", "#A5F3FC", "#0E7490"),
    };

    private void Pintar()
    {
        raiz.Children.Clear();

        var sinLeer = notificaciones.Count(n => !n.Leida);
        var marcar = UiDron.Btn("Marcar todas como leídas", "outline", Ico.Check, false, () => _ = MarcarTodasAsync());
        marcar.IsEnabled = sinLeer > 0;
        var cabecera = UiDron.Cabecera("Notificaciones", $"{sinLeer} sin leer", null, marcar);
        cabecera.Margin = new Thickness(0, 0, 0, 20);
        raiz.Children.Add(cabecera);

        // Filtros de lectura | filtros de tipo
        var filtros = new WrapPanel { ItemSpacing = 8, LineSpacing = 8, Margin = new Thickness(0, 0, 0, 16) };
        filtros.Children.Add(AgroSoft.Escritorio.Vistas.Actividades.UiActividad.Pildoras(new[] { "Todas", "Sin leer", "Leídas" }, filtro, ColorChip, f =>
        {
            filtro = f;
            Pintar();
        }));
        filtros.Children.Add(new Border { Width = 1, Height = 20, Background = UiDron.C(UiDron.Borde), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(4, 6, 4, 0) });
        filtros.Children.Add(AgroSoft.Escritorio.Vistas.Actividades.UiActividad.Pildoras(new[] { "Todos los tipos" }.Concat(Categorias.Select(c => c.Etiqueta)), filtroTipo, ColorChip, f =>
        {
            filtroTipo = f;
            Pintar();
        }));
        foreach (var hijo in filtros.Children.OfType<StackPanel>()) hijo.Margin = new Thickness(0);
        raiz.Children.Add(filtros);

        if (error != null)
        {
            var t = UiDron.T(error, 14, "#DC2626");
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }
        if (cargando)
        {
            var t = UiDron.T("Cargando notificaciones...", 14, UiDron.Muted);
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }

        raiz.Children.Add(lista);
        PintarLista();
    }

    private void PintarLista()
    {
        lista.Children.Clear();

        var tipos = Categorias.FirstOrDefault(c => c.Etiqueta == filtroTipo).Tipos;
        var visibles = notificaciones
            .Where(n => filtro == "Todas" || (filtro == "Sin leer" ? !n.Leida : n.Leida))
            .Where(n => tipos == null || tipos.Contains(n.Tipo))
            .ToList();
        if (!cargando && visibles.Count == 0)
        {
            lista.Children.Add(UiCultivo.Vacio("Bell",
                filtro == "Sin leer" ? "Estás al día" : "No hay notificaciones",
                filtro == "Sin leer" ? "No tienes notificaciones sin leer." : "Cuando haya alertas, tareas o novedades aparecerán aquí."));
            return;
        }

        foreach (var grupo in visibles.GroupBy(n => Grupo(n.CreadoEn)))
        {
            var titulo = UiDron.T(grupo.Key.ToUpper(Colombia), 13, UiDron.Muted, FontWeight.SemiBold, false);
            titulo.Margin = new Thickness(0, 8, 0, 4);
            lista.Children.Add(titulo);
            foreach (var n in grupo) lista.Children.Add(Tarjeta(n));
        }
    }

    private static readonly CultureInfo Colombia = new("es-CO");

    private Control Tarjeta(Notificacion n)
    {
        var (fondo, tinta, icono, etiqueta) = Estilo(n.Tipo, n.Titulo);

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 14 };
        grid.Children.Add(new Border
        {
            Width = 40,
            Height = 40,
            CornerRadius = new CornerRadius(10),
            Background = UiDron.C(fondo),
            VerticalAlignment = VerticalAlignment.Top,
            Child = UiDron.I(icono, tinta, 18),
        });

        var textos = new StackPanel { Spacing = 3 };
        textos.Children.Add(UiDron.T(n.Titulo, 15, UiDron.Texto, n.Leida ? FontWeight.Medium : FontWeight.Bold));
        textos.Children.Add(UiDron.T(n.Mensaje, 13, UiDron.Muted));
        textos.Children.Add(UiDron.T(UiInicio.HaceCuanto(n.CreadoEn), 12, UiDron.Muted));
        Grid.SetColumn(textos, 1);
        grid.Children.Add(textos);

        var derecha = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Top };
        if (!n.Leida)
        {
            derecha.Children.Add(new Border
            {
                Width = 8,
                Height = 8,
                CornerRadius = new CornerRadius(4),
                Background = UiDron.C(UiDron.Primario),
                VerticalAlignment = VerticalAlignment.Center,
            });
        }
        derecha.Children.Add(UiDron.Badge(etiqueta, UiDron.MutedFondo, UiDron.Muted));
        Grid.SetColumn(derecha, 2);
        grid.Children.Add(derecha);

        var tarjeta = new Border
        {
            Background = UiDron.C(n.Leida ? "#FFFFFF" : "#F1F7F2"),
            BorderBrush = UiDron.C(n.Leida ? UiDron.Borde : "#402D7A3E"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(20, 16),
            Opacity = n.Leida ? 0.75 : 1,
            Child = grid,
        };
        return n.Leida ? tarjeta : UiCultivo.Clic(tarjeta, () => _ = MarcarLeidaAsync(n));
    }

    /// <summary>Icono, color y etiqueta por tipo, como la web. Las de tarea cambian de icono según el título.</summary>
    private static (string Fondo, string Tinta, string Icono, string Etiqueta) Estilo(string tipo, string titulo)
    {
        (string, string, string, string) b = tipo switch
        {
            "tarea" or "tarea_proxima" => ("#DBEAFE", "#3B82F6", "CalendarDays", "Tarea"),
            "alerta_sensor" => ("#FEE2E2", "#EF4444", "Cpu", "Sensor"),
            "stock_bajo" => ("#FFF3E0", "#F16C07", "Package", "Stock"),
            "novedad" => ("#FEF3C7", "#D97706", "CircleExclamationPoint", "Novedad"),
            "diagnostico_completado" => ("#F3E8FF", "#A855F7", "Bug", "Diagnóstico"),
            "incidencia" => ("#FEE2E2", "#EF4444", "TriangleExclamationPoint", "Incidencia"),
            "solicitud" => ("#CFFAFE", "#0891B2", "UserCheck", "Solicitud"),
            _ => (UiCultivo.IconoFondo, UiDron.Primario, "Bell", "Sistema"),
        };
        if (tipo is not ("tarea" or "tarea_proxima")) return b;

        var t = (titulo ?? string.Empty).ToLowerInvariant();
        bool Tiene(params string[] claves) => claves.Any(t.Contains);
        if (Tiene("devuelta", "devolvio")) return ("#FEE2E2", "#DC2626", "RotateCcw", b.Item4);
        if (Tiene("aprobada", "aprobo")) return ("#D1FAE5", "#059669", "CircleCheck", b.Item4);
        if (Tiene("novedad atendida", "respondio")) return ("#D1FAE5", "#059669", "MessageSquareText", b.Item4);
        if (Tiene("entrega", "recibida", "por revisar")) return ("#FFF3E0", "#F16C07", "Inbox", b.Item4);
        if (Tiene("recordatorio", "por vencer", "cambio de fecha", "vence")) return ("#FFF3E0", "#F16C07", "CalendarClock", b.Item4);
        if (Tiene("comentario", "mensaje")) return ("#E0F2FE", "#0284C7", "MessageSquare", b.Item4);
        if (Tiene("nueva tarea", "asignada", "asignaron")) return ("#FFFAD1", "#E6B800", "ClipboardList", b.Item4);
        if (Tiene("bienvenid")) return ("#D1FAE5", "#059669", "UserCheck", b.Item4);
        return b;
    }

    /// <summary>Hoy, Ayer, o la fecha larga ("8 de diciembre de 2026").</summary>
    private static string Grupo(string creadoEn)
    {
        if (!DateTime.TryParse(creadoEn, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var fecha))
        {
            return "Anteriores";
        }
        var dia = fecha.ToLocalTime().Date;
        var hoy = DateTime.Today;
        if (dia == hoy) return "Hoy";
        if (dia == hoy.AddDays(-1)) return "Ayer";
        return dia.ToString("d 'de' MMMM 'de' yyyy", Colombia);
    }
}
