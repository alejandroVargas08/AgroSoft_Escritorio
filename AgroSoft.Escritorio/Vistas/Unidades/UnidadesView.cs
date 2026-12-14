using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using AgroSoft.Escritorio.Vistas.Territorio;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Unidades;

public static class UiUnidad
{
    public static readonly string[] Estados = { "activo", "en_preparacion", "inactivo" };

    public static string Etiqueta(string estado) => estado switch
    {
        "activo" => "Activo",
        "en_preparacion" => "En preparación",
        "inactivo" => "Inactivo",
        _ => estado,
    };

    public static int Orden(string estado) => estado switch
    {
        "activo" => 0,
        "en_preparacion" => 1,
        _ => 2,
    };

    public static string Programa(int? id, IEnumerable<ProgramaFormacion> programas)
    {
        if (id == null) return "Sin programa asignado";
        var p = programas.FirstOrDefault(x => x.Id == id);
        return p != null ? p.Etiqueta : $"Programa #{id}";
    }
}

public class UnidadesView : UserControl
{
    private readonly StackPanel raiz = new() { Spacing = 0 };
    private readonly StackPanel barra = new() { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 0, 16) };
    private readonly StackPanel lista = new();
    private readonly TextBox txtBusqueda = VentanaModal.Texto("Buscar lote...");
    private readonly bool puedeGestionar;

    private List<Lote> lotes = new();
    private List<SubLote> sublotes = new();
    private List<ProgramaFormacion> programas = new();

    private string filtro = "Todas";
    private string busqueda = string.Empty;
    private bool cargando = true;
    private string? error;
    private bool visible = true;

    public UnidadesView()
    {
        Content = raiz;
        puedeGestionar = SesionActual.Usuario?.Puede(PermisosTerreno.GestionarLotes) == true;

        txtBusqueda.Width = 300;
        txtBusqueda.PropertyChanged += (_, e) =>
        {
            if (e.Property != TextBox.TextProperty) return;
            busqueda = txtBusqueda.Text ?? string.Empty;
            PintarLista();
        };
        barra.Children.Add(txtBusqueda);

        DetachedFromVisualTree += (_, _) => visible = false;
        Pintar();
        _ = CargarAsync();
    }

    private async Task CargarAsync()
    {
        var tTerritorio = TerritorioService.CargarTodoAsync();
        var tProgramas = TerritorioService.ProgramasAsignablesAsync();

        var (l, s, e) = await tTerritorio;
        var rProgramas = await tProgramas;

        lotes = l;
        sublotes = s;
        programas = rProgramas.Dato ?? new List<ProgramaFormacion>();
        error = e;
        cargando = false;
        if (!visible) return;
        Pintar();
    }

    private Window? Ventana() => TopLevel.GetTopLevel(this) as Window;

    private async Task AbrirAsync(Lote lote)
    {
        if (Ventana() is not Window ventana) return;
        var hijos = sublotes.Where(s => s.LoteId == lote.Id).ToList();
        await new UnidadDetalleWindow(lote, hijos, programas, puedeGestionar).ShowDialog(ventana);
        await CargarAsync();
    }

    private void Pintar()
    {
        raiz.Children.Clear();

        var cabecera = UiDron.Cabecera("Unidades Productivas", "Lotes, sublotes, áreas y estado", null);
        cabecera.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(cabecera);

        raiz.Children.Add(Resumen());

        var segmentos = UiCultivo.Segmentos(new[] { "Todas", "Activas", "En preparación", "Inactivas" }, filtro, elegido =>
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
            var t = UiDron.T("Cargando unidades productivas...", 14, UiDron.Muted);
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }

        raiz.Children.Add(barra);
        raiz.Children.Add(lista);
        PintarLista();
    }

    private Control Resumen()
    {
        var area = lotes.Sum(l => l.AreaHa);
        var activos = lotes.Count(l => l.Estado == "activo");

        var grid = UiDron.Rejilla(4, 12, new Control[]
        {
            UiDron.StatCard(IcoTerreno.Mapa, "Lotes", UiDron.T(lotes.Count.ToString(), 20, UiDron.Texto, FontWeight.Bold)),
            UiDron.StatCard(Ico.CheckCirculo, "Lotes activos", UiDron.T(activos.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "emerald"),
            UiDron.StatCard(Ico.Info, "Sublotes", UiDron.T(sublotes.Count.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "blue"),
            UiDron.StatCard(Ico.Info, "Área total", UiDron.T($"{UiTerreno.Ha(area)} ha", 20, UiDron.Texto, FontWeight.Bold)),
        });
        grid.Margin = new Thickness(0, 0, 0, 24);
        return grid;
    }

    private IEnumerable<Lote> Filtrados()
    {
        var q = Fichas.UiFicha.Normalizar(busqueda);
        return lotes
            .Where(l => filtro switch
            {
                "Activas" => l.Estado == "activo",
                "En preparación" => l.Estado == "en_preparacion",
                "Inactivas" => l.Estado == "inactivo",
                _ => true,
            })
            .Where(l => q.Length == 0 || Fichas.UiFicha.Normalizar($"{l.Nombre} {l.Descripcion}").Contains(q))
            .OrderBy(l => UiUnidad.Orden(l.Estado))
            .ThenBy(l => l.Nombre, StringComparer.Create(new CultureInfo("es-CO"), true));
    }

    private void PintarLista()
    {
        lista.Children.Clear();
        var items = Filtrados().ToList();

        if (!cargando && items.Count == 0)
        {
            lista.Children.Add(UiCultivo.Vacio(IcoTerreno.Mapa,
                lotes.Count == 0 ? "Sin unidades productivas" : "Sin resultados",
                lotes.Count == 0 ? "Registra el primer lote desde Lotes y Sublotes." : "Prueba cambiando la búsqueda o el filtro."));
            return;
        }

        lista.Children.Add(UiDron.Rejilla(2, 12, items.Select(Tarjeta)));
    }

    private Control Tarjeta(Lote lote)
    {
        var hijos = sublotes.Where(s => s.LoteId == lote.Id).ToList();

        var arriba = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 4) };
        var titulo = UiDron.T(lote.Nombre, 15, UiDron.Texto, FontWeight.SemiBold);
        titulo.TextTrimming = TextTrimming.CharacterEllipsis;
        arriba.Children.Add(titulo);
        var estado = UiTerreno.Estado(lote.Estado);
        estado.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(estado, 1);
        arriba.Children.Add(estado);

        var panel = new StackPanel();
        panel.Children.Add(arriba);

        if (!string.IsNullOrWhiteSpace(lote.Descripcion))
        {
            var d = UiDron.T(lote.Descripcion, 12, UiDron.Muted);
            d.MaxLines = 2;
            d.TextTrimming = TextTrimming.CharacterEllipsis;
            d.Margin = new Thickness(0, 0, 0, 8);
            panel.Children.Add(d);
        }

        var minis = UiDron.Rejilla(3, 8, new Control[]
        {
            Mini("Área", $"{UiTerreno.Ha(lote.AreaHa)} ha"),
            Mini("m²", UiTerreno.M2(lote.AreaM2)),
            Mini("Sublotes", hijos.Count.ToString()),
        });
        minis.Margin = new Thickness(0, 4, 0, 8);
        panel.Children.Add(minis);

        var programa = UiDron.T(UiUnidad.Programa(lote.ProgramaFormacionId, programas), 12, lote.ProgramaFormacionId == null ? UiDron.Muted : UiDron.Primario, FontWeight.Medium);
        programa.MaxLines = 2;
        programa.TextTrimming = TextTrimming.CharacterEllipsis;
        panel.Children.Add(new Border
        {
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(0, 8, 0, 0),
            Child = programa,
        });

        var tarjeta = new Border
        {
            Background = UiDron.C("#FFFFFF"),
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(16),
            Child = panel,
        };
        tarjeta.PointerEntered += (_, _) => tarjeta.BoxShadow = BoxShadows.Parse("0 4 6 -1 #1A000000");
        tarjeta.PointerExited += (_, _) => tarjeta.BoxShadow = default;
        return UiCultivo.Clic(tarjeta, () => _ = AbrirAsync(lote));
    }

    private static Control Mini(string etiqueta, string valor)
    {
        var panel = new StackPanel { Spacing = 0 };
        panel.Children.Add(UiDron.T(valor, 16, UiDron.Texto, FontWeight.Bold));
        panel.Children.Add(UiDron.T(etiqueta, 11, UiDron.Muted));
        return panel;
    }
}
