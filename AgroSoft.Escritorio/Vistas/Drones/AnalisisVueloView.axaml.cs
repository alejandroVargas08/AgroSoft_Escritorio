using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Comun;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Path = Avalonia.Controls.Shapes.Path;

namespace AgroSoft.Escritorio.Vistas.Drones;

public partial class AnalisisVueloView : UserControl
{
    private record Capa(string Valor, string Texto, string Descripcion);
    private record EscalaCapa(double Minimo, double Maximo, string[] Colores, string Bajo, string Alto);

    private static readonly Capa[] Capas =
    {
        new("RGB", "RGB", "Color verdadero — vista aérea real"),
        new("NDVI", "NDVI", "Índice de vegetación (rojo = estrés, verde = saludable)"),
        new("NDRE", "NDRE", "Índice de clorofila / nitrógeno foliar"),
        new("GNDVI", "GNDVI", "Índice verde de vegetación — clorofila"),
        new("NDWI", "NDWI", "Índice de agua — estrés hídrico"),
        new("CLASIFICACION", "CLASIFICACIÓN", "Mapa de cobertura por clase"),
    };

    private static readonly Dictionary<string, EscalaCapa> Leyendas = new()
    {
        ["NDVI"] = new(-0.1, 0.9, new[] { "#D73027", "#FC8D59", "#FEE08B", "#91CF60", "#1A9850" }, "Sin vigor", "Vigor alto"),
        ["GNDVI"] = new(-0.1, 0.9, new[] { "#D73027", "#FC8D59", "#FEE08B", "#91CF60", "#1A9850" }, "Baja actividad", "Alta actividad"),
        ["NDRE"] = new(-0.05, 0.6, new[] { "#D73027", "#FC8D59", "#FEE08B", "#91CF60", "#1A9850" }, "Poca clorofila", "Mucha clorofila"),
        ["NDWI"] = new(-0.6, 0.4, new[] { "#A6611A", "#DFC27D", "#F5F5F5", "#80CDC1", "#2C7BB6" }, "Seco", "Húmedo"),
    };

    private static readonly (string Clave, string Texto, string Color)[] Clases =
    {
        ("SALUDABLE", "Vegetación saludable", "#2D7A3E"),
        ("ESTRES_MODERADO", "Estrés moderado", "#F59E0B"),
        ("ESTRES_ALTO", "Estrés severo", "#EF4444"),
        ("SIN_VEGETACION", "Sin vegetación", "#9CA3AF"),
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

    private const string IcoCheck = "M2 12 A10 10 0 1 0 22 12 A10 10 0 1 0 2 12 Z M9 12 L11 14 L15 10";
    private const string IcoAlerta = "M21.73 18 L13.73 4 A2 2 0 0 0 10.25 4 L2.25 18 A2 2 0 0 0 4 21 H20 A2 2 0 0 0 21.73 18 M12 9 V13 M12 17 H12.01";
    private const string IcoInfo = "M2 12 A10 10 0 1 0 22 12 A10 10 0 1 0 2 12 Z M12 16 V12 M12 8 H12.01";
    private const string IcoCamara = "M14.5 4 H9.5 L7 7 H4 A2 2 0 0 0 2 9 V18 A2 2 0 0 0 4 20 H20 A2 2 0 0 0 22 18 V9 A2 2 0 0 0 20 7 H17 Z M9 13 A3 3 0 1 0 15 13 A3 3 0 1 0 9 13 Z";
    private const string IcoAtras = "M15 18 L9 12 L15 6";
    private const string IcoNovedad = "M2 12 A10 10 0 1 0 22 12 A10 10 0 1 0 2 12 Z M12 8 V12 M12 16 H12.01";
    private const string IcoTareas = "M9 2 H15 A1 1 0 0 1 16 3 V5 A1 1 0 0 1 15 6 H9 A1 1 0 0 1 8 5 V3 A1 1 0 0 1 9 2 Z M16 4 H18 A2 2 0 0 1 20 6 V20 A2 2 0 0 1 18 22 H6 A2 2 0 0 1 4 20 V6 A2 2 0 0 1 6 4 H8 M12 11 H16 M12 16 H16 M8 11 H8.01 M8 16 H8.01";

    private readonly Action<Control> navegar;
    private readonly int vueloId;
    private readonly int analisisId;
    private readonly DispatcherTimer temporizador = new() { Interval = TimeSpan.FromSeconds(3) };
    private readonly Dictionary<string, Bitmap> imagenes = new();
    private readonly Dictionary<int, Bitmap> miniaturas = new();
    private readonly Dictionary<int, Border> marcos = new();
    private readonly Dictionary<string, Button> botonesCapa = new();
    private Dictionary<int, Captura> capturas = new();
    private List<ResultadoCaptura> resultados = new();
    private ResultadoCaptura? seleccion;
    private string capa = "NDVI";
    private int solicitud;
    private bool visible = true;
    private bool cargando;

    public AnalisisVueloView() : this(_ => { }, 0, 0)
    {
    }

    public AnalisisVueloView(Action<Control> navegar, int vueloId, int analisisId)
    {
        InitializeComponent();
        this.navegar = navegar;
        this.vueloId = vueloId;
        this.analisisId = analisisId;

        foreach (var c in Capas)
        {
            var boton = new Button { Content = c.Texto, Tag = c.Valor };
            boton.Classes.Add("capa");
            ToolTip.SetTip(boton, c.Descripcion);
            boton.Click += Capa_Click;
            botonesCapa[c.Valor] = boton;
            PanelCapas.Children.Add(boton);
        }
        MarcarCapa();

        ChkCriticas.IsCheckedChanged += (_, _) => PintarMiniaturas();
        temporizador.Tick += async (_, _) => await CargarAsync();
        DetachedFromVisualTree += (_, _) =>
        {
            visible = false;
            temporizador.Stop();
        };

        PintarAcciones();
        _ = CargarAsync();
    }

    private async Task CargarAsync()
    {
        if (cargando || !visible) return;
        cargando = true;
        PanelError.IsVisible = false;

        var rAnalisis = await AnalisisService.ObtenerAnalisisAsync(analisisId);
        if (!rAnalisis.Ok || rAnalisis.Dato == null)
        {
            LblError.Text = $"No se pudo abrir el análisis. {rAnalisis.Mensaje}";
            PanelError.IsVisible = true;
            temporizador.Stop();
            cargando = false;
            return;
        }
        var analisis = rAnalisis.Dato;

        if (capturas.Count == 0)
        {
            var rVuelo = await AnalisisService.ObtenerVueloAsync(vueloId);
            var drones = await DronesService.ListarDronesAsync();
            var lotes = await DronesService.ListarLotesAsync();
            var rCapturas = await AnalisisService.CapturasAsync(vueloId);
            capturas = (rCapturas.Dato ?? new List<Captura>()).ToDictionary(c => c.Id);

            var vuelo = rVuelo.Dato;
            var lote = lotes.Dato?.FirstOrDefault(l => l.Id == vuelo?.LoteId)?.Nombre ?? (vuelo != null ? $"Lote #{vuelo.LoteId}" : "—");
            var dron = drones.Dato?.FirstOrDefault(d => d.Id == vuelo?.DronId);
            LblSubtitulo.Text = $"{vuelo?.Nombre ?? $"Vuelo #{vueloId}"} · {lote} · analizado {FormatoDron.FechaCorta(analisis.FinalizadoEn)}";
            LblCamara.Text = dron?.TipoCamara.ToUpperInvariant() == "MULTIESPECTRAL" ? "Multiespectral" : "RGB";
        }

        if (analisis.EnCurso)
        {
            Contenido.IsVisible = false;
            PanelEstado.IsVisible = true;
            BarraEstado.IsVisible = true;
            BarraEstado.Value = analisis.Progreso;
            LblEstadoTitulo.Text = $"Analizando… {analisis.Progreso:0}%";
            LblEstadoDetalle.Text = "Esta pantalla se actualizará sola cuando termine.";
            if (!temporizador.IsEnabled) temporizador.Start();
            cargando = false;
            return;
        }
        temporizador.Stop();

        if (analisis.Estado == "ERROR" || analisis.Resumen == null)
        {
            Contenido.IsVisible = false;
            PanelEstado.IsVisible = true;
            BarraEstado.IsVisible = false;
            LblEstadoTitulo.Text = "El análisis falló";
            LblEstadoDetalle.Text = analisis.MensajeError ?? "Ocurrió un error inesperado.";
            cargando = false;
            return;
        }

        PanelEstado.IsVisible = false;
        PintarResumen(analisis);
        Contenido.IsVisible = true;

        var rResultados = await AnalisisService.ResultadosAsync(analisisId);
        resultados = (rResultados.Dato ?? new List<ResultadoCaptura>())
            .OrderBy(r => capturas.TryGetValue(r.CapturaId, out var c) ? c.NumeroCaptura : r.CapturaId)
            .ToList();
        LblCapturasTitulo.Text = $"{resultados.Count} capturas procesadas · {resultados.Count(r => r.EsCritica)} críticas";
        if (!rResultados.Ok)
        {
            LblError.Text = $"No se pudieron cargar los resultados por captura. {rResultados.Mensaje}";
            PanelError.IsVisible = true;
        }

        PintarMiniaturas();
        cargando = false;
        await CargarMiniaturasAsync();
    }

    private void PintarResumen(Analisis analisis)
    {
        var resumen = analisis.Resumen!;
        var umbrales = analisis.Umbrales ?? new Umbrales();

        Dona.Children.Clear();
        PanelDistribucion.Children.Clear();
        var inicio = -90.0;
        foreach (var (clave, texto, color) in Clases)
        {
            var valor = resumen.DistribucionNdvi.TryGetValue(clave, out var v) ? v : 0;
            if (valor > 0) Dona.Children.Add(Arco(inicio, valor / 100 * 360, color));
            inicio += valor / 100 * 360;

            var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
            fila.Children.Add(new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(2), Background = FormatoDron.Color(color), VerticalAlignment = VerticalAlignment.Center });
            fila.Children.Add(Texto(texto, 12, "#5A6C5A", margen: new Thickness(8, 0), columna: 1));
            fila.Children.Add(Texto($"{valor:0.#}%", 12, "#1A2E1A", FontWeight.Bold, columna: 2));
            PanelDistribucion.Children.Add(fila);
        }
        LblUmbrales.Text = $"Umbrales NDVI: sin vegetación < {umbrales.SinVegetacion:0.##} · estrés alto < {umbrales.EstresAlto:0.##} · saludable ≥ {umbrales.Saludable:0.##}";

        PanelIndices.Children.Clear();
        var cobertura = resumen.Cobertura != null && resumen.Cobertura.TryGetValue("VEGETACION", out var cv) ? cv : (double?)null;
        PanelIndices.Children.Add(Indice("NDVI promedio", resumen.Ndvi?.Promedio, v => v.ToString("0.00"), v => v * 100, "#2D7A3E",
            v => v >= 0.6 ? "Vegetación en buen estado" : v >= 0.4 ? "Vigor moderado" : "Vigor bajo, revisar el lote"));
        PanelIndices.Children.Add(Indice("NDRE promedio", resumen.Ndre?.Promedio, v => v.ToString("0.00"), v => v * 100, "#3A9C50",
            v => v >= 0.4 ? "Nitrógeno foliar adecuado" : v >= 0.2 ? "Nitrógeno foliar aceptable" : "Posible deficiencia de nitrógeno"));
        PanelIndices.Children.Add(Indice("GNDVI promedio", resumen.Gndvi?.Promedio, v => v.ToString("0.00"), v => v * 100, "#569058",
            v => v >= 0.5 ? "Buena actividad fotosintética" : "Actividad fotosintética baja"));
        PanelIndices.Children.Add(Indice("Cobertura vegetal", cobertura, v => $"{v:0}%", v => v, "#569058",
            v => v >= 70 ? "Alta densidad de cultivo" : v >= 40 ? "Densidad media" : "Baja densidad de cultivo"));

        ListaIa.Children.Clear();
        var ia = resumen.Ia;
        var sintesis = ia?.Sintesis;
        InsigniaParcial.IsVisible = ia?.Estado == "PARCIAL";
        if (sintesis != null)
        {
            LblIa.Text = sintesis.Resumen;
            foreach (var h in sintesis.HallazgosPrincipales) ListaIa.Children.Add(Item(h, "#ECFDF5", "#D1FAE5", "#065F46", "#059669", IcoCheck));
            foreach (var a in sintesis.Advertencias) ListaIa.Children.Add(Item(a, "#FFF3E0", "#33F16C07", "#E65100", "#F16C07", IcoAlerta));
            foreach (var r in sintesis.Recomendaciones) ListaIa.Children.Add(Item(r, "#EFF6FF", "#DBEAFE", "#1E40AF", "#2563EB", IcoInfo));
            if (!string.IsNullOrWhiteSpace(sintesis.ZonasCandidatasSiembra))
                ListaIa.Children.Add(Item($"Zonas candidatas para siembra: {sintesis.ZonasCandidatasSiembra}", "#ECFDF5", "#D1FAE5", "#065F46", "#059669", IcoCheck));
            LblIaPie.Text = $"Generado por IA a partir de {ia!.CapturasInterpretadas} capturas. Verifica en campo antes de tomar decisiones.";
        }
        else
        {
            LblIa.Text = ia?.Estado == "DESACTIVADO" || ia == null
                ? "Este análisis se hizo sin interpretación de IA. Puedes volver a analizar el vuelo activándola."
                : ia.Mensaje ?? "La IA no generó resultados para este análisis.";
            LblIaPie.Text = string.Empty;
        }
        if (resumen.CapturasCriticas > 0)
        {
            ListaIa.Children.Add(Item($"{resumen.CapturasCriticas} capturas críticas (≥ {umbrales.PorcentajeCritico:0}% de estrés alto). Se recomienda inspección física en esas zonas.",
                "#FEF2F2", "#FEE2E2", "#991B1B", "#DC2626", IcoAlerta));
        }
    }

    private void PintarMiniaturas()
    {
        PanelMiniaturas.Children.Clear();
        marcos.Clear();
        var lista = ChkCriticas.IsChecked == true ? resultados.Where(r => r.EsCritica).ToList() : resultados;

        LblSinCapturas.IsVisible = lista.Count == 0;
        LblSinCapturas.Text = ChkCriticas.IsChecked == true
            ? "No hay capturas críticas. ¡Buen estado general!"
            : "No hay resultados por captura.";

        foreach (var r in lista) PanelMiniaturas.Children.Add(CrearMiniatura(r));

        if (lista.Count == 0)
        {
            seleccion = null;
            PanelCaptura.Children.Clear();
            ImgCapa.Source = null;
            PintarMapaEstado("Sin captura seleccionada", string.Empty);
            return;
        }
        if (seleccion == null || !lista.Contains(seleccion)) Seleccionar(lista[0]);
        else MarcarSeleccion();
    }

    private Control CrearMiniatura(ResultadoCaptura r)
    {
        var (borde, fondo) = r.EsCritica ? ("#F87171", "#FEF2F2")
            : r.Clasificacion == "ESTRES_MODERADO" ? ("#80F16C07", "#FFF3E0")
            : ("#262D7A3E", "#E8F0E6");

        var contenido = new Grid();
        if (miniaturas.TryGetValue(r.CapturaId, out var bitmap))
        {
            contenido.Children.Add(new Image { Source = bitmap, Stretch = Stretch.UniformToFill });
        }
        else
        {
            var color = r.EsCritica ? "#EF4444" : r.Clasificacion == "ESTRES_MODERADO" ? "#F16C07" : "#5A6C5A";
            contenido.Children.Add(Icono(IcoCamara, color, 18));
        }
        var numero = capturas.TryGetValue(r.CapturaId, out var c) ? c.NumeroCaptura : r.CapturaId;
        contenido.Children.Add(new Border
        {
            Background = FormatoDron.Color("#99000000"),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(4, 1),
            Margin = new Thickness(4),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Bottom,
            Child = Texto($"#{numero}", 10, "#FFFFFF", FontWeight.SemiBold),
        });

        var marco = new Border
        {
            Width = 84,
            Height = 84,
            CornerRadius = new CornerRadius(10),
            BorderThickness = new Thickness(2),
            BorderBrush = FormatoDron.Color(borde),
            Background = FormatoDron.Color(fondo),
            ClipToBounds = true,
            Child = contenido,
            Tag = borde,
        };
        marcos[r.Id] = marco;

        var celda = new Grid { Width = 90, Height = 90 };
        celda.Children.Add(new Border { Child = marco, Margin = new Thickness(0, 6, 6, 0) });
        if (r.EsCritica || r.Clasificacion == "ESTRES_MODERADO")
        {
            celda.Children.Add(new Border
            {
                Width = 16,
                Height = 16,
                CornerRadius = new CornerRadius(8),
                Background = FormatoDron.Color(r.EsCritica ? "#EF4444" : "#F16C07"),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Child = Texto(r.EsCritica ? "!" : "i", 10, "#FFFFFF", FontWeight.Bold, centrado: true),
            });
        }

        var boton = new Button { Content = celda, Tag = r };
        boton.Classes.Add("miniatura");
        boton.Click += (_, _) => Seleccionar(r);
        return boton;
    }

    private async Task CargarMiniaturasAsync()
    {
        foreach (var r in resultados.Take(60).ToList())
        {
            if (!visible) return;
            if (miniaturas.ContainsKey(r.CapturaId)) continue;
            var bytes = await AnalisisService.MiniaturaAsync(vueloId, r.CapturaId, BandaDe(r.CapturaId));
            if (bytes == null) continue;
            try
            {
                miniaturas[r.CapturaId] = new Bitmap(new MemoryStream(bytes));
            }
            catch (Exception)
            {
                continue;
            }
            if (marcos.TryGetValue(r.Id, out var marco) && marco.Child is Grid grid)
            {
                grid.Children.RemoveAt(0);
                grid.Children.Insert(0, new Image { Source = miniaturas[r.CapturaId], Stretch = Stretch.UniformToFill });
            }
        }
    }

    private string BandaDe(int capturaId) =>
        capturas.TryGetValue(capturaId, out var c) && !c.Archivos.ContainsKey("RGB") && c.Archivos.Count > 0
            ? c.Archivos.Keys.First()
            : "RGB";

    private void Seleccionar(ResultadoCaptura r)
    {
        seleccion = r;
        MarcarSeleccion();
        PintarCaptura();
        _ = CargarImagenAsync();
    }

    private void MarcarSeleccion()
    {
        foreach (var (id, marco) in marcos)
        {
            var activo = seleccion?.Id == id;
            marco.BorderBrush = activo ? FormatoDron.Color("#2D7A3E") : FormatoDron.Color((string)marco.Tag!);
            marco.BorderThickness = new Thickness(activo ? 3 : 2);
        }
    }

    private void Capa_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string valor }) return;
        capa = valor;
        MarcarCapa();
        _ = CargarImagenAsync();
    }

    private void MarcarCapa()
    {
        foreach (var (valor, boton) in botonesCapa) boton.Classes.Set("activa", valor == capa);
        PintarLeyenda();
    }

    private async Task CargarImagenAsync()
    {
        if (seleccion == null) return;
        var r = seleccion;
        var numero = ++solicitud;
        var clave = $"{r.CapturaId}-{capa}";
        var info = Capas.First(c => c.Valor == capa);

        if (imagenes.TryGetValue(clave, out var guardada))
        {
            ImgCapa.Source = guardada;
            PanelMapaEstado.IsVisible = false;
            return;
        }

        ImgCapa.Source = null;
        PintarMapaEstado($"Cargando {info.Texto}…", info.Descripcion);
        var bytes = await AnalisisService.ImagenAsync(vueloId, r.CapturaId, capa, BandaDe(r.CapturaId));
        if (numero != solicitud || !visible) return;
        if (bytes == null)
        {
            PintarMapaEstado("Sin imagen", $"No se pudo generar la capa {info.Texto} para esta captura.");
            return;
        }
        try
        {
            var bitmap = new Bitmap(new MemoryStream(bytes));
            imagenes[clave] = bitmap;
            ImgCapa.Source = bitmap;
            PanelMapaEstado.IsVisible = false;
        }
        catch (Exception)
        {
            PintarMapaEstado("Sin imagen", "El archivo recibido no es una imagen válida.");
        }
    }

    private void PintarMapaEstado(string titulo, string detalle)
    {
        LblMapaTitulo.Text = titulo;
        LblMapaDetalle.Text = detalle;
        PanelMapaEstado.IsVisible = true;
    }

    private void PintarLeyenda()
    {
        PanelLeyenda.Children.Clear();
        Leyenda.IsVisible = capa != "RGB";
        if (capa == "CLASIFICACION")
        {
            foreach (var (_, texto, color) in Clases)
            {
                var fila = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
                fila.Children.Add(new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(2), Background = FormatoDron.Color(color) });
                fila.Children.Add(Texto(texto, 10, "#FFFFFF"));
                PanelLeyenda.Children.Add(fila);
            }
            return;
        }
        if (!Leyendas.TryGetValue(capa, out var leyenda)) return;

        var degradado = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0.5, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0.5, RelativeUnit.Relative),
        };
        for (var i = 0; i < leyenda.Colores.Length; i++)
        {
            degradado.GradientStops.Add(new GradientStop(Color.Parse(leyenda.Colores[i]), (double)i / (leyenda.Colores.Length - 1)));
        }
        PanelLeyenda.Children.Add(new Border { Height = 8, CornerRadius = new CornerRadius(4), Background = degradado });

        var etiquetas = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        etiquetas.Children.Add(Texto($"{leyenda.Bajo} ({leyenda.Minimo:0.##})", 10, "#FFFFFF"));
        etiquetas.Children.Add(Texto($"{leyenda.Alto} ({leyenda.Maximo:0.##})", 10, "#FFFFFF", columna: 1, margen: new Thickness(12, 0, 0, 0)));
        PanelLeyenda.Children.Add(etiquetas);
    }

    private void PintarCaptura()
    {
        PanelCaptura.Children.Clear();
        if (seleccion is not { } r) return;
        var numero = capturas.TryGetValue(r.CapturaId, out var c) ? c.NumeroCaptura : r.CapturaId;
        var clase = Clases.FirstOrDefault(x => x.Clave == r.Clasificacion);

        var cabecera = new WrapPanel { ItemSpacing = 8, LineSpacing = 6 };
        cabecera.Children.Add(Texto($"Captura {numero}", 15, "#1A2E1A", FontWeight.SemiBold));
        cabecera.Children.Add(Insignia(r.EsCritica ? "Crítica" : "Sin alerta", r.EsCritica ? "#FEE2E2" : "#D1FAE5", r.EsCritica ? "#B91C1C" : "#047857"));
        cabecera.Children.Add(Texto($"Clasificación: {clase.Texto ?? r.Clasificacion}", 12, "#5A6C5A", centrado: false));
        if (r.Ubicacion is { } u)
        {
            cabecera.Children.Add(Texto($"Ubicación: {u.Latitud.ToString("0.000000", CultureInfo.InvariantCulture)}, {u.Longitud.ToString("0.000000", CultureInfo.InvariantCulture)}", 12, "#5A6C5A"));
        }
        PanelCaptura.Children.Add(cabecera);

        var indices = new Grid { ColumnDefinitions = new ColumnDefinitions("*,8,*,8,*,8,*") };
        var datos = new (string Nombre, EstadisticasIndice? Valor)[] { ("NDVI", r.Ndvi), ("NDRE", r.Ndre), ("GNDVI", r.Gndvi), ("NDWI", r.Ndwi) };
        for (var i = 0; i < datos.Length; i++)
        {
            var caja = new StackPanel();
            caja.Children.Add(Texto(datos[i].Nombre, 11, "#5A6C5A"));
            caja.Children.Add(Texto(datos[i].Valor is { } e ? e.Promedio.ToString("0.00") : "—", 16, "#1A2E1A", FontWeight.Bold));
            var borde = new Border { Background = FormatoDron.Color("#99E8F0E6"), CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 6), Child = caja };
            Grid.SetColumn(borde, i * 2);
            indices.Children.Add(borde);
        }
        PanelCaptura.Children.Add(indices);

        var distribucion = new WrapPanel { ItemSpacing = 16, LineSpacing = 4 };
        foreach (var (clave, texto, color) in Clases)
        {
            var valor = r.DistribucionNdvi.TryGetValue(clave, out var v) ? v : 0;
            var item = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            item.Children.Add(new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Background = FormatoDron.Color(color), VerticalAlignment = VerticalAlignment.Center });
            item.Children.Add(Texto(texto, 12, "#5A6C5A"));
            item.Children.Add(Texto($"{valor:0.#}%", 12, "#1A2E1A", FontWeight.SemiBold));
            distribucion.Children.Add(item);
        }
        PanelCaptura.Children.Add(distribucion);

        if (r.InterpretacionIa is not { } ia) return;
        var caja2 = new StackPanel { Spacing = 8 };
        var titulo = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        titulo.Children.Add(Texto("Lo que ve la IA en esta captura", 13, "#1A2E1A", FontWeight.SemiBold));
        var (fondoConf, colorConf) = ColoresNivel(ia.Confianza);
        var confianza = Insignia($"Confianza {TextoNivel(ia.Confianza).ToLowerInvariant()}", fondoConf, colorConf);
        Grid.SetColumn(confianza, 1);
        titulo.Children.Add(confianza);
        caja2.Children.Add(titulo);

        if (ia.CultivosVisibles.Count > 0) caja2.Children.Add(Texto($"Cultivos visibles: {string.Join(", ", ia.CultivosVisibles)}", 12, "#5A6C5A"));
        if (ia.Hallazgos.Count == 0) caja2.Children.Add(Texto("Sin hallazgos relevantes.", 12, "#5A6C5A"));
        foreach (var h in ia.Hallazgos)
        {
            var hallazgo = new StackPanel { Spacing = 2 };
            var linea = new WrapPanel { ItemSpacing = 6 };
            linea.Children.Add(Texto(TiposHallazgo.TryGetValue(h.Tipo, out var t) ? t : h.Tipo, 12, "#1A2E1A", FontWeight.SemiBold));
            var (fondoSev, colorSev) = ColoresNivel(h.Severidad);
            linea.Children.Add(Insignia(TextoNivel(h.Severidad), fondoSev, colorSev));
            if (!string.IsNullOrWhiteSpace(h.UbicacionEnImagen)) linea.Children.Add(Texto($"· {h.UbicacionEnImagen}", 11, "#5A6C5A"));
            hallazgo.Children.Add(linea);
            hallazgo.Children.Add(Texto(h.Descripcion, 12, "#5A6C5A"));
            caja2.Children.Add(new Border { Background = FormatoDron.Color("#99E8F0E6"), CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 8), Child = hallazgo });
        }
        if (ia.ZonaCandidataSiembra is { HayZonas: true } zona)
        {
            caja2.Children.Add(new Border
            {
                Background = FormatoDron.Color("#ECFDF5"),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 8),
                Child = Texto($"Zona candidata para siembra: {zona.Descripcion}", 12, "#065F46"),
            });
        }
        if (!string.IsNullOrWhiteSpace(ia.Recomendacion)) caja2.Children.Add(Texto($"Recomendación: {ia.Recomendacion}", 12, "#1A2E1A"));

        PanelCaptura.Children.Add(new Border
        {
            BorderBrush = FormatoDron.Color("#262D7A3E"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12),
            Child = caja2,
        });
    }

    private void PintarAcciones()
    {
        PanelAcciones.Children.Clear();
        var rol = SesionActual.Usuario?.Rol ?? RolUsuario.Usuario;
        if (rol is RolUsuario.Aprendiz or RolUsuario.Usuario)
        {
            PanelAcciones.Children.Add(Accion("Reportar novedad sobre este lote", IcoNovedad, () =>
                navegar(new EnConstruccionView("Mis Novedades", "Aquí podrás reportar una novedad sobre el lote de este vuelo."))));
        }
        else
        {
            PanelAcciones.Children.Add(Accion("Crear incidencia", IcoAlerta, () =>
                navegar(new EnConstruccionView("Nueva incidencia", "Registra la plaga o enfermedad detectada en el análisis del vuelo."))));
            PanelAcciones.Children.Add(Accion("Planear tratamiento", IcoTareas, () =>
                navegar(new EnConstruccionView("Nueva actividad", "Planea el tratamiento para las zonas con estrés detectadas por el dron."))));
        }
        var volver = Accion("Volver al vuelo", IcoAtras, VolverAlVuelo);
        volver.Classes.Remove("chico");
        volver.Classes.Add("atras");
        PanelAcciones.Children.Add(volver);
    }

    private void VolverAlVuelo() => navegar(new DetalleVueloView(navegar, vueloId, "analisis"));

    private void Atras_Click(object? sender, RoutedEventArgs e) => VolverAlVuelo();

    private void Reintentar_Click(object? sender, RoutedEventArgs e) => _ = CargarAsync();

    private static Button Accion(string texto, string icono, Action alPulsar)
    {
        var contenido = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        contenido.Children.Add(Icono(icono, "#1A4D2E", 14));
        contenido.Children.Add(new TextBlock { Text = texto, VerticalAlignment = VerticalAlignment.Center });
        var boton = new Button { Content = contenido, Height = 36, Padding = new Thickness(14, 0) };
        boton.Classes.Add("chico");
        boton.Click += (_, _) => alPulsar();
        return boton;
    }

    private static Control Indice(string nombre, double? valor, Func<double, string> formato, Func<double, double> porcentaje, string color, Func<double, string> consejo)
    {
        var panel = new StackPanel { Spacing = 4 };
        var cabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        cabecera.Children.Add(Texto(nombre, 12, "#5A6C5A"));
        cabecera.Children.Add(Texto(valor is double v ? formato(v) : "—", 12, "#1A2E1A", FontWeight.Bold, columna: 1));
        panel.Children.Add(cabecera);

        var p = valor is double x ? Math.Clamp(porcentaje(x), 0, 100) : 0;
        var barra = new Grid { Height = 8, ColumnDefinitions = new ColumnDefinitions($"{Math.Max(p, 0.01).ToString(CultureInfo.InvariantCulture)}*,{Math.Max(100 - p, 0.01).ToString(CultureInfo.InvariantCulture)}*") };
        var fondo = new Border { Background = FormatoDron.Color("#E8F0E6"), CornerRadius = new CornerRadius(4) };
        Grid.SetColumnSpan(fondo, 2);
        barra.Children.Add(fondo);
        if (p > 0) barra.Children.Add(new Border { Background = FormatoDron.Color(color), CornerRadius = new CornerRadius(4) });
        panel.Children.Add(barra);

        panel.Children.Add(Texto(valor is double y ? consejo(y) : "Sin datos", 10, "#5A6C5A"));
        return panel;
    }

    private static Control Item(string texto, string fondo, string borde, string color, string colorIcono, string icono)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        var ico = Icono(icono, colorIcono, 14);
        ico.VerticalAlignment = VerticalAlignment.Top;
        ico.Margin = new Thickness(0, 1, 8, 0);
        grid.Children.Add(ico);
        grid.Children.Add(Texto(texto, 12, color, columna: 1));
        return new Border
        {
            Background = FormatoDron.Color(fondo),
            BorderBrush = FormatoDron.Color(borde),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8),
            Child = grid,
        };
    }

    private static Path Arco(double inicio, double barrido, string color)
    {
        const double centro = 60, radio = 42;
        var hueco = barrido >= 359.9 ? 0 : Math.Min(2, barrido / 2);
        var a1 = (inicio + hueco / 2) * Math.PI / 180;
        var a2 = (inicio + barrido - hueco / 2) * Math.PI / 180;
        string N(double n) => n.ToString("0.###", CultureInfo.InvariantCulture);

        string datos;
        if (barrido >= 359.9)
        {
            datos = $"M {N(centro)} {N(centro - radio)} A {N(radio)} {N(radio)} 0 1 1 {N(centro)} {N(centro + radio)} A {N(radio)} {N(radio)} 0 1 1 {N(centro)} {N(centro - radio)}";
        }
        else
        {
            var x1 = centro + radio * Math.Cos(a1);
            var y1 = centro + radio * Math.Sin(a1);
            var x2 = centro + radio * Math.Cos(a2);
            var y2 = centro + radio * Math.Sin(a2);
            var grande = barrido - hueco > 180 ? 1 : 0;
            datos = $"M {N(x1)} {N(y1)} A {N(radio)} {N(radio)} 0 {grande} 1 {N(x2)} {N(y2)}";
        }
        return new Path
        {
            Data = StreamGeometry.Parse(datos),
            Stroke = FormatoDron.Color(color),
            StrokeThickness = 20,
        };
    }

    private static Viewbox Icono(string datos, string color, double tamano)
    {
        var path = new Path
        {
            Data = StreamGeometry.Parse(datos),
            Stroke = FormatoDron.Color(color),
            StrokeThickness = 2,
            StrokeLineCap = PenLineCap.Round,
            StrokeJoin = PenLineJoin.Round,
        };
        var canvas = new Canvas { Width = 24, Height = 24 };
        canvas.Children.Add(path);
        return new Viewbox { Width = tamano, Height = tamano, Child = canvas, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    }

    private static Border Insignia(string texto, string fondo, string color) => new()
    {
        Background = FormatoDron.Color(fondo),
        CornerRadius = new CornerRadius(999),
        Padding = new Thickness(8, 2),
        VerticalAlignment = VerticalAlignment.Center,
        Child = Texto(texto, 11, color, FontWeight.SemiBold),
    };

    private static TextBlock Texto(string texto, double tamano, string color, FontWeight? peso = null, int columna = 0, Thickness? margen = null, bool centrado = false)
    {
        var bloque = new TextBlock
        {
            Text = texto,
            FontSize = tamano,
            Foreground = FormatoDron.Color(color),
            FontWeight = peso ?? FontWeight.Normal,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = margen ?? new Thickness(0),
        };
        if (centrado) bloque.HorizontalAlignment = HorizontalAlignment.Center;
        Grid.SetColumn(bloque, columna);
        return bloque;
    }

    private static string TextoNivel(string nivel) => nivel switch
    {
        "BAJA" => "Baja",
        "ALTA" => "Alta",
        _ => "Media",
    };

    private static (string Fondo, string Color) ColoresNivel(string nivel) => nivel switch
    {
        "BAJA" => ("#DBEAFE", "#1D4ED8"),
        "ALTA" => ("#FEE2E2", "#B91C1C"),
        _ => ("#FEF3C7", "#B45309"),
    };
}
