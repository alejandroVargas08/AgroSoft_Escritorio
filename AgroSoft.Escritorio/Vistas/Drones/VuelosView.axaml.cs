using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Comun;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Drones;

public class FilaVuelo
{
    public Vuelo Vuelo { get; init; } = new();
    public string Nombre => Vuelo.Nombre;
    public string Dron { get; init; } = "—";
    public string Lote { get; init; } = "—";
    public string Fecha => FormatoDron.FechaCorta(Vuelo.FechaVuelo);
    public string Altura => Vuelo.AlturaVueloM is double a ? $"{a:0.#} m" : "—";
    public string Capturas => Vuelo.TotalCapturas.ToString();
    public string EstadoTexto => FormatoDron.Estado(Vuelo.Estado).Texto;
    public IBrush EstadoFondo => FormatoDron.Color(FormatoDron.Estado(Vuelo.Estado).Fondo);
    public IBrush EstadoColor => FormatoDron.Color(FormatoDron.Estado(Vuelo.Estado).Color);
    public double? SaludPct => Vuelo.UltimoAnalisis?.SaludablePct;
    public bool TieneSalud => SaludPct != null;
    public string Salud => SaludPct is double s ? $"{s:0}%" : "—";
    public IBrush SaludColor => FormatoDron.Color(FormatoDron.ColorSalud(SaludPct));
    public IBrush Fondo { get; init; } = Brushes.White;
}

public partial class VuelosView : UserControl
{
    private static readonly (string Valor, string Texto)[] Estados =
    {
        ("", "Todos los estados"),
        ("REGISTRADO", "Registrado"),
        ("CON_IMAGENES", "Con imágenes"),
        ("ANALIZANDO", "Analizando"),
        ("ANALIZADO", "Analizado"),
        ("ERROR", "Error"),
    };

    private readonly Action<Control> navegar;
    private readonly Dron? dronInicial;
    private List<Vuelo> vuelos = new();
    private List<Dron> drones = new();
    private Dictionary<int, string> lotes = new();
    private bool cargando;

    public VuelosView() : this(_ => { }, null)
    {
    }

    public VuelosView(Action<Control> navegar, Dron? dron)
    {
        InitializeComponent();
        this.navegar = navegar;
        dronInicial = dron;
        BtnNuevo.IsVisible = SesionActual.Usuario?.Puede(Permisos.GestionarVuelos) == true;

        foreach (var (valor, texto) in Estados) CmbEstado.Items.Add(new ComboBoxItem { Content = texto, Tag = valor });
        CmbEstado.SelectedIndex = 0;

        _ = CargarAsync();
    }

    private async Task CargarAsync()
    {
        cargando = true;
        LblCargando.IsVisible = true;
        PanelError.IsVisible = false;
        PanelVacio.IsVisible = false;
        Tabla.IsVisible = false;

        var rVuelos = await DronesService.ListarVuelosAsync();
        var rDrones = await DronesService.ListarDronesAsync();
        var rLotes = await DronesService.ListarLotesAsync();
        LblCargando.IsVisible = false;

        if (!rVuelos.Ok)
        {
            LblError.Text = $"No se pudieron cargar los vuelos. {rVuelos.Mensaje}";
            PanelError.IsVisible = true;
            cargando = false;
            return;
        }

        vuelos = rVuelos.Dato ?? new List<Vuelo>();
        drones = rDrones.Dato ?? new List<Dron>();
        lotes = (rLotes.Dato ?? new List<LoteSimple>()).ToDictionary(l => l.Id, l => l.Nombre);

        var anterior = (CmbDron.SelectedItem as ComboBoxItem)?.Tag as int? ?? dronInicial?.Id;
        CmbDron.Items.Clear();
        CmbDron.Items.Add(new ComboBoxItem { Content = "Todos los drones", Tag = null });
        foreach (var d in drones) CmbDron.Items.Add(new ComboBoxItem { Content = d.Nombre, Tag = d.Id });
        CmbDron.SelectedItem = CmbDron.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (i.Tag as int?) == anterior) ?? CmbDron.Items[0];

        cargando = false;
        Mostrar();
    }

    private void Mostrar()
    {
        var dronId = (CmbDron.SelectedItem as ComboBoxItem)?.Tag as int?;
        var estado = (CmbEstado.SelectedItem as ComboBoxItem)?.Tag as string ?? string.Empty;
        var nombresDron = drones.ToDictionary(d => d.Id, d => d.Nombre);

        var filas = vuelos
            .Where(v => dronId == null || v.DronId == dronId)
            .Where(v => estado.Length == 0 || v.Estado == estado)
            .OrderByDescending(v => v.FechaVuelo)
            .Select((v, i) => new FilaVuelo
            {
                Vuelo = v,
                Dron = nombresDron.TryGetValue(v.DronId, out var d) ? d : "—",
                Lote = lotes.TryGetValue(v.LoteId, out var l) ? l : $"Lote #{v.LoteId}",
                Fondo = i % 2 == 0 ? Brushes.White : FormatoDron.Color("#1AE8F0E6"),
            })
            .ToList();

        ListaVuelos.ItemsSource = filas;
        Tabla.IsVisible = filas.Count > 0;
        PanelVacio.IsVisible = filas.Count == 0;
    }

    private void Filtro_Changed(object? sender, SelectionChangedEventArgs e)
    {
        if (!cargando && ListaVuelos != null) Mostrar();
    }

    private void Reintentar_Click(object? sender, RoutedEventArgs e) => _ = CargarAsync();

    private void Atras_Click(object? sender, RoutedEventArgs e) => navegar(new DronesView(navegar));

    private async void Nuevo_Click(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not Window ventana) return;
        var dronId = (CmbDron.SelectedItem as ComboBoxItem)?.Tag as int?;
        var creado = await new NuevoVueloWindow(drones.Where(d => d.Activo).ToList(), dronId).ShowDialog<Vuelo?>(ventana);
        if (creado != null) await CargarAsync();
    }

    private void Ver_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: FilaVuelo fila }) AbrirDetalle(fila);
    }

    private void Imagenes_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: FilaVuelo fila }) AbrirDetalle(fila);
    }

    private void AbrirDetalle(FilaVuelo fila) =>
        navegar(new EnConstruccionView(fila.Nombre, $"{fila.Dron} · {fila.Lote} · Detalle del vuelo en construcción"));
}
