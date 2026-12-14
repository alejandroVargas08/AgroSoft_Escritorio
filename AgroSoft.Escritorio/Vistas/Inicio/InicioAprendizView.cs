using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace AgroSoft.Escritorio.Vistas.Inicio;

public class InicioAprendizView : UserControl
{
    private static readonly string[] MedidasClima = { "temperatura", "humedad", "uv", "luminosidad" };

    private readonly Action<string> abrir;
    private readonly StackPanel raiz = new() { Spacing = 16 };
    private readonly DispatcherTimer temporizador = new() { Interval = TimeSpan.FromSeconds(60) };
    private List<Asignacion> tareas = new();
    private Dictionary<int, string> lotes = new();
    private Dictionary<int, string> cultivos = new();
    private List<SensorDto> sensores = new();
    private List<Notificacion> notificaciones = new();
    private bool visible = true;

    public InicioAprendizView(Action<string> abrir)
    {
        this.abrir = abrir;
        Content = raiz;
        temporizador.Tick += async (_, _) => await CargarSensoresAsync();
        DetachedFromVisualTree += (_, _) =>
        {
            visible = false;
            temporizador.Stop();
        };
        Pintar();
        _ = CargarAsync();
    }

    private async Task CargarAsync()
    {
        var usuario = SesionActual.Usuario;
        var rTareas = InicioService.MisTareasAsync();
        var rLotes = TerritorioService.ListarLotesAsync();
        var rSensores = InicioService.SensoresAsync();
        var rNotificaciones = usuario != null ? InicioService.NotificacionesAsync(usuario.Id) : null;

        tareas = (await rTareas).Dato ?? new List<Asignacion>();
        lotes = ((await rLotes).Dato ?? new List<Lote>()).ToDictionary(l => l.Id, l => l.Nombre);
        sensores = (await rSensores).Dato ?? new List<SensorDto>();
        if (rNotificaciones != null)
        {
            notificaciones = ((await rNotificaciones).Dato ?? new List<Notificacion>())
                .OrderByDescending(n => n.CreadoEn)
                .ToList();
        }

        var lotesEnTareas = tareas.Where(t => t.Actividad != null).Select(t => t.Actividad!.LoteId).Distinct().ToList();
        var respuestas = await Task.WhenAll(lotesEnTareas.Select(DronesService.ListarCultivosAsync));
        cultivos = respuestas.SelectMany(r => r.Dato ?? new List<CultivoSimple>())
            .GroupBy(c => c.Id)
            .ToDictionary(g => g.Key, g => g.First().NombreCultivo);

        if (!visible) return;
        Pintar();
        temporizador.Start();
    }

    private async Task CargarSensoresAsync()
    {
        if (!visible) return;
        var r = await InicioService.SensoresAsync();
        if (!r.Ok || !visible) return;
        sensores = r.Dato ?? new List<SensorDto>();
        Pintar();
    }

    private static bool Pendiente(Asignacion t) => t.Estado is "ASIGNADA" or "EN_PROGRESO" or "DEVUELTA";

    private static int? DiasPara(string? fecha)
    {
        if (string.IsNullOrWhiteSpace(fecha) || !DateTime.TryParse(fecha, out var limite)) return null;
        return (int)Math.Round((limite.Date - DateTime.Today).TotalDays);
    }

    private void Pintar()
    {
        raiz.Children.Clear();
        var nombre = (SesionActual.Usuario?.Nombre ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        raiz.Children.Add(UiInicio.Saludo($"Hola, {(string.IsNullOrEmpty(nombre) ? "aprendiz" : nombre)}"));

        var pendientes = tareas.Where(Pendiente).ToList();
        var porVencer = tareas.Count(t => t.Estado != "APROBADA" && DiasPara(t.FechaLimite) is >= 0 and <= 7);
        var devueltas = tareas.Count(t => t.Estado == "DEVUELTA");
        var horas = tareas.Sum(t => t.HorasTrabajadas ?? 0);

        raiz.Children.Add(UiDron.Rejilla(4, 12, new[]
        {
            // Cada tarjeta con el color de lo que cuenta, como en la web
            UiInicio.Stat(IcoInicio.Tareas, "Tareas pendientes", pendientes.Count.ToString(), "yellow"),
            UiInicio.Stat(Ico.Calendario, "Por vencer esta semana", porVencer.ToString(), "orange"),
            UiInicio.Stat(IcoInicio.Devolver, "Devueltas", devueltas.ToString(), "red"),
            UiInicio.Stat(IcoInicio.Reloj, "Horas acumuladas", $"{UiInicio.Numero(horas)}h", "violet"),
        }));

        var proxima = pendientes.FirstOrDefault();
        if (proxima != null) raiz.Children.Add(TarjetaProxima(proxima));

        var clima = TarjetaClima();
        if (clima != null) raiz.Children.Add(clima);

        raiz.Children.Add(TarjetaNotificaciones());
    }

    private Control TarjetaProxima(Asignacion tarea)
    {
        var actividad = tarea.Actividad;
        var titulo = actividad?.Nombre ?? "Actividad";
        var lote = actividad == null ? "—" : lotes.TryGetValue(actividad.LoteId, out var l) ? l : $"Lote #{actividad.LoteId}";
        var cultivo = actividad == null ? "—" : cultivos.TryGetValue(actividad.CultivoId, out var c) ? c : $"Cultivo #{actividad.CultivoId}";

        var panel = new StackPanel();
        var cabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 8) };
        var tituloTarjeta = UiInicio.TituloTarjeta("Tu próxima tarea", IcoInicio.Estrella, colorIcono: "#F59E0B");
        tituloTarjeta.Margin = new Thickness(0);
        cabecera.Children.Add(tituloTarjeta);
        var estado = UiInicio.EstadoTarea(tarea.Estado);
        estado.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(estado, 1);
        cabecera.Children.Add(estado);
        panel.Children.Add(cabecera);

        var nombre = UiDron.T(titulo, 14, UiDron.Texto, FontWeight.Medium);
        nombre.Margin = new Thickness(0, 0, 0, 4);
        panel.Children.Add(nombre);
        var detalle = UiDron.T($"{lote} · {cultivo}", 12, UiDron.Muted);
        detalle.Margin = new Thickness(0, 0, 0, 12);
        panel.Children.Add(detalle);

        var botones = new Grid { ColumnDefinitions = new ColumnDefinitions(actividad != null ? "*,8,*" : "*") };
        var continuar = UiDron.Btn("Continuar", "primary", clic: () => abrir("mis-tareas"));
        continuar.HorizontalAlignment = HorizontalAlignment.Stretch;
        botones.Children.Add(continuar);
        if (actividad != null)
        {
            var ver = UiDron.Btn("Ver actividad", "outline", clic: () => abrir("actividades"));
            ver.HorizontalAlignment = HorizontalAlignment.Stretch;
            Grid.SetColumn(ver, 2);
            botones.Children.Add(ver);
        }
        panel.Children.Add(botones);

        var tarjeta = UiDron.Card(panel);
        tarjeta.Background = UiDron.C("#0D2D7A3E");
        tarjeta.BorderBrush = UiDron.C("#332D7A3E");
        return tarjeta;
    }

    private Control? TarjetaClima()
    {
        var estacion = sensores
            .Where(s => s.EnLinea && s.UltimoValor != null && MedidasClima.Contains(s.Medida))
            .GroupBy(s => s.LoteId)
            .Select(g => g.ToList())
            .OrderByDescending(g => g.Count)
            .FirstOrDefault() ?? new List<SensorDto>();

        var medidas = MedidasClima
            .Select(tipo => estacion.FirstOrDefault(s => s.Medida == tipo))
            .Where(s => s != null)
            .Select(s => s!)
            .ToList();
        if (medidas.Count == 0) return null;

        var panel = new StackPanel();
        panel.Children.Add(UiInicio.TituloTarjeta("Clima ahora en tu lote", IcoInicio.Termometro, colorIcono: "#EF4444"));
        var fila = new WrapPanel { ItemSpacing = 12, LineSpacing = 12 };
        foreach (var s in medidas)
        {
            var valor = s.UltimoValor!.Value;
            var (icono, color, etiqueta, texto) = s.Medida switch
            {
                // Cada variable con el color de lo que mide: calor rojo, agua azul, luz amarilla;
                // el sol del UV toma el color de la escala de la OMS
                "temperatura" => (IcoInicio.Termometro, "#EF4444", "Temperatura", $"{UiInicio.Numero(valor)}°C"),
                "humedad" => (IcoInicio.Gota, "#0EA5E9", "Humedad", $"{UiInicio.Numero(valor)}%"),
                "uv" => (IcoInicio.Sol, ColorUv(valor), "Índice UV", $"UV {UiInicio.Numero(valor, 0)} · {UiInicio.NivelUv(valor)}"),
                _ => (Ico.Bombillo, "#EAB308", "Luminosidad", $"{UiInicio.Lux(valor)} · {UiInicio.NivelLuz(valor)}"),
            };
            var textos = new StackPanel();
            textos.Children.Add(UiDron.T(etiqueta, 12, UiDron.Muted));
            textos.Children.Add(UiDron.T(texto, 18, UiDron.Texto, FontWeight.Bold, false));
            fila.Children.Add(UiInicio.Caja(UiDron.Fila(8, UiDron.I(icono, color, 18), textos), UiDron.MutedFondo));
        }
        panel.Children.Add(fila);

        var uv = medidas.FirstOrDefault(s => s.Medida == "uv");
        if (uv?.UltimoValor >= 6)
        {
            var aviso = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
            var sol = UiDron.I(IcoInicio.Sol, "#F16C07", 14);
            sol.VerticalAlignment = VerticalAlignment.Top;
            sol.Margin = new Thickness(0, 1, 8, 0);
            aviso.Children.Add(sol);
            var texto = UiDron.T("UV alto: usa gorra, manga larga y bloqueador antes de salir al campo.", 12, "#E65100");
            Grid.SetColumn(texto, 1);
            aviso.Children.Add(texto);
            var caja = UiInicio.Caja(aviso, "#FFF3E0", borde: "#4DF16C07");
            caja.Margin = new Thickness(0, 12, 0, 0);
            panel.Children.Add(caja);
        }
        return UiDron.Card(panel);
    }

    private static string ColorUv(double uv) =>
        uv <= 2 ? "#16A34A" : uv <= 5 ? "#EAB308" : uv <= 7 ? "#F97316" : uv <= 10 ? "#DC2626" : "#7C3AED";

    private Control TarjetaNotificaciones()
    {
        var panel = new StackPanel();
        panel.Children.Add(UiInicio.TituloTarjeta("Últimas notificaciones"));
        var ultimas = notificaciones.Take(3).ToList();
        if (ultimas.Count == 0)
        {
            panel.Children.Add(UiInicio.Vacio("No tienes notificaciones recientes."));
            return UiDron.Card(panel);
        }
        var lista = new StackPanel { Spacing = 8 };
        foreach (var n in ultimas)
        {
            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
            grid.Children.Add(new Border
            {
                Width = 8,
                Height = 8,
                CornerRadius = new CornerRadius(4),
                Background = UiDron.C(n.Leida ? "#4D5A6C5A" : UiDron.Primario),
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 6, 12, 0),
            });
            var textos = new StackPanel();
            textos.Children.Add(UiDron.T(n.Titulo, 14, UiDron.Texto, FontWeight.Medium));
            textos.Children.Add(UiDron.T(n.Mensaje, 12, UiDron.Muted));
            var cuando = UiDron.T(UiInicio.HaceCuanto(n.CreadoEn), 12, UiDron.Muted);
            cuando.Margin = new Thickness(0, 2, 0, 0);
            textos.Children.Add(cuando);
            Grid.SetColumn(textos, 1);
            grid.Children.Add(textos);
            lista.Children.Add(UiInicio.Caja(grid, n.Leida ? "#4DE8F0E6" : "#0D2D7A3E"));
        }
        var verTodas = new Border
        {
            Padding = new Thickness(12, 6),
            CornerRadius = new CornerRadius(8),
            Background = Brushes.Transparent,
            Child = new TextBlock
            {
                Text = "Ver todas",
                FontSize = 14,
                FontWeight = FontWeight.SemiBold,
                Foreground = UiDron.Tc(UiDron.Primario),
                HorizontalAlignment = HorizontalAlignment.Center,
            },
        };
        verTodas.PointerEntered += (_, _) => verTodas.Background = UiDron.C(UiDron.MutedFondo);
        verTodas.PointerExited += (_, _) => verTodas.Background = Brushes.Transparent;
        lista.Children.Add(UiInicio.Clic(verTodas, () => abrir("notificaciones")));
        panel.Children.Add(lista);
        return UiDron.Card(panel);
    }
}
