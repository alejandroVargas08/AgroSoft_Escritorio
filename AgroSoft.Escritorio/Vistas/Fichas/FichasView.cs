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

namespace AgroSoft.Escritorio.Vistas.Fichas;

public class FichasView : UserControl
{
    private readonly StackPanel raiz = new() { Spacing = 0 };
    private readonly StackPanel barra = new() { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 0, 16) };
    private readonly StackPanel lista = new();
    private readonly TextBox txtBusqueda = VentanaModal.Texto("Buscar ficha...");

    private List<FichaFormacion> programas = new();
    private List<AprendizAvance> aprendices = new();

    private string busqueda = string.Empty;
    private bool cargando = true;
    private string? error;
    private bool visible = true;

    public FichasView()
    {
        Content = raiz;

        txtBusqueda.Width = 280;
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
        var tProgramas = FichasService.ProgramasAsync();
        var tAprendices = FichasService.AprendicesAsync();

        var rProgramas = await tProgramas;
        var rAprendices = await tAprendices;

        programas = rProgramas.Ok ? rProgramas.Dato ?? new List<FichaFormacion>() : new List<FichaFormacion>();
        aprendices = rAprendices.Dato ?? new List<AprendizAvance>();

        error = rAprendices.Ok ? null : string.IsNullOrWhiteSpace(rAprendices.Mensaje) ? "No se pudieron cargar las fichas." : rAprendices.Mensaje;
        cargando = false;
        if (!visible) return;
        Pintar();
    }

    private Window? Ventana() => TopLevel.GetTopLevel(this) as Window;

    private async Task AbrirAsync(FichaFormacion ficha, List<AprendizAvance> grupo)
    {
        if (Ventana() is not Window ventana) return;
        await new FichaDetalleWindow(ficha, grupo).ShowDialog(ventana);
    }

    private List<(FichaFormacion Ficha, List<AprendizAvance> Aprendices)> Grupos()
    {
        var q = UiFicha.Normalizar(busqueda);
        return aprendices
            .GroupBy(a => a.ProgramaFormacionId)
            .Select(g =>
            {
                var primero = g.First();
                var ficha = g.Key is int id ? programas.FirstOrDefault(p => p.Id == id) : null;
                ficha ??= new FichaFormacion
                {
                    Id = g.Key ?? 0,
                    Nombre = g.Key == null ? "Sin ficha asignada" : $"Programa #{g.Key}",
                    Ficha = primero.IdFicha ?? "—",
                };
                return (Ficha: ficha, Aprendices: g.ToList());
            })
            .Where(x => q.Length == 0 || UiFicha.Normalizar($"{x.Ficha.Nombre} {x.Ficha.Ficha} {x.Ficha.Tipo}").Contains(q))
            .OrderBy(x => x.Ficha.Nombre, StringComparer.Create(new CultureInfo("es-CO"), true))
            .ToList();
    }

    private void Pintar()
    {
        raiz.Children.Clear();

        var cabecera = UiDron.Cabecera("Mis fichas", "Fichas a cargo, aprendices y su avance", null, Array.Empty<Control>());
        cabecera.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(cabecera);

        raiz.Children.Add(Resumen());

        if (error != null)
        {
            var t = UiDron.T(error, 14, "#DC2626");
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }
        if (cargando)
        {
            var t = UiDron.T("Cargando fichas...", 14, UiDron.Muted);
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }

        raiz.Children.Add(barra);
        raiz.Children.Add(lista);
        PintarLista();
    }

    private Control Resumen()
    {
        var fichas = aprendices.Select(a => a.ProgramaFormacionId).Distinct().Count();
        var tareas = aprendices.Sum(a => a.Tareas);
        var aprobadas = aprendices.Sum(a => a.Aprobadas);
        var vencidas = aprendices.Sum(a => a.Vencidas);
        var avance = tareas == 0 ? "—" : UiFicha.Porcentaje((double)aprobadas / tareas);

        var grid = UiDron.Rejilla(4, 12, new Control[]
        {
            UiDron.StatCard(Ico.Info, "Fichas", UiDron.T(fichas.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "blue"),
            UiDron.StatCard(Ico.Info, "Aprendices", UiDron.T(aprendices.Count.ToString(), 20, UiDron.Texto, FontWeight.Bold)),
            UiDron.StatCard(Ico.CheckCirculo, "Tareas aprobadas", UiDron.T(avance, 20, UiDron.Texto, FontWeight.Bold), $"{aprobadas} de {tareas}", "emerald"),
            UiDron.StatCard(Ico.Alerta, "Tareas vencidas", UiDron.T(vencidas.ToString(), 20, UiDron.Texto, FontWeight.Bold), null, vencidas > 0 ? "red" : "emerald"),
        });
        grid.Margin = new Thickness(0, 0, 0, 24);
        return grid;
    }

    private void PintarLista()
    {
        lista.Children.Clear();
        var grupos = Grupos();

        if (!cargando && grupos.Count == 0)
        {
            lista.Children.Add(UiCultivo.Vacio(Ico.Info,
                aprendices.Count == 0 ? "Sin fichas" : "Sin resultados",
                aprendices.Count == 0 ? "Todavía no tienes aprendices a cargo en ninguna ficha." : "Prueba cambiando la búsqueda."));
            return;
        }

        lista.Children.Add(UiDron.Rejilla(2, 12, grupos.Select(g => Tarjeta(g.Ficha, g.Aprendices))));
    }

    private Control Tarjeta(FichaFormacion ficha, List<AprendizAvance> grupo)
    {
        var tareas = grupo.Sum(a => a.Tareas);
        var aprobadas = grupo.Sum(a => a.Aprobadas);
        var entregadas = grupo.Sum(a => a.Entregadas);
        var vencidas = grupo.Sum(a => a.Vencidas);
        var fraccion = tareas == 0 ? 0 : (double)aprobadas / tareas;

        var arriba = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 4) };
        var titulo = UiDron.T(ficha.Nombre, 15, UiDron.Texto, FontWeight.SemiBold);
        titulo.MaxLines = 2;
        titulo.TextTrimming = TextTrimming.CharacterEllipsis;
        arriba.Children.Add(titulo);
        var estado = UiFicha.Estado(ficha.Estado);
        estado.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(estado, 1);
        arriba.Children.Add(estado);

        var subtitulo = string.Join(" · ", new[] { $"Ficha {ficha.Ficha}", ficha.Tipo }.Where(s => !string.IsNullOrWhiteSpace(s)));
        var sub = UiDron.T(subtitulo, 12, UiDron.Primario, FontWeight.Medium);
        sub.Margin = new Thickness(0, 0, 0, 4);

        var fechas = UiDron.IconoTexto(Ico.Calendario, UiFicha.Fechas(ficha), UiDron.Muted, 12);
        var contenedorFechas = new Border { Margin = new Thickness(0, 0, 0, 12), Child = fechas };

        var minis = UiDron.Rejilla(4, 8, new Control[]
        {
            UiFicha.Mini("Aprendices", grupo.Count.ToString()),
            UiFicha.Mini("Aprobadas", $"{aprobadas}/{tareas}", "#047857"),
            UiFicha.Mini("Por revisar", entregadas.ToString(), entregadas > 0 ? "#F16C07" : UiDron.Texto),
            UiFicha.Mini("Vencidas", vencidas.ToString(), vencidas > 0 ? "#B91C1C" : UiDron.Texto),
        });
        minis.Margin = new Thickness(0, 0, 0, 12);

        var etiquetaAvance = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 4) };
        etiquetaAvance.Children.Add(UiDron.T("Avance del grupo", 12, UiDron.Muted));
        var porcentaje = UiDron.T(tareas == 0 ? "—" : UiFicha.Porcentaje(fraccion), 12, UiDron.Texto, FontWeight.SemiBold);
        Grid.SetColumn(porcentaje, 1);
        etiquetaAvance.Children.Add(porcentaje);

        var panel = new StackPanel();
        panel.Children.Add(arriba);
        panel.Children.Add(sub);
        panel.Children.Add(contenedorFechas);
        panel.Children.Add(minis);
        panel.Children.Add(etiquetaAvance);
        panel.Children.Add(UiFicha.Progreso(fraccion));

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
        return UiCultivo.Clic(tarjeta, () => _ = AbrirAsync(ficha, grupo));
    }
}
