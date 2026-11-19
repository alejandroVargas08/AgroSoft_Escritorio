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
        var acciones = new List<Control> { UiDron.Btn("Vuelos", "outline", Ico.Avion, clic: () => navegar(new VuelosView(navegar))) };
        if (puedeGestionar) acciones.Add(UiDron.Btn("Registrar dron", "primary", Ico.Mas, clic: () => _ = AbrirFormularioAsync(null)));
        Raiz.Children.Add(UiDron.Cabecera("Drones", "Equipos para el monitoreo aéreo de los lotes", null, acciones.ToArray()));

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
        var panel = new StackPanel { Spacing = 12 };

        var cabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        cabecera.Children.Add(new Border
        {
            Background = UiDron.C("#1A2D7A3E"),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12),
            VerticalAlignment = VerticalAlignment.Top,
            Child = UiDron.I(Ico.Avion, UiDron.Primario, 22),
        });
        var datos = new StackPanel { Margin = new Thickness(12, 0), Spacing = 2 };
        datos.Children.Add(UiDron.T(dron.Nombre, 15, UiDron.Texto, FontWeight.SemiBold, false));
        datos.Children.Add(UiDron.T(dron.Modelo, 13, UiDron.Muted, envolver: false));
        if (!string.IsNullOrWhiteSpace(dron.NumeroSerie)) datos.Children.Add(UiDron.T($"Serie: {dron.NumeroSerie}", 12, UiDron.Muted, envolver: false));
        Grid.SetColumn(datos, 1);
        cabecera.Children.Add(datos);
        var estado = dron.Activo ? UiDron.Badge("Activo", "#D1FAE5", "#047857") : UiDron.Badge("Inactivo", UiDron.MutedFondo, UiDron.Muted);
        estado.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(estado, 2);
        cabecera.Children.Add(estado);
        panel.Children.Add(cabecera);

        var insignias = new WrapPanel { ItemSpacing = 6, LineSpacing = 6 };
        insignias.Children.Add(dron.TipoCamara == "MULTIESPECTRAL"
            ? UiDron.Badge("Multiespectral", "#569058", "#FFFFFF", Ico.Camara)
            : UiDron.Badge("RGB", "#DBEAFE", "#1D4ED8", Ico.Camara));
        if (dron.TieneRtk) insignias.Children.Add(UiDron.Badge("RTK", "#569058", "#FFFFFF", Ico.Satelite));
        panel.Children.Add(insignias);

        panel.Children.Add(UiDron.Rejilla(2, 8, new Control[]
        {
            UiDron.Dato("Vuelos", suyos.Count.ToString()),
            UiDron.Dato("Último vuelo", FormatoDron.FechaCorta(ultimo)),
        }));

        var acciones = new WrapPanel { ItemSpacing = 8, LineSpacing = 8 };
        acciones.Children.Add(UiDron.Btn("Ver vuelos", "outline", Ico.Avion, true, () => navegar(new VuelosView(navegar, dron.Id))));
        if (puedeGestionar)
        {
            acciones.Children.Add(UiDron.Btn("Editar", "ghost", Ico.Lapiz, true, () => _ = AbrirFormularioAsync(dron)));
            acciones.Children.Add(UiDron.Btn(dron.Activo ? "Desactivar" : "Activar", "ghost", Ico.Encender, true, () => _ = CambiarEstadoAsync(dron)));
            acciones.Children.Add(UiDron.Btn(string.Empty, "rojo", Ico.Basura, true, () => _ = EliminarAsync(dron)));
        }
        panel.Children.Add(new Border
        {
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(0, 8, 0, 0),
            Child = acciones,
        });

        var tarjeta = UiDron.Card(panel);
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
