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

    private void Pintar()
    {
        raiz.Children.Clear();

        var sinLeer = notificaciones.Count(n => !n.Leida);
        var acciones = new List<Control>();
        if (sinLeer > 0)
        {
            acciones.Add(UiDron.Btn("Marcar todas como leídas", "ghost", Ico.Check, true, () => _ = MarcarTodasAsync()));
        }
        var subtitulo = sinLeer > 0
            ? $"Tienes {sinLeer} sin leer"
            : "Alertas de sensores, vuelos, tareas y novedades";
        var cabecera = UiDron.Cabecera("Notificaciones", subtitulo, null, acciones.ToArray());
        cabecera.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(cabecera);

        var segmentos = UiCultivo.Segmentos(new[] { "Todas", "Sin leer" }, filtro, elegido =>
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

        var visibles = notificaciones.Where(n => filtro == "Todas" || !n.Leida).ToList();
        if (!cargando && visibles.Count == 0)
        {
            lista.Children.Add(UiCultivo.Vacio(Ico.Info,
                filtro == "Todas" ? "No tienes notificaciones" : "Estás al día",
                filtro == "Todas" ? "Cuando haya alertas, tareas o novedades aparecerán aquí." : "No tienes notificaciones sin leer."));
            return;
        }

        foreach (var grupo in visibles.GroupBy(n => Grupo(n.CreadoEn)))
        {
            var titulo = UiDron.T(grupo.Key, 12, UiDron.Muted, FontWeight.SemiBold, false);
            titulo.Margin = new Thickness(4, 8, 0, 0);
            lista.Children.Add(titulo);
            foreach (var n in grupo) lista.Children.Add(Tarjeta(n));
        }
    }

    private Control Tarjeta(Notificacion n)
    {
        var (fondo, tinta, icono) = Estilo(n.Tipo);

        var simbolo = UiDron.I(icono, tinta, 16);
        simbolo.HorizontalAlignment = HorizontalAlignment.Center;
        var circulo = new Border
        {
            Width = 36,
            Height = 36,
            CornerRadius = new CornerRadius(18),
            Background = UiDron.C(fondo),
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 0, 12, 0),
            Child = simbolo,
        };

        var textos = new StackPanel { Spacing = 2 };
        textos.Children.Add(UiDron.T(n.Titulo, 14, UiDron.Texto, n.Leida ? FontWeight.Medium : FontWeight.Bold));
        textos.Children.Add(UiDron.T(n.Mensaje, 12, UiDron.Muted));
        textos.Children.Add(UiDron.T(UiInicio.HaceCuanto(n.CreadoEn), 11, UiDron.Muted));
        Grid.SetColumn(textos, 1);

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
        var borrar = UiDron.Btn(string.Empty, "ghost", Ico.Basura, true, () => _ = EliminarAsync(n));
        borrar.Padding = new Thickness(6);
        derecha.Children.Add(borrar);
        Grid.SetColumn(derecha, 2);

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        grid.Children.Add(circulo);
        grid.Children.Add(textos);
        grid.Children.Add(derecha);

        var tarjeta = new Border
        {
            Background = UiDron.C(n.Leida ? "#FFFFFF" : "#F1F7F2"),
            BorderBrush = UiDron.C(n.Leida ? UiDron.Borde : "#402D7A3E"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(14),
            Child = grid,
        };
        return n.Leida ? tarjeta : UiCultivo.Clic(tarjeta, () => _ = MarcarLeidaAsync(n));
    }

    private static (string Fondo, string Tinta, string Icono) Estilo(string tipo)
    {
        var t = (tipo ?? string.Empty).ToLowerInvariant();
        if (t.Contains("sensor") || t.Contains("alerta") || t.Contains("iot")) return ("#FEE2E2", "#DC2626", Ico.Alerta);
        if (t.Contains("vuelo") || t.Contains("dron") || t.Contains("analisis")) return ("#DBEAFE", "#1D4ED8", Ico.Avion);
        if (t.Contains("tarea") || t.Contains("actividad") || t.Contains("novedad") || t.Contains("entrega")) return (UiCultivo.IconoFondo, UiDron.Primario, IcoCultivo.Tareas);
        if (t.Contains("stock") || t.Contains("inventario") || t.Contains("insumo")) return ("#FEF3C7", "#B45309", Ico.Barras);
        if (t.Contains("cultivo") || t.Contains("cosecha")) return (UiCultivo.IconoFondo, UiDron.Primario, Ico.Hoja);
        if (t.Contains("solicitud") || t.Contains("usuario") || t.Contains("acceso")) return ("#F3E8FF", "#7E22CE", Ico.CheckCirculo);
        return (UiDron.MutedFondo, UiDron.Muted, Ico.Info);
    }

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
        return dia > hoy.AddDays(-7) ? "Esta semana" : "Anteriores";
    }
}
