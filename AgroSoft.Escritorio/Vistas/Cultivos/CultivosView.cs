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

namespace AgroSoft.Escritorio.Vistas.Cultivos;

public class CultivosView : UserControl
{
    private readonly StackPanel raiz = new() { Spacing = 0 };
    private readonly bool puedeGestionar;
    private List<Lote> lotes = new();
    private List<SubLote> sublotes = new();
    private List<Cultivo> cultivos = new();
    private List<Cosecha> cosechas = new();
    private string pestana = "Cultivo";
    private int? filtroLote;
    private bool cargando = true;
    private string? error;
    private bool visible = true;

    public CultivosView()
    {
        Content = raiz;
        puedeGestionar = SesionActual.Usuario?.Puede(PermisosCultivo.Gestionar) == true;
        DetachedFromVisualTree += (_, _) => visible = false;
        Pintar();
        _ = CargarAsync();
    }

    private async Task CargarAsync()
    {
        var tTerritorio = TerritorioService.CargarTodoAsync();
        var tCosechas = CultivosService.CosechasAsync();
        var (l, s, e) = await tTerritorio;
        lotes = l;
        sublotes = s;
        cultivos = await CultivosService.ListarDeLotesAsync(lotes.Select(x => x.Id));
        var rCosechas = await tCosechas;
        cosechas = rCosechas.Dato ?? new List<Cosecha>();
        error = e ?? (rCosechas.Ok ? null : string.IsNullOrWhiteSpace(rCosechas.Mensaje) ? "No se pudieron cargar los cultivos." : rCosechas.Mensaje);
        cargando = false;
        if (visible) Pintar();
    }

    private void Recargar() => _ = CargarAsync();

    private List<Cultivo> Visibles() => cultivos
        .Where(c => filtroLote == null || c.LoteId == filtroLote)
        .OrderBy(c => c.NombreCultivo, StringComparer.Create(new System.Globalization.CultureInfo("es-CO"), true))
        .ToList();

    private Window? Ventana() => TopLevel.GetTopLevel(this) as Window;

    private async Task NuevoCultivoAsync()
    {
        if (Ventana() is not Window ventana) return;
        var guardado = await new CultivoFormWindow(lotes, null).ShowDialog<bool>(ventana);
        if (guardado) Recargar();
    }

    private async Task RegistrarCosechaAsync()
    {
        if (Ventana() is not Window ventana) return;
        var guardado = await new RegistrarCosechaWindow(null, Visibles()).ShowDialog<bool>(ventana);
        if (guardado) Recargar();
    }

    private void Pintar()
    {
        raiz.Children.Clear();
        Control? accion = null;
        if (puedeGestionar)
        {
            accion = pestana == "Cultivo"
                ? UiDron.Btn("Nuevo Cultivo", "primary", Ico.Mas, clic: () => _ = NuevoCultivoAsync())
                : UiDron.Btn("Registrar cosecha", "primary", Ico.Mas, clic: () => _ = RegistrarCosechaAsync());
        }
        var cabecera = accion != null
            ? UiDron.Cabecera("Cultivos", "Gestión de cultivos y sus cosechas", null, accion)
            : UiDron.Cabecera("Cultivos", "Gestión de cultivos y sus cosechas", null);
        cabecera.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(cabecera);

        var segmentos = UiCultivo.Segmentos(new[] { "Cultivo", "Cosecha" }, pestana, elegida =>
        {
            pestana = elegida;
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
            var t = UiDron.T("Cargando cultivos...", 14, UiDron.Muted);
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }

        if (pestana == "Cultivo") PintarCultivos();
        else PintarCosechas();
    }

    private void PintarCultivos()
    {
        var filtro = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 0, 16) };
        filtro.Children.Add(UiDron.T("Lote", 14, UiDron.Texto, FontWeight.SemiBold, false));
        var opciones = new List<(string, object?)> { ("Todos los lotes", null) };
        opciones.AddRange(lotes.Select(l => (l.Nombre, (object?)l.Id)));
        var combo = VentanaModal.Opciones(opciones, filtroLote);
        combo.Width = 224;
        combo.SelectionChanged += (_, _) =>
        {
            var valor = VentanaModal.Valor(combo) as int?;
            if (valor == filtroLote) return;
            Dispatcher.UIThread.Post(() =>
            {
                filtroLote = valor;
                Pintar();
            });
        };
        filtro.Children.Add(combo);
        if (filtroLote != null)
        {
            var limpiar = UiDron.Btn("Limpiar", "ghost", Ico.X, true, () => Dispatcher.UIThread.Post(() =>
            {
                filtroLote = null;
                Pintar();
            }));
            limpiar.Foreground = UiDron.Tc(UiDron.Muted);
            filtro.Children.Add(limpiar);
        }
        raiz.Children.Add(filtro);

        var lista = Visibles();
        if (!cargando && lista.Count == 0)
        {
            raiz.Children.Add(UiDron.Vacio(Ico.Hoja, filtroLote != null ? "No hay cultivos en este lote" : "Aún no hay cultivos",
                "Prueba seleccionando otro lote o agrega un nuevo cultivo."));
            return;
        }
        raiz.Children.Add(UiDron.Rejilla(4, 12, lista.Select(Tarjeta)));
    }

    private Control Tarjeta(Cultivo c)
    {
        var propias = cosechas.Where(h => h.CultivoId == c.Id).ToList();
        var total = propias.Sum(h => h.CantidadKg);
        var ultima = propias.Select(h => h.FechaCosecha).Where(f => !string.IsNullOrEmpty(f)).OrderBy(f => f).LastOrDefault();
        var lote = lotes.FirstOrDefault(l => l.Id == c.LoteId);
        var sublote = c.SubLoteId is int sid ? sublotes.FirstOrDefault(s => s.Id == sid) : null;
        var area = c.AreaM2 ?? lote?.AreaM2 ?? 0;

        var panel = new StackPanel();
        var arriba = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(0, 0, 0, 8) };
        // Cada cultivo con su fruto y su color, como en la web
        var (icoCultivo, fondoCultivo, tintaCultivo) = UiCultivo.IconoDeCultivo(c.NombreCultivo);
        arriba.Children.Add(new Border
        {
            Background = UiDron.C(fondoCultivo),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(6),
            Child = UiDron.I(icoCultivo, tintaCultivo, 16),
        });
        var estado = UiCultivo.Estado(c.Estado);
        estado.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(estado, 2);
        arriba.Children.Add(estado);
        panel.Children.Add(arriba);

        var nombre = UiDron.T(c.NombreCultivo, 14, UiDron.Texto, FontWeight.SemiBold);
        nombre.Margin = new Thickness(0, 0, 0, 2);
        panel.Children.Add(nombre);
        var tipo = UiDron.T(c.TipoCultivo, 12, UiDron.Primario, FontWeight.Medium);
        tipo.Margin = new Thickness(0, 0, 0, 6);
        panel.Children.Add(tipo);

        var datos = new StackPanel { Spacing = 2, Margin = new Thickness(0, 0, 0, 4) };
        datos.Children.Add(UiDron.IconoTexto(Ico.Pin, $"{lote?.Nombre ?? $"Lote #{c.LoteId}"}{(sublote != null ? $" › {sublote.Nombre}" : string.Empty)}", UiDron.Muted, 12));
        datos.Children.Add(UiDron.IconoTexto(IcoCultivo.Escala, $"{UiCultivo.Numero(area)} m²", UiDron.Muted, 12));
        datos.Children.Add(UiDron.IconoTexto(Ico.Calendario, $"Inicio: {UiCultivo.Fecha(c.FechaSiembra)}", UiDron.Muted, 12));
        panel.Children.Add(datos);

        Control pie;
        if (propias.Count > 0)
        {
            var filas = new StackPanel { Spacing = 2 };
            filas.Children.Add(Par("Total cosechado", $"{UiCultivo.Numero(total)} kg", UiDron.Primario, FontWeight.Bold));
            filas.Children.Add(Par("Cosechas", propias.Count.ToString(), UiDron.Texto, FontWeight.SemiBold));
            filas.Children.Add(Par("Última cosecha", UiCultivo.Fecha(ultima), UiDron.Texto, FontWeight.SemiBold));
            pie = filas;
        }
        else
        {
            var sin = UiDron.T("Sin cosechas registradas", 10, UiDron.Muted);
            sin.FontStyle = FontStyle.Italic;
            sin.HorizontalAlignment = HorizontalAlignment.Center;
            sin.Margin = new Thickness(0, 2);
            pie = sin;
        }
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
        return UiCultivo.Clic(tarjeta, () => PanelCultivo.Abrir(this, c.Id, Recargar));
    }

    private static Control Par(string etiqueta, string valor, string color, FontWeight peso)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        grid.Children.Add(UiDron.T(etiqueta, 11, UiDron.Muted, envolver: false));
        var v = UiDron.T(valor, 11, color, peso, false);
        Grid.SetColumn(v, 1);
        grid.Children.Add(v);
        return grid;
    }

    private void PintarCosechas()
    {
        var ordenadas = cosechas.OrderByDescending(h => h.FechaCosecha ?? string.Empty).ToList();
        var conteo = UiDron.T($"{ordenadas.Count} registro{(ordenadas.Count != 1 ? "s" : string.Empty)} de cosecha", 14, UiDron.Muted);
        conteo.Margin = new Thickness(0, 0, 0, 16);
        raiz.Children.Add(conteo);

        if (!cargando && ordenadas.Count == 0)
        {
            raiz.Children.Add(UiDron.Vacio(IcoCultivo.Recorte, "Sin registros de cosecha", "Aún no se han registrado cosechas en ningún cultivo.",
                puedeGestionar ? UiDron.Btn("Registrar primera cosecha", "primary", Ico.Mas, true, () => _ = RegistrarCosechaAsync()) : null));
            return;
        }

        var porCultivo = cultivos.GroupBy(c => c.Id).ToDictionary(g => g.Key, g => g.First());
        var filas = ordenadas.Select(h =>
        {
            porCultivo.TryGetValue(h.CultivoId, out var cultivo);
            var (icoCultivo, fondo, icono) = UiCultivo.IconoDeCultivo(cultivo?.NombreCultivo);
            var nombre = UiDron.Fila(8,
                new Border
                {
                    Width = 24,
                    Height = 24,
                    CornerRadius = new CornerRadius(6),
                    Background = UiDron.C(fondo),
                    Child = UiDron.I(icoCultivo, icono, 12),
                },
                UiCultivo.Celda(cultivo?.NombreCultivo ?? "—", UiDron.Texto, FontWeight.SemiBold));
            return new Control[]
            {
                nombre,
                UiCultivo.Celda(UiCultivo.Fecha(h.FechaCosecha)),
                UiCultivo.Celda(UiCultivo.Numero(h.Cantidad ?? h.CantidadKg), UiDron.Texto, FontWeight.Bold),
                UiCultivo.Celda(UiCultivo.Unidad(h.Unidad)),
                UiCultivo.Calidad(h.Calidad),
                UiCultivo.Celda(string.IsNullOrWhiteSpace(h.Responsable) ? "—" : h.Responsable),
                UiCultivo.Celda(string.IsNullOrWhiteSpace(h.Destino) ? "—" : h.Destino),
                UiCultivo.Celda(string.IsNullOrWhiteSpace(h.Observaciones) ? "—" : h.Observaciones, max: 200),
            };
        }).ToList();
        raiz.Children.Add(UiCultivo.Tabla(
            new[] { "Cultivo", "Fecha", "Cantidad", "Unidad", "Calidad", "Responsable", "Destino", "Observaciones" },
            "Auto,Auto,Auto,Auto,Auto,Auto,Auto,*", filas));
    }
}
