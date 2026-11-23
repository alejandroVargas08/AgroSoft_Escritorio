using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Novedades;

public class NovedadesView : UserControl
{
    private readonly StackPanel raiz = new() { Spacing = 0 };
    private readonly StackPanel barra = new() { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 0, 16) };
    private readonly StackPanel lista = new();
    private readonly TextBox txtBusqueda = VentanaModal.Texto("Buscar novedad...");

    private List<Novedad> novedades = new();
    private Dictionary<int, string> nombresInsumo = new();

    private string filtro = "Pendientes";
    private string busqueda = string.Empty;
    private string? filtroUrgencia;
    private bool cargando = true;
    private string? error;
    private bool visible = true;

    public NovedadesView()
    {
        Content = raiz;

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
        var tNovedades = NovedadesService.BandejaAsync();
        var tInsumos = NovedadesService.InsumosAsync();

        var rNovedades = await tNovedades;
        var rInsumos = await tInsumos;

        novedades = rNovedades.Dato ?? new List<Novedad>();
        nombresInsumo = UiNovedad.Nombres(rInsumos.Ok ? rInsumos.Dato : null);

        error = rNovedades.Ok ? null : string.IsNullOrWhiteSpace(rNovedades.Mensaje) ? "No se pudieron cargar las novedades." : rNovedades.Mensaje;
        cargando = false;
        if (!visible) return;
        Pintar();
    }

    private Window? Ventana() => TopLevel.GetTopLevel(this) as Window;

    private async Task AbrirAsync(Novedad novedad)
    {
        if (Ventana() is not Window ventana) return;
        await new NovedadDetalleWindow(novedad, UiNovedad.Referencia(novedad, nombresInsumo), true, true).ShowDialog(ventana);
        await CargarAsync();
    }

    private void ArmarFiltros()
    {
        barra.Children.Clear();
        barra.Children.Add(txtBusqueda);

        var opciones = new (string, object?)[]
        {
            ("Todas las urgencias", null), ("Alta", "high"), ("Media", "medium"), ("Baja", "low"),
        };
        var combo = VentanaModal.Opciones(opciones, filtroUrgencia);
        combo.Width = 200;
        combo.SelectionChanged += (_, _) =>
        {
            filtroUrgencia = VentanaModal.Valor(combo) as string;
            PintarLista();
        };
        barra.Children.Add(combo);
    }

    private void Pintar()
    {
        raiz.Children.Clear();

        var cabecera = UiDron.Cabecera("Novedades", "Novedades reportadas por los aprendices a tu cargo", null, Array.Empty<Control>());
        cabecera.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(cabecera);

        raiz.Children.Add(Resumen());

        var segmentos = UiCultivo.Segmentos(new[] { "Pendientes", "Atendidas", "Descartadas", "Todas" }, filtro, elegido =>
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
            var t = UiDron.T("Cargando novedades...", 14, UiDron.Muted);
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }

        raiz.Children.Add(barra);
        raiz.Children.Add(lista);
        PintarLista();
    }

    private Control Resumen()
    {
        var pendientes = novedades.Count(n => n.Estado == "pendiente");
        var urgentes = novedades.Count(n => n.Estado == "pendiente" && n.Urgencia == "high");
        var atendidas = novedades.Count(n => n.Estado == "atendida");
        var descartadas = novedades.Count(n => n.Estado == "descartada");

        var grid = UiDron.Rejilla(4, 12, new Control[]
        {
            UiDron.StatCard(Ico.Alerta, "Pendientes", UiDron.T(pendientes.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, pendientes > 0 ? "red" : "emerald"),
            UiDron.StatCard(Ico.Alerta, "Urgentes", UiDron.T(urgentes.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, urgentes > 0 ? "red" : "emerald"),
            UiDron.StatCard(Ico.CheckCirculo, "Atendidas", UiDron.T(atendidas.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "emerald"),
            UiDron.StatCard(Ico.Info, "Descartadas", UiDron.T(descartadas.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "blue"),
        });
        grid.Margin = new Thickness(0, 0, 0, 24);
        return grid;
    }

    private IEnumerable<Novedad> Filtradas()
    {
        var q = UiNovedad.Normalizar(busqueda);
        return novedades
            .Where(n => filtro switch
            {
                "Pendientes" => n.Estado == "pendiente",
                "Atendidas" => n.Estado == "atendida",
                "Descartadas" => n.Estado == "descartada",
                _ => true,
            })
            .Where(n => filtroUrgencia == null || n.Urgencia == filtroUrgencia)
            .Where(n => q.Length == 0 ||
                UiNovedad.Normalizar($"{n.Descripcion} {n.Reportante} {UiNovedad.EtiquetaTipo(n.Tipo)} {UiNovedad.Referencia(n, nombresInsumo)}").Contains(q))
            .OrderBy(n => UiNovedad.OrdenEstado(n.Estado))
            .ThenBy(n => n.Estado == "pendiente" ? UiNovedad.OrdenUrgencia(n.Urgencia) : 0)
            .ThenByDescending(n => n.CreadoEn, StringComparer.Ordinal);
    }

    private void PintarLista()
    {
        lista.Children.Clear();
        var items = Filtradas().ToList();

        var conteo = UiDron.T($"{items.Count} novedad{(items.Count != 1 ? "es" : string.Empty)}", 14, UiDron.Muted);
        conteo.Margin = new Thickness(0, 0, 0, 12);
        lista.Children.Add(conteo);

        if (!cargando && items.Count == 0)
        {
            lista.Children.Add(UiCultivo.Vacio(Ico.CheckCirculo,
                novedades.Count == 0 ? "Sin novedades" : "Sin resultados",
                novedades.Count == 0 ? "Tus aprendices no han reportado novedades." : "Prueba cambiando el estado, la búsqueda o la urgencia."));
            return;
        }

        lista.Children.Add(UiDron.Rejilla(3, 12, items.Select(n => UiNovedad.Tarjeta(n, true, nombresInsumo, () => _ = AbrirAsync(n)))));
    }
}
