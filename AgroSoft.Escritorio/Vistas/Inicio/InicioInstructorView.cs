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

public class InicioInstructorView : UserControl
{
    private readonly Action<string> abrir;
    private readonly StackPanel raiz = new() { Spacing = 16 };
    private readonly DispatcherTimer temporizador = new() { Interval = TimeSpan.FromSeconds(10) };
    private int porRevisar;
    private int vencidas;
    private int novedades;
    private int insumosBajos;
    private List<Estacion> estaciones = new();
    private List<Lote> lotes = new();
    private List<ProximaFechaLimite> proximas = new();
    private List<AprobadasPorSemana> semanas = new();
    private Vuelo? ultimoVuelo;
    private string dronUltimo = string.Empty;
    private string loteUltimo = string.Empty;
    private bool visible = true;

    public InicioInstructorView(Action<string> abrir)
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
        var puedeRevisar = SesionActual.Usuario?.Puede("actividades.revisar") == true;
        var tRevisar = puedeRevisar ? InicioService.PorRevisarAsync() : null;
        var tResumen = InicioService.ResumenAprendicesAsync();
        var tNovedades = InicioService.NovedadesPendientesAsync();
        var tInsumos = InicioService.InsumosBajoStockAsync();
        var tProximas = InicioService.ProximasFechasAsync();
        var tSemanas = InicioService.AprobadasPorSemanaAsync();
        var tVuelos = DronesService.ListarVuelosAsync();
        var tDrones = DronesService.ListarDronesAsync();
        var tLotes = TerritorioService.ListarLotesAsync();
        var tSensores = InicioService.SensoresAsync();

        porRevisar = tRevisar == null ? 0 : ((await tRevisar).Dato ?? new List<Asignacion>()).Count;
        vencidas = ((await tResumen).Dato ?? new List<ResumenAprendiz>()).Sum(a => a.Vencidas);
        novedades = ((await tNovedades).Dato ?? new List<ElementoConId>()).Count;
        insumosBajos = ((await tInsumos).Dato ?? new List<ElementoConId>()).Count;
        proximas = (await tProximas).Dato ?? new List<ProximaFechaLimite>();
        semanas = (await tSemanas).Dato ?? new List<AprobadasPorSemana>();
        lotes = (await tLotes).Dato ?? new List<Lote>();
        estaciones = InicioService.Estaciones((await tSensores).Dato ?? new List<SensorDto>(), lotes);

        var vuelos = (await tVuelos).Dato ?? new List<Vuelo>();
        var drones = (await tDrones).Dato ?? new List<Dron>();
        ultimoVuelo = vuelos
            .Where(v => v.Estado == "ANALIZADO")
            .OrderByDescending(v => DateTime.TryParse(v.FechaVuelo, out var f) ? f : DateTime.MinValue)
            .FirstOrDefault();
        if (ultimoVuelo != null)
        {
            dronUltimo = drones.FirstOrDefault(d => d.Id == ultimoVuelo.DronId)?.Nombre ?? $"Dron #{ultimoVuelo.DronId}";
            loteUltimo = lotes.FirstOrDefault(l => l.Id == ultimoVuelo.LoteId)?.Nombre ?? $"Lote #{ultimoVuelo.LoteId}";
        }

        if (!visible) return;
        Pintar();
        temporizador.Start();
    }

    private async Task CargarSensoresAsync()
    {
        if (!visible) return;
        var r = await InicioService.SensoresAsync();
        if (!r.Ok || !visible) return;
        estaciones = InicioService.Estaciones(r.Dato ?? new List<SensorDto>(), lotes);
        Pintar();
    }

    private static Grid DosColumnas(Control izquierda, Control derecha)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,16,*") };
        grid.Children.Add(izquierda);
        Grid.SetColumn(derecha, 2);
        grid.Children.Add(derecha);
        return grid;
    }

    private void Pintar()
    {
        raiz.Children.Clear();
        var nombre = (SesionActual.Usuario?.Nombre ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        raiz.Children.Add(UiInicio.Saludo(string.IsNullOrEmpty(nombre) ? "Buenos días" : $"Buenos días, {nombre}"));

        var conAlerta = estaciones.Count(e => e.Estado == "alerta");
        raiz.Children.Add(UiDron.Rejilla(5, 12, new[]
        {
            UiInicio.Stat(IcoInicio.Tareas, "Por revisar", porRevisar.ToString(), porRevisar > 0 ? "amber" : "emerald", clic: () => abrir("por-revisar")),
            UiInicio.Stat(Ico.Alerta, "Vencidas", vencidas.ToString(), vencidas > 0 ? "red" : "emerald", clic: () => abrir("actividades")),
            UiInicio.Stat(IcoInicio.AlertaCirculo, "Novedades abiertas", novedades.ToString(), novedades > 0 ? "amber" : "emerald", clic: () => abrir("novedades")),
            UiInicio.Stat(IcoInicio.Paquete, "Insumos bajos", insumosBajos.ToString(), insumosBajos > 0 ? "red" : "emerald"),
            UiInicio.Stat(IcoInicio.Radio, "Estaciones con alerta", conAlerta.ToString(), conAlerta > 0 ? "red" : "emerald", clic: () => abrir("conexiones")),
        }));

        raiz.Children.Add(DosColumnas(TarjetaClima(), TarjetaFechas()));
        raiz.Children.Add(DosColumnas(TarjetaSemanas(), TarjetaVuelo()));
    }

    private Control TarjetaClima()
    {
        var panel = new StackPanel();
        panel.Children.Add(UiInicio.TituloTarjeta("Clima de mis lotes", IcoInicio.Termometro));
        var activas = estaciones.Where(e => e.Estado != "desconectada").ToList();
        if (activas.Count == 0)
        {
            panel.Children.Add(UiInicio.Vacio("Ninguna estación está reportando ahora mismo."));
            return UiDron.Card(panel);
        }
        var lista = new StackPanel { Spacing = 8 };
        foreach (var e in activas) lista.Children.Add(FilaEstacion(e));
        panel.Children.Add(lista);
        return UiDron.Card(panel);
    }

    private Control FilaEstacion(Estacion e)
    {
        var alerta = e.Estado == "alerta";
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        var nombres = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        nombres.Children.Add(UiDron.T(e.NombreLote, 14, UiDron.Texto, FontWeight.SemiBold, false));
        nombres.Children.Add(UiDron.T($"Estación {e.NombreLote}", 12, UiDron.Muted, envolver: false));
        grid.Children.Add(nombres);

        var medidas = new WrapPanel { ItemSpacing = 8, LineSpacing = 4, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        if (e.Medida("temperatura")?.UltimoValor is double t) medidas.Children.Add(UiDron.IconoTexto(IcoInicio.Termometro, $"{UiInicio.Numero(t)}°C", UiDron.Muted, 12));
        if (e.Medida("humedad")?.UltimoValor is double h) medidas.Children.Add(UiDron.IconoTexto(IcoInicio.Gota, $"{UiInicio.Numero(h)}%", UiDron.Muted, 12));
        if (e.Medida("uv")?.UltimoValor is double uv)
        {
            var (fondo, color) = UiInicio.FondoUv(uv);
            medidas.Children.Add(new Border
            {
                Background = UiDron.C(fondo),
                CornerRadius = new CornerRadius(999),
                Padding = new Thickness(6, 2),
                VerticalAlignment = VerticalAlignment.Center,
                Child = UiDron.T($"UV {UiInicio.Numero(uv)}", 10, color, FontWeight.SemiBold, false),
            });
        }
        if (e.Medida("luminosidad")?.UltimoValor is double luz)
        {
            medidas.Children.Add(UiDron.IconoTexto(Ico.Bombillo, $"{UiInicio.Lux(luz)} · {UiInicio.NivelLuz(luz)}", UiDron.Muted, 12));
        }
        if (alerta) medidas.Children.Add(UiDron.I(Ico.Alerta, "#EF4444", 14));
        Grid.SetColumn(medidas, 1);
        grid.Children.Add(medidas);

        var caja = UiInicio.Caja(grid, alerta ? "#FEF2F2" : "#4DE8F0E6", borde: alerta ? "#FECACA" : UiDron.Borde);
        return UiInicio.Clic(caja, () => abrir("conexiones"));
    }

    private Control TarjetaFechas()
    {
        var panel = new StackPanel();
        panel.Children.Add(UiInicio.TituloTarjeta("Próximas fechas límite", Ico.Calendario));
        if (proximas.Count == 0)
        {
            panel.Children.Add(UiInicio.Vacio("No hay actividades con plazo pendiente."));
            return UiDron.Card(panel);
        }
        var lista = new StackPanel { Spacing = 8 };
        foreach (var p in proximas)
        {
            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            var textos = new StackPanel();
            textos.Children.Add(UiDron.T(p.Actividad, 14, UiDron.Texto, FontWeight.SemiBold, false));
            textos.Children.Add(UiDron.T(p.Aprendices == 1 ? "1 aprendiz" : $"{p.Aprendices} aprendices", 12, UiDron.Muted));
            grid.Children.Add(textos);
            var urgente = p.DiasRestantes <= 3;
            var dias = new Border
            {
                Background = UiDron.C(urgente ? "#FEE2E2" : "#FFF3E0"),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8, 4),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 0, 0),
                Child = UiDron.T($"{p.DiasRestantes}d restantes", 12, urgente ? "#B91C1C" : "#F16C07", FontWeight.Bold, false),
            };
            Grid.SetColumn(dias, 1);
            grid.Children.Add(dias);
            lista.Children.Add(UiInicio.Caja(grid, "#4DE8F0E6"));
        }
        panel.Children.Add(lista);
        return UiDron.Card(panel);
    }

    private Control TarjetaSemanas()
    {
        var panel = new StackPanel();
        panel.Children.Add(UiInicio.TituloTarjeta("Tareas aprobadas por semana"));
        panel.Children.Add(new Grafica(
            semanas.Select(s => s.Semana).ToList(),
            new[] { new SerieGrafica("Aprobadas", UiDron.Primario, semanas.Select(s => s.Aprobadas).ToList()) },
            false, 160, tamanoEjeX: 10));
        return UiDron.Card(panel);
    }

    private Control TarjetaVuelo()
    {
        var panel = new StackPanel();
        panel.Children.Add(UiInicio.TituloTarjeta("Último vuelo de dron", Ico.Avion));
        if (ultimoVuelo == null)
        {
            panel.Children.Add(UiInicio.Vacio("Todavía no hay vuelos analizados."));
        }
        else
        {
            var bloque = new StackPanel { Spacing = 8 };
            var cabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            cabecera.Children.Add(UiDron.T(ultimoVuelo.Nombre, 14, UiDron.Texto, FontWeight.SemiBold, false));
            var estado = UiInicio.EstadoTarea(ultimoVuelo.Estado);
            Grid.SetColumn(estado, 1);
            cabecera.Children.Add(estado);
            bloque.Children.Add(cabecera);

            var salud = ultimoVuelo.UltimoAnalisis?.SaludablePct;
            bloque.Children.Add(UiDron.Rejilla(2, 8, new[]
            {
                DatoVuelo("Dron", UiDron.T(dronUltimo, 12, UiDron.Texto, FontWeight.Medium, false)),
                DatoVuelo("Lote", UiDron.T(loteUltimo, 12, UiDron.Texto, FontWeight.Medium, false)),
                DatoVuelo("Salud", UiDron.T(salud is double s ? $"{UiInicio.Numero(s)}%" : "—", 12, UiDron.Primario, FontWeight.Bold, false)),
                DatoVuelo("Fecha", UiDron.T(UiInicio.FechaCorta(ultimoVuelo.FechaVuelo), 12, UiDron.Texto, FontWeight.Medium, false)),
            }));
            var ver = UiDron.Btn("Ver análisis", "outline", chico: true, clic: () => abrir("drones"));
            ver.HorizontalAlignment = HorizontalAlignment.Stretch;
            bloque.Children.Add(ver);
            panel.Children.Add(bloque);
        }

        var accesos = UiDron.Rejilla(4, 8, new Control[]
        {
            UiInicio.Acceso(Ico.Mas, "Nueva actividad", () => abrir("actividades"), true),
            UiInicio.Acceso(Ico.CheckCirculo, "Por revisar", () => abrir("por-revisar"), true),
            UiInicio.Acceso(IcoInicio.AlertaCirculo, "Novedades", () => abrir("novedades"), true),
            UiInicio.Acceso(Ico.Avion, "Nuevo vuelo", () => abrir("drones"), true),
        });
        accesos.Margin = new Thickness(0, 16, 0, 0);
        panel.Children.Add(accesos);
        return UiDron.Card(panel);
    }

    private static Control DatoVuelo(string etiqueta, Control valor)
    {
        var panel = new StackPanel();
        panel.Children.Add(UiDron.T(etiqueta, 12, UiDron.Muted));
        panel.Children.Add(valor);
        return UiInicio.Caja(panel, UiDron.MutedFondo, 8, 8);
    }
}
