using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Programas;

public static class UiPrograma
{
    private static readonly CultureInfo Colombia = new("es-CO");

    public static string Fecha(string? valor) =>
        DateTime.TryParse(valor, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var f)
            ? f.ToString("dd MMM yyyy", Colombia)
            : "—";

    public static DateTime? Parsear(string? valor) =>
        DateTime.TryParse(valor, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var f)
            ? f.Date
            : null;

    public static string Vigencia(ProgramaSena p) => $"{Fecha(p.FechaInicio)} – {Fecha(p.FechaFin)}";

    public static string EtiquetaEstado(string estado) => estado switch
    {
        "activo" => "Activo",
        "inactivo" => "Inactivo",
        "finalizado" => "Finalizado",
        _ => estado,
    };

    public static Border Estado(string estado) => estado switch
    {
        "activo" => UiDron.Badge("Activo", "#569058", "#FFFFFF"),
        "finalizado" => UiDron.Badge("Finalizado", "#DBEAFE", "#1D4ED8"),
        _ => UiDron.Badge(EtiquetaEstado(estado), UiDron.MutedFondo, UiDron.Muted),
    };

    public static int OrdenEstado(string estado) => estado switch
    {
        "activo" => 0,
        "inactivo" => 1,
        _ => 2,
    };
}

public class ProgramasView : UserControl
{
    private readonly StackPanel raiz = new() { Spacing = 0 };
    private readonly StackPanel barra = new() { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 0, 16) };
    private readonly StackPanel lista = new();
    private readonly TextBox txtBusqueda = VentanaModal.Texto("Buscar programa o ficha...");

    private List<ProgramaSena> programas = new();

    private string filtro = "Todos";
    private string busqueda = string.Empty;
    private bool cargando = true;
    private string? error;
    private bool visible = true;

    public ProgramasView()
    {
        Content = raiz;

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
        var r = await ProgramasService.ResumenAsync();
        programas = r.Dato ?? new List<ProgramaSena>();
        error = r.Ok ? null : string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudieron cargar los programas." : r.Mensaje;
        cargando = false;
        if (!visible) return;
        Pintar();
    }

    private Window? Ventana() => TopLevel.GetTopLevel(this) as Window;

    private async Task AbrirAsync(ProgramaSena? programa)
    {
        if (Ventana() is not Window ventana) return;
        var guardado = await new ProgramaFormWindow(programa).ShowDialog<bool>(ventana);
        if (guardado) await CargarAsync();
    }

    private void Pintar()
    {
        raiz.Children.Clear();

        var acciones = new Control[] { UiDron.Btn("Nuevo programa", "primary", Ico.Mas, clic: () => _ = AbrirAsync(null)) };
        var cabecera = UiDron.Cabecera("Programas SENA", "Programas de formación y fichas", null, acciones);
        cabecera.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(cabecera);

        raiz.Children.Add(Resumen());

        var segmentos = UiCultivo.Segmentos(new[] { "Todos", "Activos", "Inactivos", "Finalizados" }, filtro, elegido =>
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
            var t = UiDron.T("Cargando programas...", 14, UiDron.Muted);
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }

        raiz.Children.Add(barra);
        raiz.Children.Add(lista);
        PintarLista();
    }

    private Control Resumen()
    {
        var activos = programas.Count(p => p.Estado == "activo");
        var aprendices = programas.Sum(p => p.TotalAprendices);
        var instructores = programas.SelectMany(p => p.Instructores).Select(i => i.Id).Distinct().Count();

        var grid = UiDron.Rejilla(4, 12, new Control[]
        {
            UiDron.StatCard(Ico.Info, "Programas", UiDron.T(programas.Count.ToString(), 20, UiDron.Texto, FontWeight.Bold)),
            UiDron.StatCard(Ico.CheckCirculo, "Activos", UiDron.T(activos.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "emerald"),
            UiDron.StatCard(Ico.Info, "Aprendices", UiDron.T(aprendices.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "blue"),
            UiDron.StatCard(Ico.Info, "Instructores", UiDron.T(instructores.ToString(), 20, UiDron.Texto, FontWeight.Bold)),
        });
        grid.Margin = new Thickness(0, 0, 0, 24);
        return grid;
    }

    private IEnumerable<ProgramaSena> Filtrados()
    {
        var q = UiFicha(busqueda);
        return programas
            .Where(p => filtro switch
            {
                "Activos" => p.Estado == "activo",
                "Inactivos" => p.Estado == "inactivo",
                "Finalizados" => p.Estado == "finalizado",
                _ => true,
            })
            .Where(p => q.Length == 0 || UiFicha($"{p.Nombre} {p.Ficha} {p.Tipo}").Contains(q))
            .OrderBy(p => UiPrograma.OrdenEstado(p.Estado))
            .ThenBy(p => p.Nombre, StringComparer.Create(new CultureInfo("es-CO"), true));
    }

    private static string UiFicha(string? texto) => Fichas.UiFicha.Normalizar(texto);

    private void PintarLista()
    {
        lista.Children.Clear();
        var items = Filtrados().ToList();

        if (!cargando && items.Count == 0)
        {
            lista.Children.Add(UiCultivo.Vacio(Ico.Info,
                programas.Count == 0 ? "Sin programas" : "Sin resultados",
                programas.Count == 0 ? "Crea el primer programa de formación con el botón Nuevo programa." : "Prueba cambiando la búsqueda o el filtro."));
            return;
        }

        lista.Children.Add(UiDron.Rejilla(2, 12, items.Select(Tarjeta)));
    }

    private Control Tarjeta(ProgramaSena programa)
    {
        var arriba = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 4) };
        var titulo = UiDron.T(programa.Nombre, 15, UiDron.Texto, FontWeight.SemiBold);
        titulo.MaxLines = 2;
        titulo.TextTrimming = TextTrimming.CharacterEllipsis;
        arriba.Children.Add(titulo);
        var estado = UiPrograma.Estado(programa.Estado);
        estado.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(estado, 1);
        arriba.Children.Add(estado);

        var sub = UiDron.T($"Ficha {programa.Ficha} · {programa.Tipo}", 12, UiDron.Primario, FontWeight.Medium);
        sub.Margin = new Thickness(0, 0, 0, 4);

        var fechas = new Border
        {
            Margin = new Thickness(0, 0, 0, 12),
            Child = UiDron.IconoTexto(Ico.Calendario, UiPrograma.Vigencia(programa), UiDron.Muted, 12),
        };

        var minis = UiDron.Rejilla(2, 8, new Control[]
        {
            Mini("Aprendices", programa.TotalAprendices.ToString()),
            Mini("Instructores", programa.Instructores.Count.ToString()),
        });
        minis.Margin = new Thickness(0, 0, 0, 8);

        var panel = new StackPanel();
        panel.Children.Add(arriba);
        panel.Children.Add(sub);
        panel.Children.Add(fechas);
        panel.Children.Add(minis);

        var nombres = programa.Instructores.Select(i => i.NombreCompleto).ToList();
        var texto = nombres.Count == 0
            ? "Sin instructores asignados"
            : nombres.Count <= 3 ? string.Join(", ", nombres) : $"{string.Join(", ", nombres.Take(3))} y {nombres.Count - 3} más";
        var instructores = UiDron.T(texto, 12, UiDron.Muted);
        instructores.MaxLines = 2;
        instructores.TextTrimming = TextTrimming.CharacterEllipsis;
        panel.Children.Add(new Border
        {
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(0, 8, 0, 0),
            Child = instructores,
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
        return UiCultivo.Clic(tarjeta, () => _ = AbrirAsync(programa));
    }

    private static Control Mini(string etiqueta, string valor)
    {
        var panel = new StackPanel { Spacing = 0 };
        panel.Children.Add(UiDron.T(valor, 16, UiDron.Texto, FontWeight.Bold));
        panel.Children.Add(UiDron.T(etiqueta, 11, UiDron.Muted));
        return panel;
    }
}
