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

namespace AgroSoft.Escritorio.Vistas.Actividades;

public static class UiActividad
{
    public static readonly string[] Tipos =
    {
        "Siembra", "Riego", "Fertilización", "Control de plagas", "Poda", "Deshierbe", "Cosecha", "Mantenimiento", "Otro",
    };

    public static Border Estado(string estado) => estado switch
    {
        "Pendiente" => UiDron.Badge("Pendiente", "#FEF3C7", "#B45309"),
        "En_progreso" => UiDron.Badge("En progreso", "#DBEAFE", "#1D4ED8"),
        "Finalizada" => UiDron.Badge("Finalizada", "#569058", "#FFFFFF"),
        "Cancelada" => UiDron.Badge("Cancelada", "#FEE2E2", "#B91C1C"),
        _ => UiDron.Badge(estado, UiDron.MutedFondo, UiDron.Muted),
    };
}

public class ActividadesView : UserControl
{
    private static readonly CultureInfo Colombia = new("es-CO");

    private readonly StackPanel raiz = new() { Spacing = 0 };
    private readonly StackPanel barra = new() { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 0, 16) };
    private readonly StackPanel lista = new();
    private readonly TextBox txtBusqueda = VentanaModal.Texto("Buscar actividad...");
    private readonly bool puedeGestionar;
    private readonly bool puedeAsignar;

    private List<Actividad> actividades = new();
    private List<Cultivo> cultivos = new();
    private List<Lote> lotes = new();
    private List<SubLote> sublotes = new();

    private string filtro = "Todas";
    private string busqueda = string.Empty;
    private int? filtroCultivo;
    private bool cargando = true;
    private string? error;
    private bool visible = true;

    public ActividadesView()
    {
        Content = raiz;
        puedeGestionar = SesionActual.Usuario?.Puede(PermisosActividades.Gestionar) == true;
        puedeAsignar = SesionActual.Usuario?.Puede(PermisosActividades.Asignar) == true;

        txtBusqueda.Width = 280;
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
        var tActividades = ActividadesService.ListarAsync();
        var tTerritorio = TerritorioService.CargarTodoAsync();

        var rActividades = await tActividades;
        var (l, s, errorTerritorio) = await tTerritorio;
        var listaCultivos = await CultivosService.ListarDeLotesAsync(l.Select(x => x.Id));

        actividades = rActividades.Dato ?? new List<Actividad>();
        lotes = l;
        sublotes = s;
        cultivos = listaCultivos;

        var falla = !rActividades.Ok ? rActividades.Mensaje : errorTerritorio;
        error = falla == null ? null : string.IsNullOrWhiteSpace(falla) ? "No se pudieron cargar las actividades." : falla;
        cargando = false;
        if (!visible) return;
        ArmarFiltros();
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

    private void ArmarFiltros()
    {
        barra.Children.Clear();
        barra.Children.Add(txtBusqueda);

        var opciones = new List<(string, object?)> { ("Todos los cultivos", null) };
        opciones.AddRange(cultivos.OrderBy(c => c.NombreCultivo, StringComparer.Create(Colombia, true)).Select(c => (c.NombreCultivo, (object?)c.Id)));
        var combo = VentanaModal.Opciones(opciones, filtroCultivo);
        combo.Width = 240;
        combo.SelectionChanged += (_, _) =>
        {
            filtroCultivo = VentanaModal.Valor(combo) as int?;
            PintarLista();
        };
        barra.Children.Add(combo);
    }

    private void Pintar()
    {
        raiz.Children.Clear();

        Control[] acciones = puedeGestionar
            ? new Control[] { UiDron.Btn("Nueva actividad", "primary", Ico.Mas, clic: () => _ = NuevaAsync()) }
            : Array.Empty<Control>();
        var cabecera = UiDron.Cabecera("Actividades", "Siembras, fertilizaciones y cosechas con responsables, insumos y horas", null, acciones);
        cabecera.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(cabecera);

        raiz.Children.Add(Resumen());

        var segmentos = UiCultivo.Segmentos(new[] { "Todas", "Pendientes", "En progreso", "Finalizadas" }, filtro, elegido =>
        {
            filtro = elegido;
            PintarLista();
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
            var t = UiDron.T("Cargando actividades...", 14, UiDron.Muted);
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }

        raiz.Children.Add(barra);
        raiz.Children.Add(lista);
        PintarLista();
    }

    private Control Resumen()
    {
        var pendientes = actividades.Count(a => a.Estado == "Pendiente");
        var enProgreso = actividades.Count(a => a.Estado == "En_progreso");
        var costo = actividades.Where(a => a.Estado != "Cancelada").Sum(a => a.CostoManoObra);

        var grid = UiDron.Rejilla(4, 12, new Control[]
        {
            UiDron.StatCard(IcoCultivo.Tareas, "Actividades", UiDron.T(actividades.Count.ToString(), 20, UiDron.Texto, FontWeight.Bold)),
            UiDron.StatCard(Ico.Calendario, "Pendientes", UiDron.T(pendientes.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "amber"),
            UiDron.StatCard(Ico.Play, "En progreso", UiDron.T(enProgreso.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "blue"),
            UiDron.StatCard(Ico.Barras, "Mano de obra", UiDron.T(UiCultivo.Pesos(costo), 20, UiDron.Texto, FontWeight.Bold), null, "emerald"),
        });
        grid.Margin = new Thickness(0, 0, 0, 24);
        return grid;
    }

    private IEnumerable<Actividad> Filtradas()
    {
        var q = Normalizar(busqueda);
        return actividades
            .Where(a => filtro switch
            {
                "Pendientes" => a.Estado == "Pendiente",
                "En progreso" => a.Estado == "En_progreso",
                "Finalizadas" => a.Estado == "Finalizada",
                _ => true,
            })
            .Where(a => filtroCultivo == null || a.CultivoId == filtroCultivo)
            .Where(a => q.Length == 0 || Normalizar($"{a.Nombre} {a.Tipo} {a.Subtipo}").Contains(q))
            .OrderByDescending(a => a.Fecha ?? string.Empty, StringComparer.Ordinal);
    }

    private void PintarLista()
    {
        lista.Children.Clear();
        var items = Filtradas().ToList();

        var conteo = UiDron.T($"{items.Count} actividad{(items.Count != 1 ? "es" : string.Empty)}", 14, UiDron.Muted);
        conteo.Margin = new Thickness(0, 0, 0, 12);
        lista.Children.Add(conteo);

        if (!cargando && items.Count == 0)
        {
            lista.Children.Add(UiCultivo.Vacio(IcoCultivo.Tareas, "No hay actividades",
                actividades.Count == 0 ? "Aún no se han registrado actividades." : "Prueba cambiando la búsqueda o los filtros."));
            return;
        }

        var filas = items.Select(a => new Control[]
        {
            NombreYTipo(a),
            UiCultivo.Celda(NombreCultivo(a.CultivoId)),
            UiCultivo.Celda(NombreLote(a)),
            UiCultivo.Celda(UiCultivo.Fecha(a.Fecha)),
            UiCultivo.Celda($"{UiCultivo.Numero(a.HorasActividad, 1)} h"),
            UiCultivo.Celda(UiCultivo.Pesos(a.CostoManoObra), UiDron.Texto, FontWeight.SemiBold),
            UiActividad.Estado(a.Estado),
            UiDron.Btn("Ver", "ghost", null, true, () => _ = AbrirAsync(a)),
        }).ToList();

        lista.Children.Add(UiCultivo.Tabla(
            new[] { "Actividad", "Cultivo", "Lote", "Fecha", "Horas", "Mano de obra", "Estado", string.Empty },
            "Auto,Auto,Auto,Auto,Auto,Auto,Auto,*", filas));
    }

    private static Control NombreYTipo(Actividad a)
    {
        var panel = new StackPanel { Spacing = 1 };
        panel.Children.Add(UiCultivo.Celda(string.IsNullOrWhiteSpace(a.Nombre) ? a.Tipo : a.Nombre, UiDron.Texto, FontWeight.SemiBold));
        var detalle = string.IsNullOrWhiteSpace(a.Subtipo) ? a.Tipo : $"{a.Tipo} · {a.Subtipo}";
        panel.Children.Add(UiDron.T(detalle, 11, UiDron.Primario, FontWeight.Medium, false));
        return panel;
    }

    private string NombreCultivo(int id) => cultivos.FirstOrDefault(c => c.Id == id)?.NombreCultivo ?? $"Cultivo #{id}";

    private string NombreLote(Actividad a)
    {
        var lote = lotes.FirstOrDefault(l => l.Id == a.LoteId)?.Nombre ?? $"Lote #{a.LoteId}";
        var sublote = a.SubLoteId is int sid ? sublotes.FirstOrDefault(s => s.Id == sid)?.Nombre : null;
        return sublote == null ? lote : $"{lote} › {sublote}";
    }

    private static string Normalizar(string? texto)
    {
        var d = (texto ?? string.Empty).Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        return new string(d.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
    }
}
