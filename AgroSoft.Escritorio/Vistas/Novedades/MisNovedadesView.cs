using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Novedades;

public class MisNovedadesView : UserControl
{
    private readonly StackPanel raiz = new() { Spacing = 0 };
    private readonly StackPanel lista = new();

    private List<Novedad> novedades = new();
    private List<InsumoOpcion> insumos = new();
    private Dictionary<int, string> nombresInsumo = new();

    private string filtro = "Todas";
    private bool cargando = true;
    private string? error;
    private bool visible = true;

    public MisNovedadesView()
    {
        Content = raiz;
        DetachedFromVisualTree += (_, _) => visible = false;
        Pintar();
        _ = CargarAsync();
    }

    private async Task CargarAsync()
    {
        var tNovedades = NovedadesService.MiasAsync();
        var tInsumos = NovedadesService.InsumosAsync();

        var rNovedades = await tNovedades;
        var rInsumos = await tInsumos;

        novedades = rNovedades.Dato ?? new List<Novedad>();
        insumos = rInsumos.Ok ? rInsumos.Dato ?? new List<InsumoOpcion>() : new List<InsumoOpcion>();
        nombresInsumo = UiNovedad.Nombres(insumos);

        error = rNovedades.Ok ? null : string.IsNullOrWhiteSpace(rNovedades.Mensaje) ? "No se pudieron cargar tus novedades." : rNovedades.Mensaje;
        cargando = false;
        if (!visible) return;
        Pintar();
    }

    private Window? Ventana() => TopLevel.GetTopLevel(this) as Window;

    private async Task NuevaAsync()
    {
        if (Ventana() is not Window ventana) return;

        var rTareas = await InicioService.MisTareasAsync();
        var actividades = (rTareas.Dato ?? new List<Asignacion>())
            .Where(a => a.Actividad != null)
            .Select(a => a.Actividad!)
            .GroupBy(a => a.Id)
            .Select(g => g.First())
            .ToList();

        var guardado = await new ReportarNovedadWindow(insumos, actividades).ShowDialog<bool>(ventana);
        if (guardado) await CargarAsync();
    }

    private async Task AbrirAsync(Novedad novedad)
    {
        if (Ventana() is not Window ventana) return;
        await new NovedadDetalleWindow(novedad, UiNovedad.Referencia(novedad, nombresInsumo), false, false).ShowDialog(ventana);
    }

    private void Pintar()
    {
        raiz.Children.Clear();

        var acciones = new Control[] { UiDron.Btn("Reportar novedad", "primary", Ico.Mas, clic: () => _ = NuevaAsync()) };
        var cabecera = UiDron.Cabecera("Mis Novedades", "Novedades que reportaste y la respuesta de tu instructor", null, acciones);
        cabecera.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(cabecera);

        raiz.Children.Add(Resumen());

        var segmentos = UiCultivo.Segmentos(new[] { "Todas", "Pendientes", "Atendidas", "Descartadas" }, filtro, elegido =>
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

        raiz.Children.Add(lista);
        PintarLista();
    }

    private Control Resumen()
    {
        var pendientes = novedades.Count(n => n.Estado == "pendiente");
        var atendidas = novedades.Count(n => n.Estado == "atendida");
        var descartadas = novedades.Count(n => n.Estado == "descartada");

        var grid = UiDron.Rejilla(4, 12, new Control[]
        {
            UiDron.StatCard(Ico.Info, "Total", UiDron.T(novedades.Count.ToString(), 20, UiDron.Texto, FontWeight.Bold)),
            UiDron.StatCard(Ico.Alerta, "Pendientes", UiDron.T(pendientes.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, pendientes > 0 ? "red" : "emerald"),
            UiDron.StatCard(Ico.CheckCirculo, "Atendidas", UiDron.T(atendidas.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "emerald"),
            UiDron.StatCard(Ico.Info, "Descartadas", UiDron.T(descartadas.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "blue"),
        });
        grid.Margin = new Thickness(0, 0, 0, 24);
        return grid;
    }

    private IEnumerable<Novedad> Filtradas() => novedades
        .Where(n => filtro switch
        {
            "Pendientes" => n.Estado == "pendiente",
            "Atendidas" => n.Estado == "atendida",
            "Descartadas" => n.Estado == "descartada",
            _ => true,
        })
        .OrderBy(n => UiNovedad.OrdenEstado(n.Estado))
        .ThenByDescending(n => n.CreadoEn, StringComparer.Ordinal);

    private void PintarLista()
    {
        lista.Children.Clear();
        var items = Filtradas().ToList();

        if (!cargando && items.Count == 0)
        {
            lista.Children.Add(UiCultivo.Vacio(Ico.Info,
                novedades.Count == 0 ? "Sin novedades" : "Sin resultados",
                novedades.Count == 0 ? "Aún no has reportado ninguna novedad. Usa el botón Reportar novedad." : "No hay novedades con este estado."));
            return;
        }

        lista.Children.Add(UiDron.Rejilla(3, 12, items.Select(n => UiNovedad.Tarjeta(n, false, nombresInsumo, () => _ = AbrirAsync(n)))));
    }
}
