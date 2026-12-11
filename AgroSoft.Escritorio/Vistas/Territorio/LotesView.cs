using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Comun;
using AgroSoft.Escritorio.Vistas.Drones;
using AgroSoft.Escritorio.Vistas.Mapas;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace AgroSoft.Escritorio.Vistas.Territorio;

public class LotesView : UserControl
{
    private const double Ancho = 280;
    private const double Alto = 200;

    private readonly Action<Control> navegar;
    private readonly StackPanel raiz = new() { Spacing = 16 };
    private readonly MapaSatelital mapa = new() { MinHeight = 340 };
    private readonly Control mapaConControles;
    private readonly PanelDetalleLote panelDetalle = new();
    private readonly bool puedeGestionar;
    private readonly bool puedeEvaluar;
    private readonly bool puedeVerEvaluaciones;

    private List<Lote> lotes = new();
    private List<SubLote> sublotes = new();
    private List<ResumenEvaluacion> evaluaciones = new();
    private bool cargando = true;
    private string? error;
    private string pestana = "Mapa";
    private int? loteSeleccionado;
    private int? subloteResaltado;
    private string? claveVista;
    private bool evaluando;
    private string? errorEvaluacion;

    public LotesView(Action<Control> navegar)
    {
        this.navegar = navegar;
        Content = raiz;
        var usuario = SesionActual.Usuario;
        puedeGestionar = usuario?.Puede(PermisosTerreno.GestionarLotes) == true;
        puedeEvaluar = usuario?.Puede(PermisosTerreno.Evaluar) == true;
        puedeVerEvaluaciones = usuario?.Puede(PermisosTerreno.Ver) == true;
        mapaConControles = MapaSatelital.ConControles(mapa);
        Pintar();
        _ = CargarAsync();
    }

    private async Task CargarAsync()
    {
        var (l, s, e) = await TerritorioService.CargarTodoAsync();
        lotes = l;
        sublotes = s;
        error = e;
        cargando = false;
        Pintar();
        await CargarEvaluacionesAsync();
    }

    private async Task CargarEvaluacionesAsync()
    {
        var lote = LoteActivo;
        if (lote == null || !puedeVerEvaluaciones) return;
        var r = await TerritorioService.EvaluacionesAsync(lote.Id);
        if (LoteActivo?.Id != lote.Id) return;
        evaluaciones = r.Dato ?? new List<ResumenEvaluacion>();
        Pintar();
    }

    private Lote? LoteActivo => lotes.FirstOrDefault(l => l.Id == loteSeleccionado) ?? lotes.FirstOrDefault();

    private List<SubLote> Hijos => LoteActivo == null ? new List<SubLote>() : sublotes.Where(s => s.LoteId == LoteActivo.Id).ToList();

    private string ColorLote(Lote lote) => UiTerreno.Paleta[Math.Max(lotes.FindIndex(l => l.Id == lote.Id), 0) % UiTerreno.Paleta.Length];

    private void SeleccionarLote(int id)
    {
        if (loteSeleccionado == id && LoteActivo?.Id == id) return;
        loteSeleccionado = id;
        subloteResaltado = null;
        evaluaciones = new List<ResumenEvaluacion>();
        errorEvaluacion = null;
        Pintar();
        _ = CargarEvaluacionesAsync();
    }

    private void QuitarSublote()
    {
        if (subloteResaltado == null) return;
        subloteResaltado = null;
        Pintar();
    }

    private void AlternarSublote(int id)
    {
        subloteResaltado = subloteResaltado == id ? null : id;
        Pintar();
    }

    private Button? BotonNuevo() => puedeGestionar
        ? UiDron.Btn("Nuevo Lote", "primary", Ico.Mas, clic: () => navegar(new NuevoLoteView(navegar)))
        : null;

    private void Pintar()
    {
        raiz.Children.Clear();
        UiTerreno.Soltar(mapaConControles);

        var nuevo = BotonNuevo();
        raiz.Children.Add(nuevo != null
            ? UiDron.Cabecera("Lotes y Sublotes", "Georreferenciación de la finca", null, nuevo)
            : UiDron.Cabecera("Lotes y Sublotes", "Georreferenciación de la finca", null));

        if (cargando)
        {
            raiz.Children.Add(UiDron.T("Cargando lotes...", 14, UiDron.Muted));
            return;
        }
        if (error != null) raiz.Children.Add(UiDron.Aviso(error));
        if (error == null && lotes.Count == 0)
        {
            raiz.Children.Add(UiDron.Vacio(IcoTerreno.Mapa, "Sin lotes", "Registra el primer lote de la finca", BotonNuevo()));
            return;
        }
        if (lotes.Count == 0) return;

        raiz.Children.Add(UiDron.Pestanas(new[] { "Mapa", "Lista" }, pestana, t =>
        {
            pestana = t;
            Pintar();
        }));

        if (pestana == "Mapa") PintarMapa();
        else PintarLista();
    }

    private void PintarMapa()
    {
        var lote = LoteActivo!;
        var hijos = Hijos;
        var subloteActivo = hijos.FirstOrDefault(s => s.Id == subloteResaltado);

        var selector = UiTerreno.Combo();
        selector.Width = 256;
        selector.HorizontalAlignment = HorizontalAlignment.Left;
        foreach (var l in lotes) selector.Items.Add(UiTerreno.Opcion(l.Nombre, l.Id));
        selector.SelectedIndex = lotes.FindIndex(l => l.Id == lote.Id);
        selector.SelectionChanged += (_, _) =>
        {
            if (selector.SelectedItem is ComboBoxItem { Tag: int id }) Dispatcher.UIThread.Post(() => SeleccionarLote(id));
        };
        raiz.Children.Add(UiDron.Fila(12, UiDron.I(IcoTerreno.Mapa, UiDron.Primario, 16), selector, UiTerreno.Estado(lote.Estado)));

        var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("*,16,*") };
        fila.Children.Add(TarjetaMapa(lote, hijos));
        var esquema = TarjetaEsquema(lote, hijos);
        Grid.SetColumn(esquema, 2);
        fila.Children.Add(esquema);
        raiz.Children.Add(fila);

        raiz.Children.Add(TarjetaInfo(lote, hijos, subloteActivo));

        panelDetalle.Mostrar(lote.Id, lote.Nombre, subloteActivo?.Id, subloteActivo?.Nombre);
        raiz.Children.Add(panelDetalle);
    }

    private Control TarjetaMapa(Lote lote, List<SubLote> hijos)
    {
        var color = ColorLote(lote);
        mapa.Poligonos.Clear();
        foreach (var otro in lotes.Where(l => l.Id != lote.Id && l.Vertices.Count >= 3))
        {
            var id = otro.Id;
            mapa.Poligonos.Add(new CapaPoligono { Vertices = otro.Vertices, Color = "#FFFFFF", Opacidad = 0.08, Grosor = 1, ZIndex = 1, AlClic = _ => Dispatcher.UIThread.Post(() => SeleccionarLote(id)) });
        }
        if (lote.Vertices.Count >= 3)
        {
            mapa.Poligonos.Add(new CapaPoligono { Vertices = lote.Vertices, Color = color, Opacidad = 0.2, Grosor = 3, ZIndex = 2, AlClic = _ => Dispatcher.UIThread.Post(QuitarSublote) });
        }
        for (var i = 0; i < hijos.Count; i++)
        {
            var s = hijos[i];
            if (s.Vertices.Count < 3) continue;
            var resaltado = subloteResaltado == s.Id;
            mapa.Poligonos.Add(new CapaPoligono
            {
                Vertices = s.Vertices,
                Color = UiTerreno.Paleta[(i + 1) % UiTerreno.Paleta.Length],
                Opacidad = resaltado ? 0.6 : 0.3,
                Grosor = resaltado ? 3 : 1.5,
                ZIndex = 3,
                AlClic = _ => Dispatcher.UIThread.Post(() => AlternarSublote(s.Id)),
            });
        }
        var puntos = lote.Vertices.Concat(hijos.SelectMany(h => h.Vertices)).ToList();
        var clave = string.Join("|", puntos.Select(p => $"{p.Lat},{p.Lng}"));
        if (clave != claveVista)
        {
            claveVista = clave;
            mapa.AjustarVista(puntos);
        }
        mapa.Refrescar();

        var cabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        cabecera.Children.Add(UiDron.Fila(8, UiDron.I(IcoTerreno.Mapa, UiDron.Primario, 13), UiDron.T($"Lote: {lote.Nombre}", 13, UiDron.Texto, FontWeight.SemiBold, false)));
        var detalle = UiDron.T($"{UiTerreno.Ha(lote.AreaHa)} ha{(hijos.Count > 0 ? " · Haz clic en un sublote" : string.Empty)}", 11, UiDron.Muted, envolver: false);
        detalle.HorizontalAlignment = HorizontalAlignment.Right;
        detalle.Margin = new Thickness(12, 0, 0, 0);
        Grid.SetColumn(detalle, 1);
        cabecera.Children.Add(detalle);

        var encabezado = UiTerreno.Encabezado(cabecera);
        var panel = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(encabezado, Dock.Top);
        panel.Children.Add(encabezado);
        panel.Children.Add(mapaConControles);
        var tarjeta = UiTerreno.CardSinRelleno(panel);
        tarjeta.VerticalAlignment = VerticalAlignment.Stretch;
        return tarjeta;
    }

    private Control TarjetaEsquema(Lote lote, List<SubLote> hijos)
    {
        var panel = new StackPanel();
        panel.Children.Add(UiTerreno.Encabezado(UiDron.T($"Sublotes de {lote.Nombre}", 13, UiDron.Texto, FontWeight.SemiBold)));
        if (hijos.Count == 0)
        {
            var vacio = UiDron.T("Este lote no tiene sublotes registrados.", 12, UiDron.Muted);
            vacio.HorizontalAlignment = HorizontalAlignment.Center;
            vacio.Margin = new Thickness(16);
            panel.Children.Add(vacio);
            return UiTerreno.CardSinRelleno(panel);
        }

        var columnas = Math.Min(Math.Max(hijos.Count, 1), 3);
        var filas = (int)Math.Ceiling(Math.Max(hijos.Count, 1) / (double)columnas);
        var anchoCelda = Ancho / columnas;
        var altoCelda = Alto / filas;

        var lienzo = new Canvas { Width = Ancho, Height = Alto, Background = UiDron.C("#E8F5E9") };
        for (var x = 0.0; x <= Ancho; x += 20) lienzo.Children.Add(new Line { StartPoint = new Point(x, 0), EndPoint = new Point(x, Alto), Stroke = UiDron.Tc("#C8E6C9"), StrokeThickness = 0.5 });
        for (var y = 0.0; y <= Alto; y += 20) lienzo.Children.Add(new Line { StartPoint = new Point(0, y), EndPoint = new Point(Ancho, y), Stroke = UiDron.Tc("#C8E6C9"), StrokeThickness = 0.5 });

        for (var i = 0; i < hijos.Count; i++)
        {
            var s = hijos[i];
            var color = UiTerreno.Paleta[(i + 1) % UiTerreno.Paleta.Length];
            var col = i % columnas;
            var fil = i / columnas;
            var resaltado = subloteResaltado == s.Id;
            var rect = new Rectangle
            {
                Width = anchoCelda - 12,
                Height = altoCelda - 12,
                RadiusX = 6,
                RadiusY = 6,
                Fill = UiTerreno.Tinte(color, resaltado ? "CC" : "55"),
                Stroke = UiDron.Tc(color),
                StrokeThickness = resaltado ? 3 : 1.5,
                StrokeDashArray = resaltado ? null : new Avalonia.Collections.AvaloniaList<double> { 5 / 1.5, 3 / 1.5 },
                Cursor = new Cursor(StandardCursorType.Hand),
            };
            Canvas.SetLeft(rect, col * anchoCelda + 6);
            Canvas.SetTop(rect, fil * altoCelda + 6);
            var id = s.Id;
            rect.PointerReleased += (_, e) =>
            {
                if (e.InitialPressMouseButton == MouseButton.Left) Dispatcher.UIThread.Post(() => AlternarSublote(id));
            };
            lienzo.Children.Add(rect);

            var textos = new StackPanel { Width = anchoCelda - 12, IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Center };
            var nombre = UiDron.T(s.Nombre, 9, color, FontWeight.Bold, false);
            nombre.HorizontalAlignment = HorizontalAlignment.Center;
            var area = UiDron.T($"{UiTerreno.Ha(s.AreaHa)} ha", 8, color, envolver: false);
            area.HorizontalAlignment = HorizontalAlignment.Center;
            textos.Children.Add(nombre);
            textos.Children.Add(area);
            var caja = new Grid { Width = anchoCelda - 12, Height = altoCelda - 12, IsHitTestVisible = false };
            caja.Children.Add(textos);
            Canvas.SetLeft(caja, col * anchoCelda + 6);
            Canvas.SetTop(caja, fil * altoCelda + 6);
            lienzo.Children.Add(caja);
        }
        panel.Children.Add(new Viewbox { Stretch = Stretch.Uniform, Child = lienzo });

        var leyenda = new WrapPanel { ItemSpacing = 8, LineSpacing = 4 };
        for (var i = 0; i < hijos.Count; i++)
        {
            leyenda.Children.Add(UiDron.Fila(4,
                new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(2), Background = UiDron.C(UiTerreno.Paleta[(i + 1) % UiTerreno.Paleta.Length]) },
                UiDron.T(hijos[i].Nombre, 11, UiDron.Texto, envolver: false)));
        }
        panel.Children.Add(new Border
        {
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(8),
            Child = leyenda,
        });
        return UiTerreno.CardSinRelleno(panel);
    }

    private static Control Dato(string etiqueta, Control valor)
    {
        var panel = new StackPanel { Spacing = 2 };
        panel.Children.Add(UiDron.T(etiqueta, 11, UiDron.Muted));
        panel.Children.Add(valor);
        return panel;
    }

    private Control TarjetaInfo(Lote lote, List<SubLote> hijos, SubLote? subloteActivo)
    {
        var panel = new StackPanel { Spacing = 8 };
        panel.Children.Add(UiDron.Rejilla(4, 12, new[]
        {
            Dato("Nombre", UiDron.T(lote.Nombre, 14, UiDron.Texto, FontWeight.SemiBold)),
            Dato("Área", UiDron.T($"{UiTerreno.M2(lote.AreaM2)} m² / {UiTerreno.Ha(lote.AreaHa)} ha", 14, UiDron.Texto, FontWeight.SemiBold)),
            Dato("Estado", UiTerreno.Estado(lote.Estado)),
            Dato("Sublotes", UiDron.T(hijos.Count.ToString(), 14, UiDron.Texto, FontWeight.SemiBold)),
        }));
        if (!string.IsNullOrWhiteSpace(lote.Descripcion)) panel.Children.Add(UiDron.T(lote.Descripcion, 12, UiDron.Muted));

        if (puedeGestionar)
        {
            var acciones = new WrapPanel { ItemSpacing = 8, LineSpacing = 8, Margin = new Thickness(0, 4, 0, 0) };
            acciones.Children.Add(UiDron.Btn("Editar lote", "outline", Ico.Lapiz, true, () => navegar(new EditarTerrenoView(navegar, false, lote.Id))));
            if (subloteActivo != null)
            {
                acciones.Children.Add(UiDron.Btn($"Editar sublote {subloteActivo.Nombre}", "outline", Ico.Lapiz, true,
                    () => navegar(new EditarTerrenoView(navegar, true, subloteActivo.Id))));
            }
            panel.Children.Add(acciones);
        }

        if (puedeEvaluar || puedeVerEvaluaciones)
        {
            var evaluacion = new StackPanel { Spacing = 8 };
            if (puedeEvaluar)
            {
                var texto = evaluando ? "Enviando..." : subloteActivo != null ? $"Evaluar sublote {subloteActivo.Nombre}" : "Evaluar terreno";
                var boton = UiDron.Btn(texto, "primary", Ico.Brote, true, () => _ = EvaluarAsync(lote, subloteActivo));
                boton.IsEnabled = !evaluando;
                var fila = new WrapPanel { ItemSpacing = 12, LineSpacing = 6 };
                fila.Children.Add(boton);
                fila.Children.Add(UiDron.T("Recomienda qué sembrar según altitud, clima, suelo y lo que hay sobre el terreno.", 12, UiDron.Muted));
                evaluacion.Children.Add(fila);
            }
            if (errorEvaluacion != null) evaluacion.Children.Add(UiDron.T(errorEvaluacion, 12, "#B91C1C"));
            if (puedeVerEvaluaciones && evaluaciones.Count > 0)
            {
                evaluacion.Children.Add(UiDron.T("Evaluaciones anteriores", 11, UiDron.Muted));
                var chips = new WrapPanel { ItemSpacing = 8, LineSpacing = 8 };
                foreach (var e in evaluaciones.Take(5))
                {
                    var fecha = DateTime.TryParse(e.CreadoEn, out var f) ? f.ToLocalTime().ToString("dd/MM/yyyy") : e.CreadoEn;
                    var resumen = e.MejorCultivo != null ? $"{e.MejorCultivo.Nombre} ({e.MejorCultivo.Puntaje:0})" : e.Estado.ToLowerInvariant();
                    var chip = new Button { Content = $"{fecha} · {resumen}" };
                    chip.Classes.Add("chip");
                    chip.CornerRadius = new CornerRadius(999);
                    var ev = e;
                    chip.Click += (_, _) => AbrirEvaluacion(ev.Id, ev.Nombre);
                    chips.Children.Add(chip);
                }
                evaluacion.Children.Add(chips);
            }
            panel.Children.Add(new Border
            {
                BorderBrush = UiDron.C(UiDron.Borde),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(0, 12, 0, 0),
                Margin = new Thickness(0, 4, 0, 0),
                Child = evaluacion,
            });
        }
        return UiDron.Card(panel, new Thickness(12));
    }

    private async Task EvaluarAsync(Lote lote, SubLote? sublote)
    {
        evaluando = true;
        errorEvaluacion = null;
        Pintar();
        var r = sublote != null
            ? await TerritorioService.EvaluarPoligonoAsync(sublote.Vertices, $"{lote.Nombre} / {sublote.Nombre}")
            : await TerritorioService.EvaluarLoteAsync(lote.Id);
        evaluando = false;
        if (r.Ok && r.Dato != null)
        {
            AbrirEvaluacion(r.Dato.Id, r.Dato.Nombre);
            return;
        }
        errorEvaluacion = string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo iniciar la evaluación" : r.Mensaje;
        Pintar();
    }

    private void AbrirEvaluacion(int id, string nombre) =>
        navegar(new EvaluacionTerrenoView(id, nombre, () => navegar(new LotesView(navegar))));

    private void PintarLista()
    {
        for (var li = 0; li < lotes.Count; li++)
        {
            var l = lotes[li];
            var sub = sublotes.Where(s => s.LoteId == l.Id).ToList();
            var color = UiTerreno.Paleta[li % UiTerreno.Paleta.Length];

            var cabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Background = Brushes.Transparent, Cursor = new Cursor(StandardCursorType.Hand) };
            cabecera.Children.Add(new Border
            {
                Background = UiTerreno.Tinte(color, "20"),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(6),
                Margin = new Thickness(0, 0, 12, 0),
                Child = UiDron.I(IcoTerreno.Mapa, color, 14),
            });
            var textos = new StackPanel();
            textos.Children.Add(UiDron.T(l.Nombre, 14, UiDron.Texto, FontWeight.SemiBold));
            textos.Children.Add(UiDron.T($"{(string.IsNullOrWhiteSpace(l.Descripcion) ? string.Empty : $"{l.Descripcion} · ")}{UiTerreno.Ha(l.AreaHa)} ha", 12, UiDron.Muted));
            Grid.SetColumn(textos, 1);
            cabecera.Children.Add(textos);
            var estado = UiTerreno.Estado(l.Estado);
            Grid.SetColumn(estado, 2);
            cabecera.Children.Add(estado);

            var fondoCabecera = new Border { Padding = new Thickness(12), Child = cabecera, Background = Brushes.Transparent };
            fondoCabecera.PointerEntered += (_, _) => fondoCabecera.Background = UiTerreno.Tinte(UiDron.MutedFondo, "80");
            fondoCabecera.PointerExited += (_, _) => fondoCabecera.Background = Brushes.Transparent;
            var id = l.Id;
            fondoCabecera.AddHandler(InputElement.PointerReleasedEvent, (_, e) =>
            {
                if (e.InitialPressMouseButton != MouseButton.Left) return;
                Dispatcher.UIThread.Post(() =>
                {
                    pestana = "Mapa";
                    loteSeleccionado = null;
                    SeleccionarLote(id);
                });
            }, RoutingStrategies.Bubble);

            var panel = new StackPanel();
            panel.Children.Add(fondoCabecera);
            if (sub.Count > 0)
            {
                var celdas = new List<Control>();
                for (var si = 0; si < sub.Count; si++)
                {
                    var s = sub[si];
                    var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
                    grid.Children.Add(new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(2), Margin = new Thickness(0, 0, 8, 0), Background = UiDron.C(UiTerreno.Paleta[(si + 1) % UiTerreno.Paleta.Length]) });
                    var t = new StackPanel();
                    t.Children.Add(UiDron.T(s.Nombre, 12, UiDron.Texto, FontWeight.SemiBold, false));
                    t.Children.Add(UiDron.T($"{UiTerreno.Ha(s.AreaHa)} ha", 11, UiDron.Muted));
                    Grid.SetColumn(t, 1);
                    grid.Children.Add(t);
                    var insignia = UiTerreno.Estado(s.Estado);
                    insignia.Margin = new Thickness(6, 0, 0, 0);
                    Grid.SetColumn(insignia, 2);
                    grid.Children.Add(insignia);
                    celdas.Add(new Border
                    {
                        Background = UiDron.C("#FFFFFF"),
                        BorderBrush = UiDron.C(UiDron.Borde),
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(8),
                        Padding = new Thickness(8),
                        Child = grid,
                    });
                }
                panel.Children.Add(new Border
                {
                    BorderBrush = UiDron.C(UiDron.Borde),
                    BorderThickness = new Thickness(0, 1, 0, 0),
                    Background = UiTerreno.Tinte(UiDron.MutedFondo, "4D"),
                    Padding = new Thickness(8),
                    Child = UiDron.Rejilla(4, 8, celdas),
                });
            }
            raiz.Children.Add(UiTerreno.CardSinRelleno(panel));
        }
    }
}
