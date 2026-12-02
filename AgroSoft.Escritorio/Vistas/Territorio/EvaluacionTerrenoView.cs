using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Drones;
using AgroSoft.Escritorio.Vistas.Mapas;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace AgroSoft.Escritorio.Vistas.Territorio;

public class EvaluacionTerrenoView : UserControl
{
    private static readonly CultureInfo Es = new("es-CO");

    private static readonly Dictionary<string, string> Etapas = new()
    {
        ["TOPOGRAFIA"] = "Midiendo altitud y pendiente",
        ["CLIMA_Y_SUELO"] = "Consultando clima y suelo",
        ["COBERTURA"] = "Analizando qué hay sobre el terreno",
        ["APTITUD"] = "Calculando la aptitud de cada cultivo",
        ["DISENO"] = "Diseñando la siembra",
    };

    private static readonly Dictionary<string, (string Texto, string Fondo, string Color, string Barra)> Clases = new()
    {
        ["ALTA"] = ("Aptitud alta", "#D1FAE5", "#047857", "#10B981"),
        ["MODERADA"] = ("Moderada", "#DBEAFE", "#1D4ED8", "#3B82F6"),
        ["MARGINAL"] = ("Marginal", "#FFF3E0", "#F16C07", "#F59E0B"),
        ["NO_APTO"] = ("No apto", "#FEE2E2", "#B91C1C", "#DC2626"),
        ["SIN_DATOS"] = ("Sin datos", UiDron.MutedFondo, UiDron.Muted, "#9CA3AF"),
    };

    private static readonly Dictionary<string, string> Trazados = new()
    {
        ["SURCOS_RECTOS"] = "Surcos rectos",
        ["CURVAS_DE_NIVEL"] = "Curvas de nivel",
        ["CURVAS_CON_BARRERAS"] = "Curvas de nivel con barreras vivas",
        ["TERRAZAS"] = "Terrazas",
        ["NO_RECOMENDADO"] = "No recomendado para cultivos limpios",
    };

    private static readonly string[] OrdenZonas = { "NO_SEMBRABLE", "YA_SEMBRADO", "BOSQUE", "LIBRE" };

    private static readonly Dictionary<string, (string Texto, string Color, double Opacidad)> Zonas = new()
    {
        ["NO_SEMBRABLE"] = ("No se puede sembrar", "#DC2626", 0.45),
        ["YA_SEMBRADO"] = ("Ya sembrado", "#2563EB", 0.4),
        ["BOSQUE"] = ("Bosque o rastrojo", "#166534", 0.45),
        ["LIBRE"] = ("Libre para sembrar", "#22C55E", 0.15),
    };

    private static readonly string[] OrdenObjetos = { "CONSTRUCCION", "VIA", "AGUA", "BOSQUE", "ARBOL" };

    private static readonly Dictionary<string, (string Texto, string Plural, string Color)> Objetos = new()
    {
        ["CONSTRUCCION"] = ("Casa o construcción", "Casas y construcciones", "#EF4444"),
        ["VIA"] = ("Vía o camino", "Vías y caminos", "#F97316"),
        ["AGUA"] = ("Agua", "Agua (estanques, quebradas)", "#0EA5E9"),
        ["BOSQUE"] = ("Bosque", "Bosques", "#15803D"),
        ["ARBOL"] = ("Árboles", "Árboles", "#4ADE80"),
    };

    private static readonly (string Clave, string Texto)[] FuentesObjeto =
    {
        ("OSM", "OpenStreetMap"),
        ("MICROSOFT", "Microsoft (edificios)"),
        ("IA_DRON", "IA en las fotos del dron"),
        ("IA_SATELITE", "IA en la imagen satelital"),
    };

    private static readonly Dictionary<string, string> FuenteCobertura = new()
    {
        ["DRON"] = "vuelo de dron",
        ["SATELITE"] = "imagen satelital",
        ["DRON_Y_SATELITE"] = "vuelo de dron + imagen satelital para lo que el dron no cubrió",
        ["MAPA"] = "mapas (OpenStreetMap, Microsoft) y detección con IA",
    };

    private const string ColorSurcos = "#FBBF24";
    private const string Naranja = "#E65100";
    private const double RadioPuntoM = 4;

    private readonly int id;
    private readonly string nombre;
    private readonly Action volver;
    private readonly StackPanel raiz = new() { Spacing = 16 };
    private readonly Dictionary<string, EvalDisenoDto> calculados = new();
    private readonly HashSet<string> calculando = new();

    private EvaluacionDetalleDto? evaluacion;
    private string? error;
    private bool desmontado;
    private bool siguiendo;
    private bool resultadoPintado;
    private string? codigoElegido;
    private bool verHuellas;
    private bool verObjetos = true;

    private MapaSatelital? mapa;
    private TextBlock? tituloMapa;
    private TextBlock? trazadoMapa;
    private WrapPanel? leyenda;
    private StackPanel? listaCultivos;
    private StackPanel? panelDiseno;
    private Control? tarjetaZonas;
    private int indiceZonas = -1;

    private RotateTransform? giro;
    private DispatcherTimer? reloj;

    public EvaluacionTerrenoView(int id, string nombre, Action volver)
    {
        this.id = id;
        this.nombre = nombre;
        this.volver = volver;
        Content = raiz;
        DetachedFromVisualTree += (_, _) =>
        {
            desmontado = true;
            reloj?.Stop();
        };

        Pintar();
        _ = SeguirAsync();
    }

    private async Task SeguirAsync()
    {
        if (siguiendo) return;
        siguiendo = true;

        while (!desmontado)
        {
            var r = await EvaluacionTerrenoService.ObtenerAsync(id);
            if (desmontado) break;

            if (r.Ok && r.Dato != null)
            {
                evaluacion = r.Dato;
                error = null;
            }
            else
            {
                error = string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo cargar la evaluación" : r.Mensaje;
            }

            Pintar();
            if (error != null || evaluacion is { Estado: "COMPLETADO" or "ERROR" }) break;
            await Task.Delay(3000);
        }

        siguiendo = false;
    }

    private void Reintentar()
    {
        error = null;
        Pintar();
        _ = SeguirAsync();
    }

    private string? Codigo => codigoElegido ?? evaluacion?.Disenos?.FirstOrDefault()?.CultivoCodigo;

    private EvalDisenoDto? Diseno
    {
        get
        {
            var codigo = Codigo;
            if (codigo == null) return null;
            return evaluacion?.Disenos?.FirstOrDefault(d => d.CultivoCodigo == codigo)
                ?? (calculados.TryGetValue(codigo, out var d) ? d : null);
        }
    }

    private List<EvalZonaDto> ZonasMapa()
    {
        var zonas = evaluacion?.Perfil?.Cobertura?.Zonas;
        if (zonas is { Count: > 0 }) return zonas;
        return Diseno?.ZonasExcluidas ?? new List<EvalZonaDto>();
    }

    private List<EvalObjetoDto> ObjetosMapa() => evaluacion?.Perfil?.Objetos ?? new List<EvalObjetoDto>();

    private void Pintar()
    {
        if (resultadoPintado) return;

        raiz.Children.Clear();
        var subtitulo = evaluacion?.Nombre ?? (string.IsNullOrWhiteSpace(nombre) ? "Cargando..." : nombre);
        raiz.Children.Add(UiDron.Cabecera("Evaluación del terreno", subtitulo, volver));

        if (error != null)
        {
            raiz.Children.Add(UiDron.Aviso(error, "error", UiDron.Btn("Reintentar", "outline", null, true, Reintentar)));
            return;
        }

        if (evaluacion == null)
        {
            raiz.Children.Add(UiDron.T("Cargando evaluación...", 14, UiDron.Muted));
            return;
        }

        switch (evaluacion.Estado)
        {
            case "PENDIENTE":
            case "PROCESANDO":
                PintarProgreso(evaluacion);
                break;
            case "ERROR":
                reloj?.Stop();
                raiz.Children.Add(UiDron.Aviso($"La evaluación falló: {evaluacion.MensajeError}", "error"));
                break;
            case "COMPLETADO":
                reloj?.Stop();
                if (evaluacion.Perfil != null)
                {
                    PintarResultado(evaluacion);
                    resultadoPintado = true;
                }
                break;
        }
    }

    private void PintarProgreso(EvaluacionDetalleDto e)
    {
        var icono = UiDron.I(Ico.Cargando, UiDron.Primario, 16);
        giro = new RotateTransform();
        icono.RenderTransform = giro;
        icono.RenderTransformOrigin = RelativePoint.Center;
        if (reloj == null)
        {
            reloj = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
            reloj.Tick += (_, _) =>
            {
                if (giro != null) giro.Angle = (giro.Angle + 12) % 360;
            };
        }
        if (!reloj.IsEnabled) reloj.Start();

        var etapa = e.Etapa != null && Etapas.TryGetValue(e.Etapa, out var texto) ? texto : "En cola...";

        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(UiDron.Fila(8, icono, UiDron.T(etapa, 14, UiDron.Texto, FontWeight.SemiBold)));
        panel.Children.Add(UiDron.BarraSimple(Math.Max(e.Progreso, 5), UiDron.Primario, 8));
        panel.Children.Add(UiDron.T("Puede tardar varios minutos si la IA revisa la imagen satelital y las fotos del dron. La página se actualiza sola.", 12, UiDron.Muted));
        raiz.Children.Add(UiDron.Card(panel));
    }

    private void PintarResultado(EvaluacionDetalleDto e)
    {
        var fila1 = new Grid { ColumnDefinitions = new ColumnDefinitions("3*,16,2*") };
        fila1.Children.Add(TarjetaMapa(e));
        var perfil = TarjetaPerfil(e.Perfil!);
        Grid.SetColumn(perfil, 2);
        fila1.Children.Add(perfil);
        raiz.Children.Add(fila1);

        var fila2 = new Grid { ColumnDefinitions = new ColumnDefinitions("*,16,*") };
        fila2.Children.Add(TarjetaCultivos());
        var diseno = TarjetaDiseno();
        Grid.SetColumn(diseno, 2);
        fila2.Children.Add(diseno);
        raiz.Children.Add(fila2);

        var objetos = TarjetaObjetos(ObjetosMapa(), e.Perfil!);
        if (objetos != null) raiz.Children.Add(objetos);

        indiceZonas = raiz.Children.Count;
        tarjetaZonas = TarjetaZonas(ZonasMapa());
        if (tarjetaZonas != null) raiz.Children.Add(tarjetaZonas);

        if (e.Advertencias.Count > 0) raiz.Children.Add(TarjetaAdvertencias(e.Advertencias));

        ActualizarSeleccion();
        mapa!.AjustarVista(e.Poligono);
    }

    private Control TarjetaMapa(EvaluacionDetalleDto e)
    {
        tituloMapa = UiDron.T(string.Empty, 13, UiDron.Texto, FontWeight.SemiBold, false);
        trazadoMapa = UiDron.T(string.Empty, 11, UiDron.Muted, envolver: false);
        trazadoMapa.HorizontalAlignment = HorizontalAlignment.Right;
        trazadoMapa.VerticalAlignment = VerticalAlignment.Center;

        var cabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        var icono = UiDron.I("TrendingUp", UiDron.Primario, 14);
        icono.Margin = new Thickness(0, 0, 8, 0);
        cabecera.Children.Add(icono);
        Grid.SetColumn(tituloMapa, 1);
        cabecera.Children.Add(tituloMapa);
        Grid.SetColumn(trazadoMapa, 2);
        cabecera.Children.Add(trazadoMapa);

        var barraSuperior = new Border { Background = UiDron.C(UiDron.MutedFondo), Padding = new Thickness(12), Child = cabecera };
        DockPanel.SetDock(barraSuperior, Dock.Top);

        leyenda = new WrapPanel { ItemSpacing = 12, LineSpacing = 6, Margin = new Thickness(12, 8) };
        DockPanel.SetDock(leyenda, Dock.Bottom);

        mapa = new MapaSatelital { MinHeight = 480 };

        var dock = new DockPanel();
        dock.Children.Add(barraSuperior);
        dock.Children.Add(leyenda);
        dock.Children.Add(MapaSatelital.ConControles(mapa));

        var tarjeta = UiDron.Card(dock, new Thickness(0));
        tarjeta.ClipToBounds = true;
        return tarjeta;
    }

    private void ActualizarSeleccion()
    {
        var diseno = Diseno;
        var codigo = Codigo;
        if (codigo != null && diseno == null && !calculando.Contains(codigo)) _ = CalcularAsync(codigo);

        if (tituloMapa != null) tituloMapa.Text = diseno != null ? $"Diseño para {diseno.CultivoNombre}" : "Selecciona un cultivo";
        if (trazadoMapa != null)
        {
            trazadoMapa.Text = diseno == null
                ? string.Empty
                : (Trazados.TryGetValue(diseno.SistemaTrazado, out var t) ? t : diseno.SistemaTrazado)
                  + (diseno.SurcosPorLinea > 1 ? $" · cada línea = {diseno.SurcosPorLinea} surcos" : string.Empty);
        }

        ActualizarMapa();
        ActualizarLeyenda();
        ActualizarCultivos();
        ActualizarDiseno();
        ActualizarZonas();
    }

    private async Task CalcularAsync(string codigo)
    {
        calculando.Add(codigo);
        ActualizarDiseno();
        var r = await EvaluacionTerrenoService.DisenarAsync(id, codigo);
        calculando.Remove(codigo);
        if (desmontado) return;
        if (r.Ok && r.Dato?.Diseno != null) calculados[codigo] = r.Dato.Diseno;
        if (Codigo == codigo) ActualizarSeleccion();
    }

    private void Elegir(string codigo)
    {
        if (codigo == Codigo) return;
        codigoElegido = codigo;
        ActualizarSeleccion();
    }

    private static string FuenteDe(EvalObjetoDto o) => string.IsNullOrWhiteSpace(o.Fuente) ? "OSM" : o.Fuente;

    private static bool EsIa(EvalObjetoDto o) => FuenteDe(o) is "IA_DRON" or "IA_SATELITE";

    private static string TipoDe(EvalZonaDto z) => z.Tipo != null && Zonas.ContainsKey(z.Tipo) ? z.Tipo : "NO_SEMBRABLE";

    private void ActualizarMapa()
    {
        if (mapa == null || evaluacion == null) return;
        var zonas = ZonasMapa();
        var objetos = ObjetosMapa();
        var diseno = Diseno;

        mapa.Poligonos.Clear();
        mapa.Trazos.Clear();
        mapa.Circulos.Clear();

        mapa.Poligonos.Add(new CapaPoligono { Vertices = evaluacion.Poligono, Color = "#FFFFFF", Opacidad = 0.08, Grosor = 2, ZIndex = 1 });

        if (verHuellas)
        {
            foreach (var z in zonas)
            {
                mapa.Circulos.Add(new CapaCirculo { Centro = z.Centro, RadioM = z.RadioM, Color = Zonas[TipoDe(z)].Color, Opacidad = 0.12, Borde = false, MinimoPx = 0 });
            }
        }

        if (verObjetos)
        {
            foreach (var o in objetos.Where(o => o.Forma == "POLIGONO" && Objetos.ContainsKey(o.Tipo)))
            {
                mapa.Poligonos.Add(new CapaPoligono
                {
                    Vertices = o.Puntos,
                    Color = Objetos[o.Tipo].Color,
                    Opacidad = EsIa(o) ? 0.3 : 0.5,
                    Grosor = EsIa(o) ? 0.5 : o.ConfirmadoIa ? 3 : 1.5,
                    ZIndex = EsIa(o) ? 3 : 4,
                });
            }
            foreach (var tipo in OrdenObjetos)
            {
                var lineas = objetos.Where(o => o.Forma == "LINEA" && o.Tipo == tipo).Select(o => o.Puntos).ToList();
                if (lineas.Count > 0)
                {
                    mapa.Trazos.Add(new CapaLinea { Lineas = lineas, Color = Objetos[tipo].Color, Grosor = tipo == "VIA" ? 5 : 3, Opacidad = 0.85 });
                }
            }
            foreach (var o in objetos.Where(o => o.Forma == "PUNTO" && o.Puntos.Count > 0 && Objetos.ContainsKey(o.Tipo)))
            {
                mapa.Circulos.Add(new CapaCirculo { Centro = o.Puntos[0], RadioM = Math.Max(3, o.AnchoM / 2), Color = Objetos[o.Tipo].Color, Opacidad = 0.7, Borde = false, MinimoPx = 2 });
            }
        }

        if (diseno != null && diseno.Surcos.Count > 0)
        {
            mapa.Trazos.Add(new CapaLinea { Lineas = diseno.Surcos, Color = ColorSurcos, Grosor = 1 });
        }

        foreach (var z in zonas)
        {
            mapa.Circulos.Add(new CapaCirculo { Centro = z.Centro, RadioM = RadioPuntoM, Color = Zonas[TipoDe(z)].Color, Opacidad = 0.95, Borde = false, MinimoPx = 4 });
        }

        mapa.Refrescar();
    }

    private static Control ItemLeyenda(Control muestra, string texto)
    {
        muestra.VerticalAlignment = VerticalAlignment.Center;
        return UiDron.Fila(6, muestra, UiDron.T(texto, 11, UiDron.Muted, envolver: false));
    }

    private static Border Muestra(string color, double ancho, double alto, double radio) => new()
    {
        Width = ancho,
        Height = alto,
        CornerRadius = new CornerRadius(radio),
        Background = UiDron.C(color),
    };

    private void ActualizarLeyenda()
    {
        if (leyenda == null) return;
        var zonas = ZonasMapa();
        var objetos = ObjetosMapa();
        leyenda.Children.Clear();

        leyenda.Children.Add(ItemLeyenda(Muestra(ColorSurcos, 12, 2, 0), "Surcos"));
        foreach (var t in OrdenZonas.Where(t => zonas.Any(z => TipoDe(z) == t)))
        {
            leyenda.Children.Add(ItemLeyenda(Muestra(Zonas[t].Color, 10, 10, 5), Zonas[t].Texto));
        }
        if (verObjetos)
        {
            foreach (var t in OrdenObjetos.Where(t => objetos.Any(o => o.Tipo == t)))
            {
                leyenda.Children.Add(ItemLeyenda(Muestra(Objetos[t].Color, 10, 10, 2), Objetos[t].Texto));
            }
        }
        if (objetos.Count > 0)
        {
            leyenda.Children.Add(Casilla("Casas, vías, agua y bosque", verObjetos, v =>
            {
                verObjetos = v;
                ActualizarMapa();
                ActualizarLeyenda();
            }));
        }
        if (zonas.Count > 0)
        {
            leyenda.Children.Add(Casilla("Ver área que cubre cada foto", verHuellas, v =>
            {
                verHuellas = v;
                ActualizarMapa();
            }));
        }
    }

    private static CheckBox Casilla(string texto, bool marcada, Action<bool> cambiar)
    {
        var casilla = new CheckBox
        {
            Content = UiDron.T(texto, 11, UiDron.Muted, envolver: false),
            IsChecked = marcada,
            MinHeight = 0,
            Padding = new Thickness(4, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        casilla.Click += (_, _) => cambiar(casilla.IsChecked == true);
        return casilla;
    }

    private static string Fmt(double n, int decimales = 1) =>
        n.ToString(decimales > 0 ? "#,##0." + new string('#', decimales) : "#,##0", Es);

    private static string Ha(double m2) => $"{Fmt(m2 / 10000, 2)} ha";

    private static string Crudo(double n) => n.ToString("0.###", CultureInfo.InvariantCulture);

    private static string Crudo(double? n) => n.HasValue ? Crudo(n.Value) : "—";

    private static Control TituloTarjeta(string texto, string? icono = null, string colorIcono = UiDron.Primario, string colorTexto = UiDron.Texto)
    {
        var t = UiDron.T(texto, 14, colorTexto, FontWeight.SemiBold);
        if (icono == null) return t;
        var i = UiDron.I(icono, colorIcono, 14);
        i.VerticalAlignment = VerticalAlignment.Top;
        i.Margin = new Thickness(0, 2, 8, 0);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        grid.Children.Add(i);
        Grid.SetColumn(t, 1);
        grid.Children.Add(t);
        return grid;
    }

    private static Control DatoPerfil(string icono, string titulo, string valor, string? detalle, string? fuente)
    {
        var caja = new Border
        {
            Background = UiDron.C("#1A2D7A3E"),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8),
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 0, 12, 0),
            Child = UiDron.I(icono, UiDron.Primario, 16),
        };

        var textos = new StackPanel { Spacing = 1 };
        textos.Children.Add(UiDron.T(titulo, 11, UiDron.Muted));
        textos.Children.Add(UiDron.T(valor, 14, UiDron.Texto, FontWeight.SemiBold));
        if (!string.IsNullOrWhiteSpace(detalle)) textos.Children.Add(UiDron.T(detalle!, 12, UiDron.Muted));
        if (!string.IsNullOrWhiteSpace(fuente))
        {
            var f = UiDron.T($"Fuente: {fuente}", 10, "#CC5A6C5A");
            f.Margin = new Thickness(0, 2, 0, 0);
            textos.Children.Add(f);
        }

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        grid.Children.Add(caja);
        Grid.SetColumn(textos, 1);
        grid.Children.Add(textos);

        return new Border
        {
            Padding = new Thickness(0, 10),
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Child = grid,
        };
    }

    private static Control TarjetaPerfil(EvalPerfilDto p)
    {
        var panel = new StackPanel();
        panel.Children.Add(TituloTarjeta("Perfil del terreno"));
        var area = UiDron.T($"Área medida: {Ha(p.AreaM2)}", 12, UiDron.Muted);
        area.Margin = new Thickness(0, 4, 0, 8);
        panel.Children.Add(area);

        var datos = new List<Control>();
        var t = p.Topografia;
        datos.Add(DatoPerfil(
            Ico.Montana,
            "Altitud y pendiente",
            t != null ? $"{Fmt(t.AltitudPromedioM, 0)} m s.n.m. · {Fmt(t.PendientePct)} % de pendiente" : "Sin dato",
            t != null ? $"Entre {Fmt(t.AltitudMinM, 0)} y {Fmt(t.AltitudMaxM, 0)} m" : null,
            t?.Fuente));

        var c = p.Clima;
        datos.Add(DatoPerfil(
            "CloudRain",
            "Clima",
            c != null ? $"{Fmt(c.TemperaturaMediaC)} °C promedio · {Fmt(c.PrecipitacionAnualMm, 0)} mm/año" : "Sin dato",
            c != null ? $"Mínimas de {Fmt(c.TemperaturaMinMediaC)} °C, máximas de {Fmt(c.TemperaturaMaxMediaC)} °C" : null,
            c?.Fuente));

        var s = p.Suelo;
        datos.Add(DatoPerfil(
            "Layers",
            "Suelo",
            s != null ? $"pH {Crudo(s.Ph)} · {(s.Textura != null ? ReemplazarPrimero(s.Textura).ToLowerInvariant() : "textura sin dato")}" : "Sin dato",
            s != null ? $"Arcilla {Crudo(s.ArcillaPct)} % · Arena {Crudo(s.ArenaPct)} % · Carbono orgánico {Crudo(s.CarbonoOrganicoGKg)} g/kg" : null,
            s?.Fuente));

        var co = p.Cobertura;
        string? detalleCobertura = null;
        if (co != null)
        {
            var partes = new List<string>
            {
                string.Join(" · ", co.Porcentajes
                    .Where(x => x.Value >= 0.5)
                    .OrderByDescending(x => x.Value)
                    .Select(x => $"{ReemplazarPrimero(x.Key).ToLowerInvariant()} {Fmt(x.Value, 0)} %")),
                (co.AreaVerificadaPct ?? 100) < 100 ? $"sin verificar {Crudo(100 - (co.AreaVerificadaPct ?? 100))} %" : string.Empty,
            };
            detalleCobertura = string.Join(" · ", partes.Where(x => x.Length > 0));
        }
        datos.Add(DatoPerfil(
            Ico.Brote,
            "Qué hay sobre el terreno",
            co != null ? $"{Crudo(co.PorcentajeSembrable)} % sembrable" : "Sin verificar",
            detalleCobertura,
            co != null ? (FuenteCobertura.TryGetValue(co.Fuente, out var fc) ? fc : co.Referencia ?? "imagen satelital") : null));

        var existentes = co?.CultivosExistentes ?? new List<EvalCultivoExistenteDto>();
        if (existentes.Count > 0)
        {
            datos.Add(DatoPerfil(
                Ico.Hoja,
                "Lo que ya está sembrado",
                string.Join(", ", existentes.Select(x => x.Nombre)),
                string.Join(" · ", existentes.Select(x => $"{x.Nombre}: {x.Capturas} {(x.Capturas == 1 ? "foto" : "fotos")}")),
                "lo que la IA reconoció en las fotos del dron"));
        }

        if (datos.Count > 0 && datos[^1] is Border ultimo) ultimo.BorderThickness = new Thickness(0);
        foreach (var d in datos) panel.Children.Add(d);

        if (p.FuentesFallidas.Count > 0)
        {
            var fallidas = UiDron.T($"No se pudo obtener: {string.Join(", ", p.FuentesFallidas)}", 12, Naranja);
            fallidas.Margin = new Thickness(0, 8, 0, 0);
            panel.Children.Add(fallidas);
        }

        return UiDron.Card(panel);
    }

    private static string ReemplazarPrimero(string texto)
    {
        var i = texto.IndexOf('_');
        return i < 0 ? texto : texto[..i] + " " + texto[(i + 1)..];
    }

    private Control TarjetaCultivos()
    {
        listaCultivos = new StackPanel { Spacing = 8, Margin = new Thickness(0, 0, 4, 0) };
        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(TituloTarjeta("Cultivos según aptitud"));
        panel.Children.Add(new ScrollViewer { MaxHeight = 520, Content = listaCultivos });
        return UiDron.Card(panel);
    }

    private void ActualizarCultivos()
    {
        if (listaCultivos == null) return;
        listaCultivos.Children.Clear();
        var codigo = Codigo;
        foreach (var c in evaluacion?.Ranking ?? new List<EvalAptitudDto>())
        {
            listaCultivos.Children.Add(FilaCultivo(c, c.Codigo == codigo));
        }
    }

    private Control FilaCultivo(EvalAptitudDto c, bool activo)
    {
        var clase = Clases.TryGetValue(c.Clase, out var x) ? x : Clases["SIN_DATOS"];

        var arriba = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto") };
        var nombreCultivo = UiDron.T(c.Nombre, 14, UiDron.Texto, FontWeight.SemiBold);
        nombreCultivo.VerticalAlignment = VerticalAlignment.Center;
        arriba.Children.Add(nombreCultivo);
        var insignia = UiDron.Badge(clase.Texto, clase.Fondo, clase.Color);
        insignia.Margin = new Thickness(8, 0);
        Grid.SetColumn(insignia, 1);
        arriba.Children.Add(insignia);
        var puntaje = UiDron.T(Crudo(c.Puntaje), 14, UiDron.Texto, FontWeight.Bold, false);
        puntaje.Width = 32;
        puntaje.TextAlignment = TextAlignment.Right;
        puntaje.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(puntaje, 2);
        arriba.Children.Add(puntaje);

        var panel = new StackPanel();
        panel.Children.Add(arriba);
        var barra = UiDron.BarraSimple(c.Puntaje, clase.Barra, 6);
        barra.Margin = new Thickness(0, 8, 0, 0);
        panel.Children.Add(barra);
        if (c.Limitantes.Count > 0)
        {
            var limitantes = new StackPanel { Spacing = 2, Margin = new Thickness(0, 8, 0, 0) };
            foreach (var l in c.Limitantes.Take(2)) limitantes.Children.Add(UiDron.T($"• {l}", 11, UiDron.Muted));
            panel.Children.Add(limitantes);
        }

        var fila = new Border
        {
            Padding = new Thickness(12),
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            BorderBrush = UiDron.C(activo ? UiDron.Primario : UiDron.Borde),
            Background = UiDron.C(activo ? "#0D2D7A3E" : "#00FFFFFF"),
            Cursor = new Cursor(StandardCursorType.Hand),
            Child = panel,
        };
        if (!activo)
        {
            fila.PointerEntered += (_, _) => fila.Background = UiDron.C("#80E8F0E6");
            fila.PointerExited += (_, _) => fila.Background = UiDron.C("#00FFFFFF");
        }
        fila.PointerReleased += (_, e) =>
        {
            if (e.InitialPressMouseButton == MouseButton.Left) Elegir(c.Codigo);
        };
        return fila;
    }

    private Control TarjetaDiseno()
    {
        panelDiseno = new StackPanel();
        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(TituloTarjeta("Diseño de siembra"));
        panel.Children.Add(panelDiseno);
        return UiDron.Card(panel);
    }

    private static Control DatoDiseno(string etiqueta, string valor)
    {
        var panel = new StackPanel { Spacing = 1 };
        panel.Children.Add(UiDron.T(etiqueta, 11, UiDron.Muted));
        panel.Children.Add(UiDron.T(valor, 14, UiDron.Texto, FontWeight.SemiBold));
        return panel;
    }

    private void ActualizarDiseno()
    {
        if (panelDiseno == null) return;
        panelDiseno.Children.Clear();
        var diseno = Diseno;
        var codigo = Codigo;

        if (diseno == null)
        {
            if (codigo != null && calculando.Contains(codigo)) panelDiseno.Children.Add(UiDron.T("Calculando diseño...", 14, UiDron.Muted));
            return;
        }

        var datos = new List<Control>
        {
            DatoDiseno("Área efectiva", Ha(diseno.AreaEfectivaM2)),
            DatoDiseno("Plantas estimadas", Fmt(diseno.PlantasEstimadas, 0)),
            DatoDiseno("Surcos", Fmt(diseno.SurcosEstimados, 0)),
            DatoDiseno("Distancia de siembra", $"{Crudo(diseno.DistanciaSurcosM)} × {Crudo(diseno.DistanciaPlantasM)} m"),
            DatoDiseno("Densidad", $"{Fmt(diseno.DensidadPlantasHa, 0)} plantas/ha"),
            DatoDiseno("Caminos y calles", $"{Crudo(diseno.PorcentajeCaminos)} %"),
        };
        if ((diseno.PorcentajeYaSembrado ?? 0) > 0) datos.Add(DatoDiseno("Ya sembrado", $"{Crudo(diseno.PorcentajeYaSembrado)} %"));

        var rejilla = UiDron.Rejilla(3, 12, datos);
        rejilla.Margin = new Thickness(0, 0, 0, 16);
        panelDiseno.Children.Add(rejilla);

        var titulo = UiDron.T("Recomendaciones", 12, UiDron.Texto, FontWeight.SemiBold);
        titulo.Margin = new Thickness(0, 0, 0, 4);
        panelDiseno.Children.Add(titulo);
        var lista = new StackPanel { Spacing = 4 };
        foreach (var r in diseno.Recomendaciones) lista.Children.Add(UiDron.T($"• {r}", 12, UiDron.Muted));
        panelDiseno.Children.Add(lista);
    }

    private static Control? TarjetaObjetos(List<EvalObjetoDto> objetos, EvalPerfilDto perfil)
    {
        if (objetos.Count == 0) return null;
        var resumen = perfil.ResumenObjetos;
        var fuentes = FuentesObjeto
            .Select(f => (f.Clave, f.Texto, Cantidad: objetos.Count(o => FuenteDe(o) == f.Clave)))
            .Where(f => f.Cantidad > 0)
            .ToList();
        var confirmadas = objetos.Count(o => o.ConfirmadoIa);

        var panel = new StackPanel();
        panel.Children.Add(TituloTarjeta("Donde no se puede sembrar: casas, vías, agua y bosque", "House", "#DC2626"));

        var descripcion = UiDron.T(
            $"Detectado con {string.Join(", ", fuentes.Select(f => f.Texto))}"
            + (resumen != null ? $": ocupan el {Crudo(resumen.PorcentajeOcupado)} % del terreno" : string.Empty)
            + ". El diseño de siembra no pasa por estas zonas.",
            12, UiDron.Muted);
        descripcion.Margin = new Thickness(0, 4, 0, 12);
        panel.Children.Add(descripcion);

        var insignias = new WrapPanel { ItemSpacing = 8, LineSpacing = 8, Margin = new Thickness(0, 0, 0, 12) };
        foreach (var f in fuentes)
        {
            var esIa = f.Clave.StartsWith("IA");
            var unidad = esIa ? (f.Cantidad == 1 ? "zona" : "zonas") : (f.Cantidad == 1 ? "objeto" : "objetos");
            insignias.Children.Add(esIa
                ? UiDron.Badge($"{f.Texto}: {f.Cantidad} {unidad}", "#DBEAFE", "#1D4ED8")
                : UiDron.Badge($"{f.Texto}: {f.Cantidad} {unidad}", UiDron.MutedFondo, UiDron.Muted));
        }
        if (confirmadas > 0)
        {
            insignias.Children.Add(UiDron.Badge($"{confirmadas} {(confirmadas == 1 ? "casa confirmada" : "casas confirmadas")} por la IA", "#D1FAE5", "#047857"));
        }
        panel.Children.Add(insignias);

        var cajas = new List<Control>();
        foreach (var tipo in OrdenObjetos)
        {
            var delTipo = objetos.Where(o => o.Tipo == tipo).ToList();
            if (delTipo.Count == 0) continue;
            var nombres = delTipo.Select(o => o.Nombre).Where(n => !string.IsNullOrWhiteSpace(n)).Distinct().Take(3).ToList();

            var caja = new StackPanel { Spacing = 1 };
            caja.Children.Add(UiDron.Fila(6, Muestra(Objetos[tipo].Color, 10, 10, 5), UiDron.T(Objetos[tipo].Plural, 12, UiDron.Texto, FontWeight.SemiBold)));
            caja.Children.Add(UiDron.T(delTipo.Count(o => !EsIa(o)).ToString(CultureInfo.InvariantCulture), 18, UiDron.Texto, FontWeight.Bold));
            if (delTipo.Any(EsIa)) caja.Children.Add(UiDron.T($"+ {delTipo.Count(EsIa)} zonas vistas por la IA", 11, UiDron.Muted));
            if (resumen != null && resumen.Porcentajes.TryGetValue(tipo, out var pct)) caja.Children.Add(UiDron.T($"{Crudo(pct)} % del terreno", 11, UiDron.Muted));
            if (nombres.Count > 0)
            {
                var n = UiDron.T(string.Join(", ", nombres), 11, UiDron.Muted, envolver: false);
                n.TextTrimming = TextTrimming.CharacterEllipsis;
                caja.Children.Add(n);
            }

            cajas.Add(new Border
            {
                BorderBrush = UiDron.C(UiDron.Borde),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12),
                Child = caja,
            });
        }
        panel.Children.Add(UiDron.Rejilla(5, 12, cajas));

        return UiDron.Card(panel);
    }

    private void ActualizarZonas()
    {
        if (indiceZonas < 0) return;
        if (tarjetaZonas != null) raiz.Children.Remove(tarjetaZonas);
        tarjetaZonas = TarjetaZonas(ZonasMapa());
        if (tarjetaZonas != null) raiz.Children.Insert(Math.Min(indiceZonas, raiz.Children.Count), tarjetaZonas);
    }

    private static Control? TarjetaZonas(List<EvalZonaDto> zonas)
    {
        var grupos = OrdenZonas.Where(t => t != "LIBRE")
            .Select(t => (Tipo: t, Zonas: zonas.Where(z => TipoDe(z) == t).ToList()))
            .Where(g => g.Zonas.Count > 0)
            .ToList();
        var libres = zonas.Count(z => TipoDe(z) == "LIBRE");
        if (grupos.Count == 0 && libres == 0) return null;

        var panel = new StackPanel();
        panel.Children.Add(TituloTarjeta("Qué hay en cada parte del terreno", "Ban", "#DC2626"));

        var texto = "Cada punto del mapa es el lugar donde el dron tomó una foto. Los surcos del diseño no pasan por las zonas rojas, azules ni verde oscuro.";
        if (libres > 0) texto += $" {libres} {(libres == 1 ? "foto muestra" : "fotos muestran")} terreno libre para sembrar.";
        var descripcion = UiDron.T(texto, 12, UiDron.Muted);
        descripcion.Margin = new Thickness(0, 4, 0, 12);
        panel.Children.Add(descripcion);

        var cajas = new List<Control>();
        foreach (var g in grupos)
        {
            var caja = new StackPanel { Spacing = 4 };
            var encabezado = UiDron.Fila(6, Muestra(Zonas[g.Tipo].Color, 10, 10, 5), UiDron.T($"{Zonas[g.Tipo].Texto} ({g.Zonas.Count})", 12, UiDron.Texto, FontWeight.SemiBold));
            encabezado.Margin = new Thickness(0, 0, 0, 4);
            caja.Children.Add(encabezado);
            foreach (var z in g.Zonas) caja.Children.Add(UiDron.T($"• {z.Motivo}", 11, UiDron.Muted));

            cajas.Add(new Border
            {
                BorderBrush = UiDron.C(UiDron.Borde),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12),
                Child = caja,
            });
        }
        if (cajas.Count > 0) panel.Children.Add(UiDron.Rejilla(3, 12, cajas));

        return UiDron.Card(panel);
    }

    private static Control TarjetaAdvertencias(List<string> advertencias)
    {
        var panel = new StackPanel();
        var titulo = TituloTarjeta("Advertencias", Ico.Alerta, Naranja, Naranja);
        titulo.Margin = new Thickness(0, 0, 0, 8);
        panel.Children.Add(titulo);
        var lista = new StackPanel { Spacing = 4 };
        foreach (var a in advertencias) lista.Children.Add(UiDron.T($"• {a}", 12, Naranja));
        panel.Children.Add(lista);

        var tarjeta = UiDron.Card(panel);
        tarjeta.Background = UiDron.C("#FFF3E0");
        tarjeta.BorderBrush = UiDron.C("#4DF16C07");
        return tarjeta;
    }
}
