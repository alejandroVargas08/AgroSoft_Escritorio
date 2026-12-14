using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace AgroSoft.Escritorio.Vistas.Drones;

public partial class AnalisisVueloView : UserControl
{
    private record Capa(string Valor, string Texto, string Descripcion);
    private record Escala(double Minimo, double Maximo, string[] Colores, string Bajo, string Alto);

    private static readonly Capa[] Capas =
    {
        new("RGB", "RGB", "Foto a color, como la ve el ojo"),
        new("NDVI", "NDVI", "Vigor general de la vegetación"),
        new("NDRE", "NDRE", "Clorofila y nitrógeno en cultivos densos"),
        new("GNDVI", "GNDVI", "Actividad fotosintética y nutrición"),
        new("NDWI", "NDWI", "Contenido de agua de la planta"),
        new("CLASIFICACION", "Clasificación", "Zonas por nivel de salud"),
    };

    private static readonly Dictionary<string, Escala> Escalas = new()
    {
        ["NDVI"] = new(-0.1, 0.9, new[] { "#D73027", "#FC8D59", "#FEE08B", "#91CF60", "#1A9850" }, "Sin vigor", "Vigor alto"),
        ["GNDVI"] = new(-0.1, 0.9, new[] { "#D73027", "#FC8D59", "#FEE08B", "#91CF60", "#1A9850" }, "Baja actividad", "Alta actividad"),
        ["NDRE"] = new(-0.05, 0.6, new[] { "#D73027", "#FC8D59", "#FEE08B", "#91CF60", "#1A9850" }, "Poca clorofila", "Mucha clorofila"),
        ["NDWI"] = new(-0.6, 0.4, new[] { "#A6611A", "#DFC27D", "#F5F5F5", "#80CDC1", "#2C7BB6" }, "Seco", "Húmedo"),
    };

    private static readonly (string Clave, string Nombre, string Descripcion)[] Indices =
    {
        ("NDVI", "NDVI", "Vigor general"),
        ("NDRE", "NDRE", "Clorofila / nitrógeno"),
        ("GNDVI", "GNDVI", "Actividad fotosintética"),
        ("NDWI", "NDWI", "Agua en la planta"),
    };

    private static readonly Dictionary<string, string> TiposHallazgo = new()
    {
        ["ESTRES_VEGETAL"] = "Estrés vegetal",
        ["AMARILLAMIENTO"] = "Amarillamiento",
        ["ZONA_SECA"] = "Zona seca",
        ["MALEZA"] = "Maleza",
        ["ENCHARCAMIENTO"] = "Encharcamiento",
        ["EROSION"] = "Erosión",
        ["FALLA_SIEMBRA"] = "Falla de siembra",
        ["POSIBLE_PLAGA_O_ENFERMEDAD"] = "Posible plaga o enfermedad",
        ["OTRO"] = "Otro",
    };

    private readonly Action<Control> navegar;
    private readonly int vueloId;
    private readonly int analisisId;
    private readonly DispatcherTimer temporizador = new() { Interval = TimeSpan.FromSeconds(3) };
    private Analisis? analisis;
    private Vuelo? vuelo;
    private Dictionary<int, Captura> capturas = new();
    private List<ResultadoCaptura> resultados = new();
    private string? error;
    private string? errorResultados;
    private bool cargando = true;
    private bool cargandoResultados;
    private bool visible = true;
    private string capa = "NDVI";
    private bool soloCriticas;
    private int? seleccion;
    private StackPanel? panelMapa;

    public AnalisisVueloView() : this(_ => { }, 0, 0)
    {
    }

    public AnalisisVueloView(Action<Control> navegar, int vueloId, int analisisId)
    {
        InitializeComponent();
        this.navegar = navegar;
        this.vueloId = vueloId;
        this.analisisId = analisisId;
        temporizador.Tick += async (_, _) => await CargarAnalisisAsync();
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
        var rVuelo = await AnalisisService.ObtenerVueloAsync(vueloId);
        var rCapturas = await AnalisisService.CapturasAsync(vueloId);
        vuelo = rVuelo.Dato;
        capturas = (rCapturas.Dato ?? new List<Captura>()).ToDictionary(c => c.Id);
        await CargarAnalisisAsync();
    }

    private async Task CargarAnalisisAsync()
    {
        if (!visible) return;
        var r = await AnalisisService.ObtenerAnalisisAsync(analisisId);
        if (!visible) return;
        if (!r.Ok || r.Dato == null)
        {
            error = string.IsNullOrWhiteSpace(r.Mensaje) ? "El análisis no existe o no tienes acceso a él." : r.Mensaje;
            cargando = false;
            temporizador.Stop();
            Pintar();
            return;
        }
        var anterior = analisis?.Estado;
        analisis = r.Dato;
        cargando = false;

        if (analisis.Estado is "PENDIENTE" or "PROCESANDO")
        {
            if (!temporizador.IsEnabled) temporizador.Start();
        }
        else
        {
            temporizador.Stop();
        }

        if (analisis.Estado == "COMPLETADO" && anterior != "COMPLETADO")
        {
            cargandoResultados = true;
            Pintar();
            var rr = await AnalisisService.ResultadosAsync(analisisId);
            if (!visible) return;
            resultados = rr.Dato ?? new List<ResultadoCaptura>();
            errorResultados = rr.Ok ? null : $"No se pudieron cargar los resultados por captura. {rr.Mensaje}";
            cargandoResultados = false;
        }
        Pintar();
    }

    private void Volver() => navegar(new DetalleVueloView(navegar, vueloId, "analisis"));

    private void Pintar()
    {
        Raiz.Children.Clear();
        panelMapa = null;

        if (cargando)
        {
            Raiz.Children.Add(UiDron.Esqueleto(40, 288));
            Raiz.Children.Add(UiDron.Rejilla(4, 12, Enumerable.Range(0, 4).Select(_ => (Control)UiDron.Esqueleto(80))));
            Raiz.Children.Add(UiDron.Esqueleto(384));
            return;
        }

        if (analisis == null)
        {
            Raiz.Children.Add(UiDron.Vacio(Ico.Barras, "No se pudo abrir el análisis", error ?? "El análisis no existe o no tienes acceso a él.",
                UiDron.Btn("Volver a vuelos", "primary", clic: () => navegar(new VuelosView(navegar)))));
            return;
        }

        if (analisis.Estado != "COMPLETADO" || analisis.Resumen == null)
        {
            Raiz.Children.Add(UiDron.Cabecera($"Análisis #{analisis.Id}", vuelo?.Nombre ?? string.Empty, Volver));
            if (analisis.Estado == "ERROR")
            {
                Raiz.Children.Add(UiDron.Vacio(Ico.Alerta, "El análisis falló", analisis.MensajeError ?? "Ocurrió un error inesperado.",
                    UiDron.Btn("Volver al vuelo", "primary", clic: Volver)));
            }
            else
            {
                var panel = new StackPanel { Spacing = 8 };
                panel.Children.Add(UiDron.T($"Analizando… {analisis.Progreso:0}%", 14, UiDron.Texto, FontWeight.SemiBold));
                panel.Children.Add(UiDron.BarraSimple(analisis.Progreso, "#F59E0B", 8));
                panel.Children.Add(UiDron.T("Esta página se actualizará sola cuando termine.", 12, UiDron.Muted));
                Raiz.Children.Add(UiDron.Card(panel));
            }
            return;
        }

        var resumen = analisis.Resumen;
        var umbrales = analisis.Umbrales ?? new Umbrales();
        var saludable = Valor(resumen.DistribucionNdvi, "SALUDABLE");

        Raiz.Children.Add(UiDron.Cabecera("Resultados del análisis",
            $"{vuelo?.Nombre ?? $"Vuelo #{vueloId}"} · {FormatoDron.FechaCorta(vuelo?.FechaVuelo)} · analizado {UiDron.FechaHora(analisis.FinalizadoEn)}",
            Volver));

        Raiz.Children.Add(UiDron.Rejilla(4, 12, new[]
        {
            UiDron.StatCard(Ico.Hoja, "Vegetación saludable", UiDron.T($"{saludable:0} %", 18, FormatoDron.ColorSalud(saludable), FontWeight.Bold), color: "emerald"),
            UiDron.StatCard(Ico.Brote, "NDVI promedio", UiDron.T(resumen.Ndvi != null ? UiDron.Num(resumen.Ndvi.Promedio) : "—", 18, UiDron.Texto, FontWeight.Bold), "0 a 1, más alto es mejor"),
            UiDron.StatCard(Ico.Imagenes, "Capturas analizadas", UiDron.T(resumen.CapturasAnalizadas.ToString(), 18, UiDron.Texto, FontWeight.Bold),
                resumen.CapturasOmitidas > 0 ? $"{resumen.CapturasOmitidas} omitidas" : null, "blue"),
            UiDron.StatCard(Ico.Alerta, "Capturas críticas", UiDron.T(resumen.CapturasCriticas.ToString(), 18, UiDron.Texto, FontWeight.Bold),
                $"≥ {umbrales.PorcentajeCritico:0}% estrés alto", resumen.CapturasCriticas > 0 ? "red" : "primary"),
        }));

        var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("2*,16,*") };
        var estado = EstadoCultivo(resumen, umbrales);
        fila.Children.Add(estado);
        var cobertura = Cobertura(resumen);
        Grid.SetColumn(cobertura, 2);
        fila.Children.Add(cobertura);
        Raiz.Children.Add(fila);

        var indices = new StackPanel { Spacing = 12 };
        indices.Children.Add(UiDron.T("Índices de vegetación", 15, UiDron.Texto, FontWeight.SemiBold));
        indices.Children.Add(UiDron.Rejilla(4, 12, Indices.Select(i => Estadistica(i.Nombre, i.Descripcion, Indice(resumen, i.Clave)))));
        Raiz.Children.Add(UiDron.Card(indices));

        Raiz.Children.Add(Interpretacion(resumen.Ia));

        panelMapa = new StackPanel { Spacing = 12 };
        Raiz.Children.Add(UiDron.Card(panelMapa));
        PintarMapa();
    }

    private static double Valor(Dictionary<string, double>? dic, string clave) =>
        dic != null && dic.TryGetValue(clave, out var v) ? v : 0;

    private static EstadisticasIndice? Indice(ResumenAnalisis r, string clave) => clave switch
    {
        "NDVI" => r.Ndvi,
        "NDRE" => r.Ndre,
        "GNDVI" => r.Gndvi,
        _ => r.Ndwi,
    };

    private static EstadisticasIndice? Indice(ResultadoCaptura r, string clave) => clave switch
    {
        "NDVI" => r.Ndvi,
        "NDRE" => r.Ndre,
        "GNDVI" => r.Gndvi,
        _ => r.Ndwi,
    };

    private Control EstadoCultivo(ResumenAnalisis resumen, Umbrales umbrales)
    {
        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(UiDron.T("Estado del cultivo", 15, UiDron.Texto, FontWeight.SemiBold));
        panel.Children.Add(UiDron.Barra(resumen.DistribucionNdvi, true));
        panel.Children.Add(UiDron.Rejilla(4, 8, UiDron.Clases.Select(c =>
        {
            var caja = new StackPanel();
            caja.Children.Add(UiDron.Fila(6, new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(5), Background = UiDron.C(c.Color) }, UiDron.T(c.Texto, 12, UiDron.Muted)));
            caja.Children.Add(UiDron.T($"{Valor(resumen.DistribucionNdvi, c.Clave):0.0}%", 18, UiDron.Texto, FontWeight.Bold));
            return (Control)new Border
            {
                BorderBrush = UiDron.C(UiDron.Borde),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8),
                Child = caja,
            };
        })));
        panel.Children.Add(UiDron.T(
            $"Umbrales NDVI: sin vegetación < {UiDron.Num(umbrales.SinVegetacion, "0.##")} · estrés alto < {UiDron.Num(umbrales.EstresAlto, "0.##")} · saludable ≥ {UiDron.Num(umbrales.Saludable, "0.##")}",
            11, UiDron.Muted));
        return UiDron.Card(panel);
    }

    private static Control Cobertura(ResumenAnalisis resumen)
    {
        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(UiDron.Fila(6, UiDron.I(Ico.Gotas, UiDron.Texto, 16), UiDron.T("Cobertura del terreno", 15, UiDron.Texto, FontWeight.SemiBold)));
        if (resumen.Cobertura == null)
        {
            panel.Children.Add(UiDron.T("Sin datos de cobertura.", 14, UiDron.Muted));
            return UiDron.Card(panel);
        }
        foreach (var (clave, texto, color) in new[] { ("VEGETACION", "Vegetación", "#10B981"), ("SIN_VEGETACION", "Suelo sin vegetación", "#A16207"), ("AGUA", "Agua", "#2563EB") })
        {
            var valor = Valor(resumen.Cobertura, clave);
            var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            fila.Children.Add(UiDron.T(texto, 12, UiDron.Muted));
            var pct = UiDron.T($"{valor:0.0}%", 12, UiDron.Texto, FontWeight.SemiBold);
            Grid.SetColumn(pct, 1);
            fila.Children.Add(pct);
            var bloque = new StackPanel { Spacing = 4 };
            bloque.Children.Add(fila);
            bloque.Children.Add(UiDron.BarraSimple(valor, color));
            panel.Children.Add(bloque);
        }
        return UiDron.Card(panel);
    }

    private static Control Estadistica(string nombre, string descripcion, EstadisticasIndice? datos)
    {
        var panel = new StackPanel();
        var cabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        cabecera.Children.Add(UiDron.T(nombre, 14, UiDron.Texto, FontWeight.SemiBold));
        var valor = UiDron.T(datos != null ? UiDron.Num(datos.Promedio) : "—", 18, UiDron.Texto, FontWeight.Bold);
        Grid.SetColumn(valor, 1);
        cabecera.Children.Add(valor);
        panel.Children.Add(cabecera);
        panel.Children.Add(UiDron.T(descripcion, 11, UiDron.Muted));
        if (datos != null)
        {
            var extra = UiDron.T($"mín {UiDron.Num(datos.Minimo)} · máx {UiDron.Num(datos.Maximo)} · σ {UiDron.Num(datos.Desviacion)}", 11, UiDron.Muted);
            extra.Margin = new Thickness(0, 4, 0, 0);
            panel.Children.Add(extra);
        }
        return new Border { Background = UiDron.C("#99E8F0E6"), CornerRadius = new CornerRadius(12), Padding = new Thickness(12), Child = panel };
    }

    private static Control Interpretacion(IaResumen? ia)
    {
        var panel = new StackPanel { Spacing = 12 };
        var titulo = UiDron.Fila(8, UiDron.I(Ico.Bot, UiDron.Primario, 18), UiDron.T("Interpretación de la IA", 15, UiDron.Texto, FontWeight.SemiBold));
        if (ia?.Estado == "PARCIAL") titulo.Children.Add(UiDron.Badge("Parcial", "#FFF3E0", "#F16C07"));
        panel.Children.Add(titulo);

        var sintesis = ia?.Sintesis;
        if (sintesis == null)
        {
            panel.Children.Add(UiDron.T(ia == null || ia.Estado == "DESACTIVADO"
                ? "Este análisis se hizo sin interpretación de IA. Puedes volver a analizar el vuelo activándola."
                : ia.Mensaje ?? "La IA no generó resultados para este análisis.", 14, UiDron.Muted));
            return UiDron.Card(panel);
        }

        panel.Children.Add(UiDron.T(sintesis.Resumen, 14, UiDron.Texto));
        if (sintesis.HallazgosPrincipales.Count > 0)
        {
            panel.Children.Add(Lista("Hallazgos principales", null, sintesis.HallazgosPrincipales, UiDron.Muted));
        }
        if (!string.IsNullOrWhiteSpace(sintesis.ZonasCandidatasSiembra))
        {
            var zona = new StackPanel { Spacing = 4 };
            zona.Children.Add(UiDron.Fila(6, UiDron.I(Ico.Pin, "#065F46", 14), UiDron.T("Zonas candidatas para siembra", 14, "#065F46", FontWeight.SemiBold)));
            zona.Children.Add(UiDron.T(sintesis.ZonasCandidatasSiembra, 14, "#064E3B"));
            panel.Children.Add(Caja(zona, "#ECFDF5", "#A7F3D0"));
        }
        if (sintesis.Recomendaciones.Count > 0)
        {
            panel.Children.Add(Lista("Recomendaciones", Ico.Bombillo, sintesis.Recomendaciones, UiDron.Muted));
        }
        if (sintesis.Advertencias.Count > 0)
        {
            var lista = (StackPanel)Lista("Advertencias", Ico.Alerta, sintesis.Advertencias, "#78350F");
            ((TextBlock)((StackPanel)lista.Children[0]).Children[1]).Foreground = UiDron.Tc("#92400E");
            panel.Children.Add(Caja(lista, "#FFFBEB", "#FDE68A"));
        }
        panel.Children.Add(UiDron.T($"Generado por IA a partir de {ia!.CapturasInterpretadas} capturas. Verifica en campo antes de tomar decisiones.", 11, UiDron.Muted));
        return UiDron.Card(panel);
    }

    private static Control Lista(string titulo, string? icono, IEnumerable<string> elementos, string color)
    {
        var panel = new StackPanel { Spacing = 2 };
        var cabecera = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        if (icono != null) cabecera.Children.Add(UiDron.I(icono, color == UiDron.Muted ? UiDron.Texto : "#92400E", 14));
        else cabecera.Children.Add(new Border { Width = 0 });
        cabecera.Children.Add(UiDron.T(titulo, 14, UiDron.Texto, FontWeight.SemiBold));
        panel.Children.Add(cabecera);
        foreach (var e in elementos)
        {
            var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Margin = new Thickness(8, 0, 0, 0) };
            fila.Children.Add(UiDron.T("•", 14, color));
            var t = UiDron.T(e, 14, color);
            t.Margin = new Thickness(8, 0, 0, 0);
            Grid.SetColumn(t, 1);
            fila.Children.Add(t);
            panel.Children.Add(fila);
        }
        return panel;
    }

    private static Border Caja(Control hijo, string fondo, string borde) => new()
    {
        Background = UiDron.C(fondo),
        BorderBrush = UiDron.C(borde),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(12),
        Child = hijo,
    };

    private List<ResultadoCaptura> ListaFiltrada() => resultados
        .Where(r => !soloCriticas || r.EsCritica)
        .OrderBy(r => capturas.TryGetValue(r.CapturaId, out var c) ? c.NumeroCaptura : r.CapturaId)
        .ToList();

    private int Numero(int capturaId) => capturas.TryGetValue(capturaId, out var c) ? c.NumeroCaptura : capturaId;

    private string BandaDe(int capturaId) =>
        capturas.TryGetValue(capturaId, out var c) && !c.Archivos.ContainsKey("RGB") && c.Archivos.Count > 0 ? c.Archivos.Keys.First() : "RGB";

    private void PintarMapa()
    {
        if (panelMapa == null) return;
        panelMapa.Children.Clear();

        var cabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        cabecera.Children.Add(UiDron.T("Mapa por captura", 15, UiDron.Texto, FontWeight.SemiBold));
        var chk = new CheckBox { Content = "Solo críticas", IsChecked = soloCriticas, FontSize = 14, Foreground = UiDron.Tc(UiDron.Muted) };
        chk.IsCheckedChanged += (_, _) =>
        {
            soloCriticas = chk.IsChecked == true;
            PintarMapa();
        };
        Grid.SetColumn(chk, 1);
        cabecera.Children.Add(chk);
        panelMapa.Children.Add(cabecera);

        var botones = new WrapPanel { ItemSpacing = 6, LineSpacing = 6 };
        foreach (var c in Capas)
        {
            var b = new Button { Content = c.Texto };
            b.Classes.Add("chip");
            b.Classes.Set("activo", c.Valor == capa);
            ToolTip.SetTip(b, c.Descripcion);
            b.Click += (_, _) =>
            {
                capa = c.Valor;
                PintarMapa();
            };
            botones.Children.Add(b);
        }
        panelMapa.Children.Add(botones);
        panelMapa.Children.Add(UiDron.T(Capas.First(c => c.Valor == capa).Descripcion, 12, UiDron.Muted));

        if (cargandoResultados)
        {
            panelMapa.Children.Add(UiDron.Esqueleto(320));
            return;
        }
        if (errorResultados != null) panelMapa.Children.Add(UiDron.Aviso(errorResultados));

        var lista = ListaFiltrada();
        if (lista.Count == 0)
        {
            var vacio = UiDron.T(soloCriticas ? "No hay capturas críticas. ¡Buen estado general!" : "No hay resultados por captura.", 14, UiDron.Muted);
            vacio.HorizontalAlignment = HorizontalAlignment.Center;
            vacio.Margin = new Thickness(0, 24);
            panelMapa.Children.Add(vacio);
            return;
        }
        if (seleccion == null || lista.All(r => r.Id != seleccion)) seleccion = lista[0].Id;
        var actual = lista.First(r => r.Id == seleccion);

        var cuerpo = new Grid { ColumnDefinitions = new ColumnDefinitions("220,16,*") };
        var items = new StackPanel { Spacing = 8 };
        foreach (var r in lista) items.Children.Add(ItemCaptura(r));
        cuerpo.Children.Add(new ScrollViewer { MaxHeight = 560, Content = items, VerticalAlignment = VerticalAlignment.Top });

        var detalle = Detalle(actual);
        Grid.SetColumn(detalle, 2);
        cuerpo.Children.Add(detalle);
        panelMapa.Children.Add(cuerpo);
    }

    private Control ItemCaptura(ResultadoCaptura r)
    {
        var clase = UiDron.Clases.FirstOrDefault(x => x.Clave == r.Clasificacion);
        var panel = new StackPanel { Spacing = 4 };
        var cabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        cabecera.Children.Add(UiDron.T($"Captura {Numero(r.CapturaId)}", 14, UiDron.Texto, FontWeight.SemiBold));
        if (r.EsCritica)
        {
            var alerta = UiDron.I(Ico.Alerta, "#DC2626", 14);
            Grid.SetColumn(alerta, 1);
            cabecera.Children.Add(alerta);
        }
        panel.Children.Add(cabecera);
        panel.Children.Add(UiDron.T($"{clase.Texto ?? r.Clasificacion} · NDVI {(r.Ndvi != null ? UiDron.Num(r.Ndvi.Promedio) : "—")}", 11, clase.Color ?? UiDron.Muted));
        panel.Children.Add(UiDron.Barra(r.DistribucionNdvi));

        var activo = r.Id == seleccion;
        var borde = new Border
        {
            BorderBrush = UiDron.C(activo ? UiDron.Primario : UiDron.Borde),
            BorderThickness = new Thickness(activo ? 2 : 1),
            Background = UiDron.C(activo ? "#0D2D7A3E" : "#FFFFFF"),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(activo ? 7 : 8),
            Child = panel,
        };
        var boton = new Button { Content = borde, HorizontalAlignment = HorizontalAlignment.Stretch };
        boton.Classes.Add("plano");
        boton.Click += (_, _) =>
        {
            seleccion = r.Id;
            PintarMapa();
        };
        return boton;
    }

    private Control Detalle(ResultadoCaptura r)
    {
        var panel = new StackPanel { Spacing = 12 };
        var clave = $"capa-{vueloId}-{r.CapturaId}-{capa}";
        var banda = BandaDe(r.CapturaId);
        var capaActual = capa;
        panel.Children.Add(new Border
        {
            CornerRadius = new CornerRadius(12),
            ClipToBounds = true,
            Child = UiDron.Imagen(clave, () => AnalisisService.ImagenAsync(vueloId, r.CapturaId, capaActual, banda), 420, Stretch.Uniform, "#171717"),
        });

        var leyenda = Leyenda();
        if (leyenda != null) panel.Children.Add(leyenda);

        var clase = UiDron.Clases.FirstOrDefault(x => x.Clave == r.Clasificacion);
        var insignias = new WrapPanel { ItemSpacing = 8, LineSpacing = 6 };
        insignias.Children.Add(r.EsCritica ? UiDron.Badge("Crítica", "#FEE2E2", "#B91C1C") : UiDron.Badge("Sin alerta", "#D1FAE5", "#047857"));
        insignias.Children.Add(UiDron.T($"Clasificación: {clase.Texto ?? r.Clasificacion}", 12, UiDron.Muted));
        if (r.Ubicacion is { } u)
        {
            insignias.Children.Add(UiDron.IconoTexto(Ico.Pin,
                $"{u.Latitud.ToString("0.000000", CultureInfo.InvariantCulture)}, {u.Longitud.ToString("0.000000", CultureInfo.InvariantCulture)}"));
        }
        panel.Children.Add(insignias);

        panel.Children.Add(UiDron.Rejilla(4, 8, Indices.Select(i =>
        {
            var caja = new StackPanel();
            caja.Children.Add(UiDron.T(i.Nombre, 11, UiDron.Muted));
            var e = Indice(r, i.Clave);
            caja.Children.Add(UiDron.T(e != null ? UiDron.Num(e.Promedio) : "—", 14, UiDron.Texto, FontWeight.Bold));
            return (Control)new Border { Background = UiDron.C("#99E8F0E6"), CornerRadius = new CornerRadius(8), Padding = new Thickness(8), Child = caja };
        })));

        panel.Children.Add(UiDron.Rejilla(4, 8, UiDron.Clases.Select(c =>
        {
            var caja = new StackPanel();
            caja.Children.Add(UiDron.Fila(4, new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Background = UiDron.C(c.Color) }, UiDron.T(c.Texto, 12, UiDron.Muted)));
            caja.Children.Add(UiDron.T($"{Valor(r.DistribucionNdvi, c.Clave):0.0}%", 12, UiDron.Texto, FontWeight.SemiBold));
            return (Control)caja;
        })));

        if (r.InterpretacionIa is { } ia) panel.Children.Add(LoQueVeLaIa(ia));
        return panel;
    }

    private Control? Leyenda()
    {
        if (capa == "RGB") return null;
        if (capa == "CLASIFICACION")
        {
            var fila = new WrapPanel { ItemSpacing = 12, LineSpacing = 4 };
            foreach (var (_, texto, color) in UiDron.Clases)
            {
                fila.Children.Add(UiDron.Fila(6, new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(2), Background = UiDron.C(color) }, UiDron.T(texto, 12, UiDron.Texto)));
            }
            return fila;
        }
        if (!Escalas.TryGetValue(capa, out var escala)) return null;
        var degradado = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0.5, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0.5, RelativeUnit.Relative),
        };
        for (var i = 0; i < escala.Colores.Length; i++)
        {
            degradado.GradientStops.Add(new GradientStop(Color.Parse(escala.Colores[i]), (double)i / (escala.Colores.Length - 1)));
        }
        var panel = new StackPanel { Spacing = 4 };
        panel.Children.Add(new Border { Height = 10, CornerRadius = new CornerRadius(999), Background = degradado });
        var etiquetas = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        etiquetas.Children.Add(UiDron.T($"{escala.Bajo} ({UiDron.Num(escala.Minimo, "0.##")})", 11, UiDron.Muted));
        var alto = UiDron.T($"{escala.Alto} ({UiDron.Num(escala.Maximo, "0.##")})", 11, UiDron.Muted);
        Grid.SetColumn(alto, 1);
        etiquetas.Children.Add(alto);
        panel.Children.Add(etiquetas);
        return panel;
    }

    private static (string Fondo, string Color, string Texto) Nivel(string nivel) => nivel switch
    {
        "BAJA" => ("#DBEAFE", "#1D4ED8", "Baja"),
        "ALTA" => ("#FEE2E2", "#B91C1C", "Alta"),
        _ => ("#FEF3C7", "#B45309", "Media"),
    };

    private static Control LoQueVeLaIa(InterpretacionCaptura ia)
    {
        var panel = new StackPanel { Spacing = 8 };
        var cabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        cabecera.Children.Add(UiDron.Fila(6, UiDron.I(Ico.Bot, UiDron.Texto, 14), UiDron.T("Lo que ve la IA", 14, UiDron.Texto, FontWeight.SemiBold)));
        var (fondo, color, texto) = Nivel(ia.Confianza);
        var confianza = UiDron.Badge($"Confianza {texto.ToLowerInvariant()}", fondo, color);
        Grid.SetColumn(confianza, 1);
        cabecera.Children.Add(confianza);
        panel.Children.Add(cabecera);

        if (ia.CultivosVisibles.Count > 0) panel.Children.Add(UiDron.T($"Cultivos visibles: {string.Join(", ", ia.CultivosVisibles)}", 12, UiDron.Muted));
        if (ia.Hallazgos.Count == 0)
        {
            panel.Children.Add(UiDron.T("Sin hallazgos relevantes.", 12, UiDron.Muted));
        }
        foreach (var h in ia.Hallazgos)
        {
            var bloque = new StackPanel { Spacing = 2 };
            var linea = new WrapPanel { ItemSpacing = 6 };
            linea.Children.Add(UiDron.T(TiposHallazgo.TryGetValue(h.Tipo, out var t) ? t : h.Tipo, 12, UiDron.Texto, FontWeight.SemiBold));
            var (f, c, tx) = Nivel(h.Severidad);
            linea.Children.Add(UiDron.Badge(tx, f, c));
            if (!string.IsNullOrWhiteSpace(h.UbicacionEnImagen)) linea.Children.Add(UiDron.T($"· {h.UbicacionEnImagen}", 11, UiDron.Muted));
            bloque.Children.Add(linea);
            bloque.Children.Add(UiDron.T(h.Descripcion, 12, UiDron.Muted));
            panel.Children.Add(new Border { Background = UiDron.C("#99E8F0E6"), CornerRadius = new CornerRadius(8), Padding = new Thickness(8), Child = bloque });
        }
        if (ia.ZonaCandidataSiembra is { HayZonas: true } zona)
        {
            panel.Children.Add(new Border
            {
                Background = UiDron.C("#ECFDF5"),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8),
                Child = UiDron.T($"Zona candidata para siembra: {zona.Descripcion}", 12, "#065F46"),
            });
        }
        if (!string.IsNullOrWhiteSpace(ia.Recomendacion)) panel.Children.Add(UiDron.T($"Recomendación: {ia.Recomendacion}", 12, UiDron.Texto));

        return new Border
        {
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12),
            Child = panel,
        };
    }
}
