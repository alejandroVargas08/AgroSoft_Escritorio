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

namespace AgroSoft.Escritorio.Vistas.Tratamientos;

public static class UiTratamiento
{
    private static readonly CultureInfo Colombia = new("es-CO");

    public static string Moneda(double valor) => valor.ToString("C0", Colombia);

    public static string EtiquetaEstado(string estado) => estado == "applied" ? "Aplicado" : "Programado";

    public static Border Estado(string estado) => estado == "applied"
        ? UiDron.Badge("Aplicado", "#569058", "#FFFFFF")
        : UiDron.Badge("Programado", "#DBEAFE", "#1D4ED8");

    public static int OrdenEstado(string estado) => estado == "applied" ? 1 : 0;
}

public class TratamientosView : UserControl
{
    private static readonly CultureInfo Colombia = new("es-CO");

    private readonly StackPanel raiz = new() { Spacing = 0 };
    private readonly StackPanel barra = new() { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 0, 16) };
    private readonly StackPanel lista = new();
    private readonly TextBox txtBusqueda = VentanaModal.Texto("Buscar tratamiento...");
    private readonly bool puedeGestionar;

    private List<Tratamiento> tratamientos = new();
    private List<Incidencia> incidencias = new();

    private string filtro = "Todos";
    private string busqueda = string.Empty;
    private int? filtroIncidencia;
    private bool cargando = true;
    private string? error;
    private bool visible = true;

    public TratamientosView()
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
        var tTratamientos = TratamientosService.ListarAsync();
        var tIncidencias = IncidenciasService.ListarAsync();

        var rTratamientos = await tTratamientos;
        var rIncidencias = await tIncidencias;

        tratamientos = rTratamientos.Dato ?? new List<Tratamiento>();
        incidencias = rIncidencias.Dato ?? new List<Incidencia>();

        var falla = !rTratamientos.Ok ? rTratamientos.Mensaje : !rIncidencias.Ok ? rIncidencias.Mensaje : null;
        error = !rTratamientos.Ok || !rIncidencias.Ok
            ? string.IsNullOrWhiteSpace(falla) ? "No se pudieron cargar los tratamientos." : falla
            : null;
        cargando = false;
        if (!visible) return;
        ArmarFiltros();
        Pintar();
    }

    private Window? Ventana() => TopLevel.GetTopLevel(this) as Window;

    private async Task NuevoAsync()
    {
        if (Ventana() is not Window ventana) return;
        var guardado = await new NuevoTratamientoWindow(incidencias, filtroIncidencia).ShowDialog<bool>(ventana);
        if (guardado) await CargarAsync();
    }

    private async Task AbrirAsync(Tratamiento tratamiento)
    {
        if (Ventana() is not Window ventana) return;
        await new TratamientoDetalleWindow(tratamiento, TituloIncidencia(tratamiento.IncidenciaId), puedeGestionar).ShowDialog(ventana);
        await CargarAsync();
    }

    private void ArmarFiltros()
    {
        barra.Children.Clear();
        barra.Children.Add(txtBusqueda);

        var opciones = new List<(string, object?)> { ("Todas las incidencias", null) };
        opciones.AddRange(incidencias
            .OrderBy(i => i.Titulo, StringComparer.Create(Colombia, true))
            .Select(i => (i.Titulo, (object?)i.Id)));
        var combo = VentanaModal.Opciones(opciones, filtroIncidencia);
        combo.Width = 280;
        combo.SelectionChanged += (_, _) =>
        {
            filtroIncidencia = VentanaModal.Valor(combo) as int?;
            PintarLista();
        };
        barra.Children.Add(combo);
    }

    private void Pintar()
    {
        raiz.Children.Clear();

        Control[] acciones = puedeGestionar
            ? new Control[] { UiDron.Btn("Nuevo tratamiento", "primary", Ico.Mas, clic: () => _ = NuevoAsync()) }
            : Array.Empty<Control>();
        var cabecera = UiDron.Cabecera("Tratamientos", "Productos programados y aplicados para atender las incidencias", null, acciones);
        cabecera.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(cabecera);

        raiz.Children.Add(Resumen());

        var segmentos = UiCultivo.Segmentos(new[] { "Todos", "Programados", "Aplicados" }, filtro, elegido =>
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
            var t = UiDron.T("Cargando tratamientos...", 14, UiDron.Muted);
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }

        raiz.Children.Add(barra);
        raiz.Children.Add(lista);
        PintarLista();
    }

    private Control Resumen()
    {
        var programados = tratamientos.Count(t => t.Estado == "scheduled");
        var aplicados = tratamientos.Count(t => t.Estado == "applied");
        var costoAplicado = tratamientos.Where(t => t.Estado == "applied").Sum(t => t.Costo);

        var grid = UiDron.Rejilla(4, 12, new Control[]
        {
            UiDron.StatCard(Ico.Info, "Total", UiDron.T(tratamientos.Count.ToString(), 20, UiDron.Texto, FontWeight.Bold)),
            UiDron.StatCard(Ico.Calendario, "Programados", UiDron.T(programados.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "blue"),
            UiDron.StatCard(Ico.CheckCirculo, "Aplicados", UiDron.T(aplicados.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "emerald"),
            UiDron.StatCard(Ico.Info, "Costo aplicado", UiDron.T(UiTratamiento.Moneda(costoAplicado), 20, UiDron.Texto, FontWeight.Bold)),
        });
        grid.Margin = new Thickness(0, 0, 0, 24);
        return grid;
    }

    private IEnumerable<Tratamiento> Filtrados()
    {
        var q = Normalizar(busqueda);
        return tratamientos
            .Where(t => filtro switch
            {
                "Programados" => t.Estado == "scheduled",
                "Aplicados" => t.Estado == "applied",
                _ => true,
            })
            .Where(t => filtroIncidencia == null || t.IncidenciaId == filtroIncidencia)
            .Where(t => q.Length == 0 || Normalizar($"{t.Producto} {t.Dosis} {t.Notas} {TituloIncidencia(t.IncidenciaId)}").Contains(q))
            .OrderBy(t => UiTratamiento.OrdenEstado(t.Estado))
            .ThenBy(t => t.Estado == "scheduled" ? t.Fecha ?? string.Empty : string.Empty, StringComparer.Ordinal)
            .ThenByDescending(t => t.Estado == "applied" ? t.Fecha ?? string.Empty : string.Empty, StringComparer.Ordinal);
    }

    private void PintarLista()
    {
        lista.Children.Clear();
        var items = Filtrados().ToList();

        var conteo = UiDron.T($"{items.Count} tratamiento{(items.Count != 1 ? "s" : string.Empty)}", 14, UiDron.Muted);
        conteo.Margin = new Thickness(0, 0, 0, 12);
        lista.Children.Add(conteo);

        if (!cargando && items.Count == 0)
        {
            lista.Children.Add(UiCultivo.Vacio(Ico.Info,
                tratamientos.Count == 0 ? "Sin tratamientos" : "Sin resultados",
                tratamientos.Count == 0 ? "Aún no se ha registrado ningún tratamiento." : "Prueba cambiando la búsqueda o los filtros."));
            return;
        }

        lista.Children.Add(UiDron.Rejilla(3, 12, items.Select(Tarjeta)));
    }

    private Control Tarjeta(Tratamiento t)
    {
        var aplicado = t.Estado == "applied";

        var arriba = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(0, 0, 0, 8) };
        arriba.Children.Add(new Border
        {
            Background = UiDron.C(aplicado ? "#D1FAE5" : "#DBEAFE"),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(6),
            Child = UiDron.I(aplicado ? Ico.CheckCirculo : Ico.Calendario, aplicado ? "#047857" : "#1D4ED8", 16),
        });
        var estado = UiTratamiento.Estado(t.Estado);
        estado.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(estado, 2);
        arriba.Children.Add(estado);

        var producto = UiDron.T(t.Producto, 14, UiDron.Texto, FontWeight.SemiBold);
        producto.Margin = new Thickness(0, 0, 0, 2);

        var incidencia = UiDron.T(TituloIncidencia(t.IncidenciaId), 12, UiDron.Primario, FontWeight.Medium);
        incidencia.MaxLines = 1;
        incidencia.TextTrimming = TextTrimming.CharacterEllipsis;
        incidencia.Margin = new Thickness(0, 0, 0, 6);

        var panel = new StackPanel();
        panel.Children.Add(arriba);
        panel.Children.Add(producto);
        panel.Children.Add(incidencia);

        if (!string.IsNullOrWhiteSpace(t.Dosis))
        {
            var dosis = UiDron.T($"Dosis: {t.Dosis}", 12, UiDron.Muted);
            dosis.Margin = new Thickness(0, 0, 0, 8);
            panel.Children.Add(dosis);
        }

        var pie = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        pie.Children.Add(UiDron.IconoTexto(Ico.Calendario, UiCultivo.Fecha(t.Fecha), UiDron.Muted, 12));
        var costo = UiDron.T(UiTratamiento.Moneda(t.Costo), 12, UiDron.Texto, FontWeight.SemiBold);
        Grid.SetColumn(costo, 1);
        pie.Children.Add(costo);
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
        return UiCultivo.Clic(tarjeta, () => _ = AbrirAsync(t));
    }

    private string TituloIncidencia(int? id) =>
        id is int incidenciaId ? incidencias.FirstOrDefault(i => i.Id == incidenciaId)?.Titulo ?? $"Incidencia #{incidenciaId}" : "Sin incidencia";

    private static string Normalizar(string? texto)
    {
        var d = (texto ?? string.Empty).Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        return new string(d.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
    }
}
