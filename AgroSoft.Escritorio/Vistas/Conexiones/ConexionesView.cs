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
using Avalonia.Threading;

namespace AgroSoft.Escritorio.Vistas.Conexiones;

public static class IcoConexion
{
    public const string Termometro = "M14 4 V14.76 A4 4 0 1 1 10 14.76 V4 A2 2 0 0 1 14 4 Z";
}

public class ConexionesView : UserControl
{
    private readonly StackPanel raiz = new() { Spacing = 0 };
    private readonly StackPanel datos = new();
    private readonly TextBlock lblError = UiDron.T(string.Empty, 14, "#DC2626");
    private readonly DispatcherTimer reloj = new() { Interval = TimeSpan.FromSeconds(15) };
    private readonly bool puedeGestionar;

    private List<SensorDto> sensores = new();
    private List<Lote> lotes = new();
    private List<SubLote> sublotes = new();
    private List<TipoSensor> tipos = new();
    private string filtro = "Todas";
    private bool cargando = true;
    private bool visible = true;

    public ConexionesView()
    {
        Content = raiz;
        puedeGestionar = SesionActual.Usuario?.Puede(PermisosSensores.Gestionar) == true;

        var acciones = new List<Control>();
        if (puedeGestionar)
        {
            acciones.Add(UiDron.Btn("Tipo de sensor", "ghost", Ico.Mas, true, () => _ = NuevoTipoAsync()));
            acciones.Add(UiDron.Btn("Nuevo sensor", "primary", Ico.Mas, clic: () => _ = NuevoSensorAsync()));
        }
        var cabecera = UiDron.Cabecera("Conexiones", "Estaciones IoT y sensores conectados por MQTT", null, acciones.ToArray());
        cabecera.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(cabecera);

        lblError.IsVisible = false;
        lblError.Margin = new Thickness(0, 0, 0, 16);
        raiz.Children.Add(lblError);
        raiz.Children.Add(datos);

        reloj.Tick += (_, _) => _ = RefrescarAsync();
        reloj.Start();
        DetachedFromVisualTree += (_, _) =>
        {
            visible = false;
            reloj.Stop();
        };

        PintarDatos();
        _ = CargarAsync();
    }

    private async Task CargarAsync()
    {
        var tSensores = InicioService.SensoresAsync();
        var tTerritorio = TerritorioService.CargarTodoAsync();
        var tTipos = ConexionesService.TiposAsync();

        var rSensores = await tSensores;
        var (l, s, errorTerritorio) = await tTerritorio;
        var rTipos = await tTipos;

        sensores = rSensores.Dato ?? new List<SensorDto>();
        lotes = l;
        sublotes = s;
        tipos = rTipos.Dato ?? new List<TipoSensor>();

        var falla = !rSensores.Ok ? rSensores.Mensaje : errorTerritorio;
        MostrarError(falla == null ? null : string.IsNullOrWhiteSpace(falla) ? "No se pudieron cargar los sensores." : falla);

        cargando = false;
        if (visible) PintarDatos();
    }

    private async Task RefrescarAsync()
    {
        var r = await InicioService.SensoresAsync();
        if (!visible || !r.Ok) return;
        sensores = r.Dato ?? new List<SensorDto>();
        MostrarError(null);
        PintarDatos();
    }

    private void MostrarError(string? mensaje)
    {
        lblError.Text = mensaje ?? string.Empty;
        lblError.IsVisible = !string.IsNullOrWhiteSpace(mensaje);
    }

    private Window? Ventana() => TopLevel.GetTopLevel(this) as Window;

    private async Task NuevoSensorAsync()
    {
        if (Ventana() is not Window ventana) return;
        var guardado = await new SensorFormWindow(tipos, lotes, sublotes).ShowDialog<bool>(ventana);
        if (guardado) await CargarAsync();
    }

    private async Task NuevoTipoAsync()
    {
        if (Ventana() is not Window ventana) return;
        var guardado = await new TipoSensorWindow().ShowDialog<bool>(ventana);
        if (guardado) await CargarAsync();
    }

    private async Task AbrirDetalleAsync(SensorDto sensor)
    {
        if (Ventana() is not Window ventana) return;
        var cambio = await new SensorDetalleWindow(sensor, puedeGestionar).ShowDialog<bool>(ventana);
        if (cambio) await CargarAsync();
    }

    private void PintarDatos()
    {
        datos.Children.Clear();

        var enLinea = sensores.Count(s => s.EnLinea);
        var alertas = sensores.Count(s => s.Alerta);
        var resumen = UiDron.Rejilla(4, 12, new Control[]
        {
            UiDron.StatCard(Ico.Satelite, "Sensores", UiDron.T(sensores.Count.ToString(), 20, UiDron.Texto, FontWeight.Bold)),
            UiDron.StatCard(Ico.CheckCirculo, "En línea", UiDron.T(enLinea.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "emerald"),
            UiDron.StatCard(Ico.XCirculo, "Desconectados", UiDron.T((sensores.Count - enLinea).ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "amber"),
            UiDron.StatCard(Ico.Alerta, "En alerta", UiDron.T(alertas.ToString(), 20, UiDron.Texto, FontWeight.Bold),
                alertas > 0 ? "Valores fuera de rango" : "Todo en rango", alertas > 0 ? "red" : "emerald"),
        });
        resumen.Margin = new Thickness(0, 0, 0, 24);
        datos.Children.Add(resumen);

        var segmentos = UiCultivo.Segmentos(new[] { "Todas", "Con alerta", "Desconectadas" }, filtro, elegido =>
        {
            filtro = elegido;
            PintarDatos();
        });
        segmentos.Margin = new Thickness(0, 0, 0, 20);
        datos.Children.Add(segmentos);

        if (cargando)
        {
            var t = UiDron.T("Cargando sensores...", 14, UiDron.Muted);
            t.Margin = new Thickness(0, 0, 0, 16);
            datos.Children.Add(t);
        }

        var estaciones = InicioService.Estaciones(sensores, lotes)
            .Where(e => filtro switch
            {
                "Con alerta" => e.Estado == "alerta",
                "Desconectadas" => e.Estado == "desconectada",
                _ => true,
            })
            .ToList();

        if (!cargando && estaciones.Count == 0)
        {
            datos.Children.Add(UiCultivo.Vacio(Ico.Satelite,
                sensores.Count == 0 ? "Aún no hay sensores" : "Sin resultados",
                sensores.Count == 0 ? "Registra un tipo de sensor y luego tu primer sensor MQTT." : "Ninguna estación coincide con este filtro."));
            return;
        }

        var lista = new StackPanel { Spacing = 16 };
        foreach (var estacion in estaciones) lista.Children.Add(TarjetaEstacion(estacion));
        datos.Children.Add(lista);
    }

    private Control TarjetaEstacion(Estacion estacion)
    {
        var cabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(0, 0, 0, 12) };
        cabecera.Children.Add(new Border
        {
            Background = UiDron.C(UiCultivo.IconoFondo),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8),
            Margin = new Thickness(0, 0, 12, 0),
            Child = UiDron.I(Ico.Satelite, UiDron.Primario, 18),
        });
        var textos = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        textos.Children.Add(UiDron.T(estacion.NombreLote, 14, UiDron.Texto, FontWeight.SemiBold));
        textos.Children.Add(UiDron.T($"{estacion.Sensores.Count} sensor{(estacion.Sensores.Count != 1 ? "es" : string.Empty)} · {estacion.EnLinea} en línea", 12, UiDron.Muted));
        Grid.SetColumn(textos, 1);
        cabecera.Children.Add(textos);
        var estado = BadgeEstacion(estacion.Estado);
        Grid.SetColumn(estado, 2);
        cabecera.Children.Add(estado);

        var panel = new StackPanel();
        panel.Children.Add(cabecera);
        panel.Children.Add(UiDron.Rejilla(4, 12, estacion.Sensores.Select(Tile)));
        return UiDron.Card(panel, new Thickness(16));
    }

    private Control Tile(SensorDto s)
    {
        var (fondo, borde, punto) = s.Alerta ? ("#FEF2F2", "#FECACA", "#DC2626")
            : s.EnLinea ? ("#0D2D7A3E", "#1A2D7A3E", "#10B981")
            : ("#F3F4F6", "#E5E7EB", "#9CA3AF");
        var valor = s.UltimoValor is double v ? UiCultivo.Numero(v, s.Decimales ?? 1) : "—";

        var arriba = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        arriba.Children.Add(UiDron.I(IconoMedida(s.Medida), s.Alerta ? "#DC2626" : UiDron.Primario, 16));
        var nombre = UiDron.T(s.Nombre, 12, UiDron.Muted, FontWeight.SemiBold, false);
        nombre.Margin = new Thickness(8, 0, 8, 0);
        nombre.TextTrimming = TextTrimming.CharacterEllipsis;
        Grid.SetColumn(nombre, 1);
        arriba.Children.Add(nombre);
        var indicador = new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Background = UiDron.C(punto), VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(indicador, 2);
        arriba.Children.Add(indicador);

        var unidad = UiDron.T(s.Unidad ?? string.Empty, 12, UiDron.Muted, envolver: false);
        unidad.VerticalAlignment = VerticalAlignment.Bottom;
        unidad.Margin = new Thickness(0, 0, 0, 3);

        var rango = s.ValorMinimoSensor is double min && s.ValorMaximoSensor is double max
            ? $"Rango {UiCultivo.Numero(min, 1)} – {UiCultivo.Numero(max, 1)}"
            : "Sin rango definido";
        var ultima = s.EnLinea ? UiDron.FechaHora(s.UltimaMedicion) : "Sin conexión";

        var panel = new StackPanel { Spacing = 4 };
        panel.Children.Add(arriba);
        panel.Children.Add(UiDron.Fila(4, UiDron.T(valor, 22, s.Alerta ? "#B91C1C" : UiDron.Texto, FontWeight.Bold, false), unidad));
        panel.Children.Add(UiDron.T(rango, 11, UiDron.Muted, envolver: false));
        panel.Children.Add(UiDron.T(ultima, 11, UiDron.Muted, envolver: false));

        var tarjeta = new Border
        {
            Background = UiDron.C(fondo),
            BorderBrush = UiDron.C(borde),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(12),
            Child = panel,
        };
        return UiCultivo.Clic(tarjeta, () => _ = AbrirDetalleAsync(s));
    }

    private static string IconoMedida(string medida) => medida switch
    {
        "temperatura" => IcoConexion.Termometro,
        "humedad" => Ico.Gotas,
        "luminosidad" or "uv" => Ico.Bombillo,
        _ => Ico.Barras,
    };

    private static Border BadgeEstacion(string estado) => estado switch
    {
        "alerta" => UiDron.Badge("En alerta", "#FEE2E2", "#B91C1C", Ico.Alerta),
        "conectada" => UiDron.Badge("Conectada", "#569058", "#FFFFFF"),
        _ => UiDron.Badge("Sin conexión", UiDron.MutedFondo, UiDron.Muted),
    };
}
