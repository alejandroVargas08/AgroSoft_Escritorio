using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Drones;

public class TarjetaDron
{
    public Dron Dron { get; init; } = new();
    public string Nombre => Dron.Nombre;
    public string Modelo => Dron.Modelo;
    public string Serie => Dron.NumeroSerie ?? string.Empty;
    public bool TieneSerie => !string.IsNullOrWhiteSpace(Dron.NumeroSerie);
    public bool TieneRtk => Dron.TieneRtk;
    public bool EsMultiespectral => Dron.TipoCamara == "MULTIESPECTRAL";
    public string TipoTexto => EsMultiespectral ? "Multiespectral" : "RGB";
    public IBrush TipoFondo => FormatoDron.Color(EsMultiespectral ? "#DBEAFE" : "#E8F0E6");
    public IBrush TipoColor => FormatoDron.Color(EsMultiespectral ? "#1D4ED8" : "#5A6C5A");
    public string EstadoTexto => Dron.Activo ? "Activo" : "Inactivo";
    public IBrush EstadoFondo => FormatoDron.Color(Dron.Activo ? "#D1FAE5" : "#F3F4F6");
    public IBrush EstadoColor => FormatoDron.Color(Dron.Activo ? "#047857" : "#6B7280");
    public int TotalVuelos { get; init; }
    public string? UltimaFecha { get; init; }
    public string VuelosTexto => TotalVuelos == 1 ? "1 vuelo" : $"{TotalVuelos} vuelos";
    public string UltimoTexto => UltimaFecha == null ? string.Empty : $"Último: {FormatoDron.FechaCorta(UltimaFecha)}";
}

public partial class DronesView : UserControl
{
    private readonly Action<Control> navegar;

    public DronesView() : this(_ => { })
    {
    }

    public DronesView(Action<Control> navegar)
    {
        InitializeComponent();
        this.navegar = navegar;
        BtnRegistrar.IsVisible = SesionActual.Usuario?.Puede(Permisos.GestionarDrones) == true;
        _ = CargarAsync();
    }

    private async Task CargarAsync()
    {
        LblCargando.IsVisible = true;
        PanelError.IsVisible = false;
        PanelVacio.IsVisible = false;
        ListaDrones.ItemsSource = null;

        var drones = await DronesService.ListarDronesAsync();
        var vuelos = await DronesService.ListarVuelosAsync();
        LblCargando.IsVisible = false;

        if (!drones.Ok)
        {
            LblError.Text = $"No se pudieron cargar los drones. {drones.Mensaje}";
            PanelError.IsVisible = true;
            return;
        }

        var listaVuelos = vuelos.Dato ?? new List<Vuelo>();
        var tarjetas = (drones.Dato ?? new List<Dron>())
            .Select(d =>
            {
                var propios = listaVuelos.Where(v => v.DronId == d.Id).ToList();
                return new TarjetaDron
                {
                    Dron = d,
                    TotalVuelos = propios.Count,
                    UltimaFecha = propios.OrderByDescending(v => v.FechaVuelo).FirstOrDefault()?.FechaVuelo,
                };
            })
            .ToList();

        PanelVacio.IsVisible = tarjetas.Count == 0;
        ListaDrones.ItemsSource = tarjetas;
    }

    private void Reintentar_Click(object? sender, RoutedEventArgs e) => _ = CargarAsync();

    private async void Registrar_Click(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not Window ventana) return;
        var creado = await new RegistrarDronWindow().ShowDialog<Dron?>(ventana);
        if (creado != null) await CargarAsync();
    }

    private void VerVuelosDron_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: TarjetaDron tarjeta }) navegar(new VuelosView(navegar, tarjeta.Dron));
    }
}
