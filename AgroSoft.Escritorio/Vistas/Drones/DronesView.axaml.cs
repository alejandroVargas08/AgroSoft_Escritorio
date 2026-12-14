using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Drones;

public partial class DronesView : UserControl
{
    private readonly Action<Control> navegar;
    private readonly bool puedeGestionar;
    private List<Dron> drones = new();
    private List<Vuelo> vuelos = new();
    private string? errorCarga;
    private string? errorAccion;
    private bool cargando = true;

    public DronesView() : this(_ => { })
    {
    }

    public DronesView(Action<Control> navegar)
    {
        InitializeComponent();
        this.navegar = navegar;
        puedeGestionar = SesionActual.Usuario?.Puede(Permisos.GestionarDrones) == true;
        Pintar();
        _ = CargarAsync();
    }

    private async Task CargarAsync()
    {
        cargando = true;
        errorCarga = null;
        Pintar();
        var rDrones = await DronesService.ListarDronesAsync();
        var rVuelos = await DronesService.ListarVuelosAsync();
        drones = rDrones.Dato ?? new List<Dron>();
        vuelos = rVuelos.Dato ?? new List<Vuelo>();
        errorCarga = rDrones.Ok ? null : $"No se pudieron cargar los drones. {rDrones.Mensaje}";
        cargando = false;
        Pintar();
    }

    private void Pintar()
    {
        Raiz.Children.Clear();
        var acciones = new List<Control> { UiDron.Btn("Vuelos", "outline", "Drone", clic: () => navegar(new VuelosView(navegar))) };
        if (puedeGestionar) acciones.Add(UiDron.Btn("Registrar dron", "primary", Ico.Mas, clic: () => _ = AbrirFormularioAsync(null)));
        Raiz.Children.Add(UiDron.Cabecera("Drones", "Gestión de drones de inspección", null, acciones.ToArray()));

        if (cargando)
        {
            Raiz.Children.Add(UiDron.Rejilla(3, 16, Enumerable.Range(0, 3).Select(_ => (Control)UiDron.Esqueleto(176))));
            return;
        }
        if (errorCarga != null)
        {
            Raiz.Children.Add(UiDron.Aviso(errorCarga, accion: UiDron.Btn("Reintentar", "outline", chico: true, clic: () => _ = CargarAsync())));
        }
        if (errorAccion != null) Raiz.Children.Add(UiDron.Aviso(errorAccion));

        if (errorCarga == null && drones.Count == 0)
        {
            Raiz.Children.Add(UiDron.Vacio(Ico.Avion, "Todavía no hay drones", "Registra tu primer dron para analizar tus lotes desde el aire.",
                puedeGestionar ? UiDron.Btn("Registrar dron", "primary", Ico.Mas, clic: () => _ = AbrirFormularioAsync(null)) : null));
            return;
        }

        Raiz.Children.Add(UiDron.Rejilla(3, 16, drones.Select(Tarjeta)));
    }

    private Control Tarjeta(Dron dron)
    {
        var suyos = vuelos.Where(v => v.DronId == dron.Id).ToList();
        var ultimo = suyos.Select(v => v.FechaVuelo).OrderByDescending(f => f).FirstOrDefault();
        var panel = new StackPanel { Spacing = 0 };

        // Arriba: icono del dron con sus etiquetas de cámara y RTK, y el estado a la derecha
        var cabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(0, 0, 0, 12) };
        cabecera.Children.Add(new Border
        {
            Width = 44,
            Height = 44,
            Background = UiDron.C("#E0F2FE"),
            CornerRadius = new CornerRadius(12),
            VerticalAlignment = VerticalAlignment.Top,
            Child = UiDron.I("Drone", "#0369A1", 22),
        });
        var insignias = new WrapPanel { ItemSpacing = 6, LineSpacing = 6, Margin = new Thickness(10, 0), VerticalAlignment = VerticalAlignment.Center };
        insignias.Children.Add(dron.TipoCamara == "MULTIESPECTRAL"
            ? UiDron.Badge("Multiespectral", "#DBEAFE", "#1D4ED8")
            : UiDron.Badge("RGB", "#E0F2FE", "#0369A1"));
        if (dron.TieneRtk) insignias.Children.Add(UiDron.Badge("RTK", "#D1FAE5", "#047857"));
        Grid.SetColumn(insignias, 1);
        cabecera.Children.Add(insignias);
        var estado = dron.Activo ? UiDron.Badge("Activo", "#D1FAE5", "#047857") : UiDron.Badge("Inactivo", UiDron.MutedFondo, UiDron.Muted);
        estado.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(estado, 2);
        cabecera.Children.Add(estado);
        panel.Children.Add(cabecera);

        panel.Children.Add(UiDron.T(dron.Nombre, 18, UiDron.Texto, FontWeight.Bold, false));
        var modelo = UiDron.T(dron.Modelo, 13, UiDron.Muted, envolver: false);
        modelo.Margin = new Thickness(0, 2, 0, 4);
        panel.Children.Add(modelo);

        var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 12) };
        fila.Children.Add(UiDron.T($"{suyos.Count} vuelo{(suyos.Count == 1 ? string.Empty : "s")}", 13, UiDron.Muted, envolver: false));
        var ult = UiDron.T(ultimo == default ? "Sin vuelos" : $"Último: {FormatoDron.FechaCorta(ultimo)}", 13, UiDron.Muted, envolver: false);
        Grid.SetColumn(ult, 1);
        fila.Children.Add(ult);
        panel.Children.Add(fila);

        var verVuelos = UiDron.Btn("Ver vuelos", "outline", null, false, () => navegar(new VuelosView(navegar, dron.Id)));
        verVuelos.HorizontalAlignment = HorizontalAlignment.Stretch;
        verVuelos.HorizontalContentAlignment = HorizontalAlignment.Center;
        panel.Children.Add(verVuelos);

        if (puedeGestionar)
        {
            var acciones = new WrapPanel { ItemSpacing = 8, LineSpacing = 8, Margin = new Thickness(0, 8, 0, 0) };
            acciones.Children.Add(UiDron.Btn("Editar", "ghost", Ico.Lapiz, true, () => _ = AbrirFormularioAsync(dron)));
            acciones.Children.Add(UiDron.Btn(dron.Activo ? "Desactivar" : "Activar", "ghost", Ico.Encender, true, () => _ = CambiarEstadoAsync(dron)));
            acciones.Children.Add(UiDron.Btn(string.Empty, "rojo", Ico.Basura, true, () => _ = EliminarAsync(dron)));
            panel.Children.Add(acciones);
        }

        var tarjeta = UiDron.Card(panel, new Thickness(20));
        if (!dron.Activo) tarjeta.Opacity = 0.7;
        return tarjeta;
    }

    private async Task AbrirFormularioAsync(Dron? dron)
    {
        if (TopLevel.GetTopLevel(this) is not Window ventana) return;
        var guardado = await new RegistrarDronWindow(dron).ShowDialog<Dron?>(ventana);
        if (guardado != null) await CargarAsync();
    }

    private async Task CambiarEstadoAsync(Dron dron)
    {
        var r = await DronesService.CambiarEstadoDronAsync(dron.Id, !dron.Activo);
        errorAccion = r.Ok ? null : $"No se pudo completar la acción. {r.Mensaje}";
        await CargarAsync();
    }

    private async Task EliminarAsync(Dron dron)
    {
        if (TopLevel.GetTopLevel(this) is not Window ventana) return;
        var confirmado = await new ConfirmarWindow("Eliminar dron",
            $"¿Seguro que quieres eliminar {dron.Nombre}? Sus vuelos registrados se conservan.", "Eliminar",
            async () =>
            {
                var r = await DronesService.EliminarDronAsync(dron.Id);
                return r.Ok ? null : r.Mensaje;
            }).ShowDialog<bool>(ventana);
        if (confirmado)
        {
            errorAccion = null;
            await CargarAsync();
        }
    }
}
