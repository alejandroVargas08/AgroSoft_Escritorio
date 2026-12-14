using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace AgroSoft.Escritorio.Vistas.Drones;

public partial class VuelosView : UserControl
{
    private static readonly (string Valor, string Texto)[] Estados =
    {
        ("REGISTRADO", "Registrado"),
        ("CON_IMAGENES", "Con imágenes"),
        ("ANALIZANDO", "Analizando"),
        ("ANALIZADO", "Analizado"),
        ("ERROR", "Error"),
    };

    private readonly Action<Control> navegar;
    private readonly bool puedeCrear;
    private readonly bool puedeCargar;
    private readonly DispatcherTimer temporizador = new() { Interval = TimeSpan.FromSeconds(5) };
    private readonly TextBox txtBuscar = new() { PlaceholderText = "Buscar por nombre o lote..." };
    private readonly ComboBox cmbDron = new();
    private readonly ComboBox cmbLote = new();
    private readonly ComboBox cmbEstado = new();
    private readonly StackPanel resultados = new() { Spacing = 16 };
    private readonly Border avisoSinDrones;
    private readonly Button btnNuevo;
    private List<Dron> drones = new();
    private List<LoteSimple> lotes = new();
    private List<Vuelo> vuelos = new();
    private string? error;
    private bool cargando = true;
    private bool visible = true;

    public VuelosView() : this(_ => { })
    {
    }

    public VuelosView(Action<Control> navegar, int? dronId = null, int? loteId = null)
    {
        InitializeComponent();
        this.navegar = navegar;
        puedeCrear = SesionActual.Usuario?.Puede(Permisos.GestionarVuelos) == true;
        puedeCargar = SesionActual.Usuario?.Puede(Permisos.CargarImagenes) == true;

        btnNuevo = UiDron.Btn("Nuevo vuelo", "primary", Ico.Mas, clic: () => _ = NuevoAsync());
        btnNuevo.IsVisible = puedeCrear;
        Raiz.Children.Add(UiDron.Cabecera("Vuelos", "Registro de vuelos de dron", () => navegar(new DronesView(navegar)), btnNuevo));

        avisoSinDrones = UiDron.Aviso("No hay drones activos. Registra o activa un dron para poder crear vuelos.", "aviso");
        avisoSinDrones.IsVisible = false;
        Raiz.Children.Add(avisoSinDrones);

        foreach (var combo in new[] { cmbDron, cmbLote, cmbEstado }) combo.Classes.Add("formulario");
        txtBuscar.Classes.Add("formulario");
        cmbDron.Items.Add(new ComboBoxItem { Content = "Todos los drones", Tag = null });
        cmbLote.Items.Add(new ComboBoxItem { Content = "Todos los lotes", Tag = null });
        cmbEstado.Items.Add(new ComboBoxItem { Content = "Todos los estados", Tag = null });
        foreach (var (valor, texto) in Estados) cmbEstado.Items.Add(new ComboBoxItem { Content = texto, Tag = valor });
        cmbDron.SelectedIndex = 0;
        cmbLote.SelectedIndex = 0;
        cmbEstado.SelectedIndex = 0;
        DronInicial = dronId;
        LoteInicial = loteId;

        Raiz.Children.Add(UiDron.Rejilla(4, 12, new Control[] { txtBuscar, cmbDron, cmbLote, cmbEstado }));
        Raiz.Children.Add(resultados);

        txtBuscar.TextChanged += (_, _) => PintarLista();
        cmbEstado.SelectionChanged += (_, _) => PintarLista();
        cmbDron.SelectionChanged += (_, _) => { if (!cargando) _ = CargarVuelosAsync(); };
        cmbLote.SelectionChanged += (_, _) => { if (!cargando) _ = CargarVuelosAsync(); };

        temporizador.Tick += async (_, _) => await CargarVuelosAsync(true);
        DetachedFromVisualTree += (_, _) =>
        {
            visible = false;
            temporizador.Stop();
        };

        PintarLista();
        _ = CargarAsync();
    }

    private int? DronInicial { get; }
    private int? LoteInicial { get; }

    private static int? Id(ComboBox combo) => (combo.SelectedItem as ComboBoxItem)?.Tag as int?;

    private async Task CargarAsync()
    {
        var rDrones = await DronesService.ListarDronesAsync();
        var rLotes = await DronesService.ListarLotesAsync();
        drones = rDrones.Dato ?? new List<Dron>();
        lotes = rLotes.Dato ?? new List<LoteSimple>();

        foreach (var d in drones) cmbDron.Items.Add(new ComboBoxItem { Content = d.Nombre, Tag = d.Id });
        foreach (var l in lotes) cmbLote.Items.Add(new ComboBoxItem { Content = l.Nombre, Tag = l.Id });
        cmbDron.SelectedItem = cmbDron.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (i.Tag as int?) == DronInicial) ?? cmbDron.Items[0];
        cmbLote.SelectedItem = cmbLote.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (i.Tag as int?) == LoteInicial) ?? cmbLote.Items[0];

        var activos = drones.Count(d => d.Activo);
        avisoSinDrones.IsVisible = puedeCrear && activos == 0;
        btnNuevo.IsEnabled = activos > 0;

        await CargarVuelosAsync();
    }

    private async Task CargarVuelosAsync(bool silencioso = false)
    {
        if (!visible) return;
        if (!silencioso)
        {
            cargando = true;
            PintarLista();
        }
        var r = await DronesService.ListarVuelosAsync(Id(cmbDron), Id(cmbLote));
        if (!visible) return;
        if (r.Ok) vuelos = r.Dato ?? new List<Vuelo>();
        error = r.Ok ? null : $"No se pudieron cargar los vuelos. {r.Mensaje}";
        cargando = false;
        PintarLista();

        var analizando = vuelos.Any(v => v.Estado == "ANALIZANDO");
        if (analizando && !temporizador.IsEnabled) temporizador.Start();
        if (!analizando && temporizador.IsEnabled) temporizador.Stop();
    }

    private void PintarLista()
    {
        resultados.Children.Clear();
        if (error != null)
        {
            resultados.Children.Add(UiDron.Aviso(error, accion: UiDron.Btn("Reintentar", "outline", chico: true, clic: () => _ = CargarVuelosAsync())));
        }
        if (cargando)
        {
            resultados.Children.Add(UiDron.Rejilla(3, 16, Enumerable.Range(0, 6).Select(_ => (Control)UiDron.Esqueleto(160))));
            return;
        }

        var texto = (txtBuscar.Text ?? string.Empty).Trim().ToLowerInvariant();
        var estado = (cmbEstado.SelectedItem as ComboBoxItem)?.Tag as string;
        var lista = vuelos
            .Where(v => estado == null || v.Estado == estado)
            .Where(v => texto.Length == 0 || v.Nombre.ToLowerInvariant().Contains(texto) || NombreLote(v.LoteId).ToLowerInvariant().Contains(texto))
            .OrderByDescending(v => v.FechaVuelo)
            .ThenByDescending(v => v.Id)
            .ToList();

        if (error == null && lista.Count == 0)
        {
            var sinVuelos = vuelos.Count == 0;
            resultados.Children.Add(UiDron.Vacio(Ico.Avion,
                sinVuelos ? "Aún no hay vuelos" : "Ningún vuelo coincide",
                sinVuelos
                    ? puedeCrear
                        ? "Registra el primer vuelo y sube las imágenes que tomó el dron."
                        : "Cuando tu instructor registre un vuelo aparecerá aquí para que subas las imágenes."
                    : "Prueba con otros filtros.",
                puedeCrear && sinVuelos && drones.Any(d => d.Activo) ? UiDron.Btn("Nuevo vuelo", "primary", Ico.Mas, clic: () => _ = NuevoAsync()) : null));
            return;
        }

        // Tabla como la web: vuelo, dron, lote, fecha, altura, capturas, estado, salud y "Ver"
        var filas = lista.Select(v =>
        {
            var salud = v.UltimoAnalisis is { Estado: "COMPLETADO", SaludablePct: double pct }
                ? (Control)UiDron.Fila(6,
                    new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(999), Background = UiDron.C(FormatoDron.ColorSalud(pct)), VerticalAlignment = VerticalAlignment.Center },
                    UiDron.T($"{pct:0}%", 12, UiDron.Texto, FontWeight.Bold, false))
                : Vistas.Cultivos.UiCultivo.Celda("—");
            var ver = UiDron.Btn("Ver", "outline", null, true, () => navegar(new DetalleVueloView(navegar, v.Id)));
            ver.HorizontalAlignment = HorizontalAlignment.Left;
            return new Control[]
            {
                Vistas.Cultivos.UiCultivo.Celda(v.Nombre, UiDron.Texto, FontWeight.SemiBold, 260),
                Vistas.Cultivos.UiCultivo.Celda(drones.FirstOrDefault(d => d.Id == v.DronId)?.Nombre ?? $"Dron #{v.DronId}", UiDron.Muted, null, 110),
                Vistas.Cultivos.UiCultivo.Celda(NombreLote(v.LoteId), UiDron.Muted, null, 200),
                Vistas.Cultivos.UiCultivo.Celda(FormatoDron.FechaCorta(v.FechaVuelo), UiDron.Texto),
                Vistas.Cultivos.UiCultivo.Celda(v.AlturaVueloM is double a ? $"{a:0.#}m" : "—", UiDron.Texto),
                Vistas.Cultivos.UiCultivo.Celda(v.TotalCapturas.ToString(), UiDron.Texto),
                UiDron.BadgeEstadoVuelo(v.Estado),
                salud,
                ver,
            };
        }).ToList();
        resultados.Children.Add(Vistas.Cultivos.UiCultivo.Tabla(
            new[] { "Vuelo", "Dron", "Lote / Cultivo", "Fecha", "Altura", "Capturas", "Estado", "Salud", "Acciones" },
            "*,Auto,Auto,Auto,Auto,Auto,Auto,Auto,Auto", filas));
    }

    private string NombreLote(int loteId) => lotes.FirstOrDefault(l => l.Id == loteId)?.Nombre ?? $"Lote #{loteId}";

    private Control Tarjeta(Vuelo vuelo)
    {
        var panel = new StackPanel { Spacing = 12 };

        var cabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var titulos = new StackPanel { Spacing = 2 };
        titulos.Children.Add(UiDron.T(vuelo.Nombre, 15, UiDron.Texto, FontWeight.SemiBold, false));
        titulos.Children.Add(UiDron.IconoTexto(Ico.Avion, drones.FirstOrDefault(d => d.Id == vuelo.DronId)?.Nombre ?? $"Dron #{vuelo.DronId}"));
        cabecera.Children.Add(titulos);
        var badge = UiDron.BadgeEstadoVuelo(vuelo.Estado);
        badge.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(badge, 1);
        cabecera.Children.Add(badge);
        panel.Children.Add(cabecera);

        var datos = new WrapPanel { ItemSpacing = 16, LineSpacing = 4 };
        datos.Children.Add(UiDron.IconoTexto(Ico.Calendario, FormatoDron.FechaCorta(vuelo.FechaVuelo)));
        datos.Children.Add(UiDron.IconoTexto(Ico.Pin, NombreLote(vuelo.LoteId)));
        if (vuelo.AlturaVueloM is double altura) datos.Children.Add(UiDron.IconoTexto(Ico.Montana, $"{altura:0.#} m"));
        datos.Children.Add(UiDron.IconoTexto(Ico.Imagenes, $"{vuelo.TotalCapturas} capturas"));
        panel.Children.Add(datos);

        var analisis = vuelo.UltimoAnalisis;
        if (analisis is { Estado: "COMPLETADO", SaludablePct: double salud })
        {
            var color = FormatoDron.ColorSalud(salud);
            var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            fila.Children.Add(UiDron.T("Vegetación saludable", 12, UiDron.Muted));
            var pct = UiDron.T($"{salud:0} %", 12, color, FontWeight.Bold);
            Grid.SetColumn(pct, 1);
            fila.Children.Add(pct);
            var bloque = new StackPanel { Spacing = 6 };
            bloque.Children.Add(fila);
            bloque.Children.Add(UiDron.BarraSimple(salud, color));
            if ((analisis.CapturasCriticas ?? 0) > 0) bloque.Children.Add(UiDron.IconoTexto(Ico.Alerta, $"{analisis.CapturasCriticas} capturas críticas", "#DC2626"));
            panel.Children.Add(bloque);
        }
        else if (vuelo.Estado == "ANALIZANDO" && analisis != null)
        {
            var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            fila.Children.Add(UiDron.T("Analizando…", 12, UiDron.Muted));
            var pct = UiDron.T($"{analisis.Progreso:0}%", 12, UiDron.Muted);
            Grid.SetColumn(pct, 1);
            fila.Children.Add(pct);
            var bloque = new StackPanel { Spacing = 4 };
            bloque.Children.Add(fila);
            bloque.Children.Add(UiDron.BarraSimple(analisis.Progreso, "#F59E0B"));
            panel.Children.Add(bloque);
        }
        else if (vuelo.Estado == "REGISTRADO" && puedeCargar)
        {
            var subir = UiDron.Btn("Subir imágenes", "outline", Ico.Subir, true, () => navegar(new DetalleVueloView(navegar, vuelo.Id, "imagenes")));
            subir.HorizontalAlignment = HorizontalAlignment.Stretch;
            panel.Children.Add(subir);
        }

        return UiDron.Card(panel, clic: () => navegar(new DetalleVueloView(navegar, vuelo.Id)));
    }

    private async Task NuevoAsync()
    {
        if (TopLevel.GetTopLevel(this) is not Window ventana) return;
        var activos = drones.Where(d => d.Activo).ToList();
        var creado = await new NuevoVueloWindow(activos, Id(cmbDron), Id(cmbLote)).ShowDialog<Vuelo?>(ventana);
        if (creado != null) navegar(new DetalleVueloView(navegar, creado.Id, "imagenes"));
    }
}
