using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Comun;
using AgroSoft.Escritorio.Vistas.Novedades;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace AgroSoft.Escritorio.Vistas.Drones;

public partial class DetalleVueloView : UserControl
{
    private readonly Action<Control> navegar;
    private readonly int vueloId;
    private readonly bool puedeCargar;
    private readonly bool puedeAnalizar;
    private readonly bool puedeGestionar;
    private readonly DispatcherTimer temporizador = new() { Interval = TimeSpan.FromSeconds(3) };
    private readonly CargaImagenes carga;
    private readonly Border tarjetaCarga;
    private Vuelo? vuelo;
    private List<Captura> capturas = new();
    private List<Analisis> analisis = new();
    private List<Dron> drones = new();
    private string? lote;
    private string? sublote;
    private string? cultivo;
    private string pestana;
    private string filtro = "todas";
    private string? error;
    private bool cargando = true;
    private bool cargandoCapturas = true;
    private bool refrescando;
    private bool visible = true;

    public DetalleVueloView() : this(_ => { }, 0)
    {
    }

    public DetalleVueloView(Action<Control> navegar, int vueloId, string pestana = "imagenes")
    {
        InitializeComponent();
        this.navegar = navegar;
        this.vueloId = vueloId;
        this.pestana = pestana == "analisis" ? "analisis" : "imagenes";
        var usuario = SesionActual.Usuario;
        puedeCargar = usuario?.Puede(Permisos.CargarImagenes) == true;
        puedeAnalizar = usuario?.Puede(Permisos.SolicitarAnalisis) == true;
        puedeGestionar = usuario?.Puede(Permisos.GestionarVuelos) == true;

        carga = new CargaImagenes(vueloId, resultado => _ = RefrescarTodoAsync());
        var contenidoCarga = new StackPanel { Spacing = 12 };
        contenidoCarga.Children.Add(UiDron.T("Subir imágenes", 15, UiDron.Texto, FontWeight.SemiBold));
        contenidoCarga.Children.Add(carga);
        tarjetaCarga = UiDron.Card(contenidoCarga);

        temporizador.Tick += async (_, _) => await RefrescarAsync();
        DetachedFromVisualTree += (_, _) =>
        {
            visible = false;
            temporizador.Stop();
        };

        Pintar();
        _ = CargarAsync();
    }

    private static bool EnCurso(Analisis a) => a.Estado is "PENDIENTE" or "PROCESANDO";

    private Analisis? AnalisisEnCurso => analisis.OrderByDescending(a => a.Id).FirstOrDefault(EnCurso);
    private Analisis? UltimoCompletado => analisis.OrderByDescending(a => a.Id).FirstOrDefault(a => a.Estado == "COMPLETADO");
    private int Completas => capturas.Count(c => c.Completa);
    private bool Analizando => vuelo?.Estado == "ANALIZANDO" || AnalisisEnCurso != null;

    private async Task CargarAsync()
    {
        cargando = true;
        Pintar();
        var r = await AnalisisService.ObtenerVueloAsync(vueloId);
        if (!visible) return;
        if (!r.Ok || r.Dato == null)
        {
            error = string.IsNullOrWhiteSpace(r.Mensaje) ? "El vuelo no existe o no tienes acceso a él." : r.Mensaje;
            cargando = false;
            Pintar();
            return;
        }
        vuelo = r.Dato;

        var rDrones = await DronesService.ListarDronesAsync();
        var rLotes = await DronesService.ListarLotesAsync();
        drones = rDrones.Dato ?? new List<Dron>();
        lote = rLotes.Dato?.FirstOrDefault(l => l.Id == vuelo.LoteId)?.Nombre;
        if (vuelo.SubLoteId is int s)
        {
            var rSub = await DronesService.ListarSublotesAsync(vuelo.LoteId);
            sublote = rSub.Dato?.FirstOrDefault(x => x.Id == s)?.Nombre;
        }
        if (vuelo.CultivoId is int c)
        {
            var rCult = await DronesService.ListarCultivosAsync(vuelo.LoteId);
            cultivo = rCult.Dato?.FirstOrDefault(x => x.Id == c)?.NombreCultivo;
        }
        var rAnalisis = await AnalisisService.AnalisisDelVueloAsync(vueloId);
        analisis = rAnalisis.Dato ?? new List<Analisis>();
        cargando = false;
        Pintar();
        await CargarCapturasAsync();
    }

    private async Task CargarCapturasAsync()
    {
        var r = await AnalisisService.CapturasAsync(vueloId);
        if (!visible) return;
        capturas = r.Dato ?? new List<Captura>();
        cargandoCapturas = false;
        Pintar();
    }

    private async Task RefrescarAsync()
    {
        if (refrescando || !visible) return;
        refrescando = true;
        var r = await AnalisisService.ObtenerVueloAsync(vueloId);
        var rAnalisis = await AnalisisService.AnalisisDelVueloAsync(vueloId);
        if (r.Ok && r.Dato != null) vuelo = r.Dato;
        if (rAnalisis.Ok && rAnalisis.Dato != null) analisis = rAnalisis.Dato;
        refrescando = false;
        if (visible) Pintar();
    }

    private async Task RefrescarTodoAsync()
    {
        await RefrescarAsync();
        await CargarCapturasAsync();
    }

    private void Pintar()
    {
        Raiz.Children.Clear();
        if (cargando)
        {
            Raiz.Children.Add(UiDron.Esqueleto(40, 256));
            Raiz.Children.Add(UiDron.Esqueleto(128));
            Raiz.Children.Add(UiDron.Esqueleto(256));
            return;
        }
        if (vuelo == null)
        {
            Raiz.Children.Add(UiDron.Vacio(Ico.Avion, "No se pudo abrir el vuelo", error ?? "El vuelo no existe o no tienes acceso a él.",
                UiDron.Btn("Volver a vuelos", "primary", clic: () => navegar(new VuelosView(navegar)))));
            return;
        }

        var completado = UltimoCompletado;
        var analizando = Analizando;
        var motivoNoAnalizar = Completas == 0
            ? "Necesitas al menos una captura con las 5 bandas para analizar."
            : analizando ? "Ya hay un análisis en curso." : null;
        var dron = drones.FirstOrDefault(d => d.Id == vuelo.DronId);

        var acciones = new List<Control>();
        if (completado != null) acciones.Add(UiDron.Btn("Ver resultados", "outline", Ico.Barras, clic: () => VerResultados(completado.Id)));
        if (puedeAnalizar)
        {
            var analizar = UiDron.Btn(completado != null ? "Analizar de nuevo" : "Analizar", "primary", Ico.Play, clic: () => _ = AnalizarAsync());
            analizar.IsEnabled = motivoNoAnalizar == null;
            if (motivoNoAnalizar != null) ToolTip.SetTip(analizar, motivoNoAnalizar);
            acciones.Add(analizar);
        }
        if (puedeGestionar)
        {
            var eliminar = UiDron.Btn(string.Empty, "rojo", Ico.Basura, clic: () => _ = EliminarAsync());
            eliminar.IsEnabled = !analizando;
            acciones.Add(eliminar);
        }
        Raiz.Children.Add(UiDron.Cabecera(vuelo.Nombre, $"{dron?.Nombre ?? $"Dron #{vuelo.DronId}"} · {FormatoDron.FechaCorta(vuelo.FechaVuelo)}",
            () => navegar(new VuelosView(navegar)), acciones.ToArray()));

        Raiz.Children.Add(TarjetaInfo(dron, completado != null, analizando));

        if (!puedeAnalizar && puedeCargar && completado == null)
        {
            Raiz.Children.Add(UiDron.Aviso(
                Completas > 0
                    ? "Las imágenes ya están cargadas. Tu instructor iniciará el análisis y aquí verás los resultados."
                    : "Sube las imágenes del vuelo. Cuando estén completas, tu instructor iniciará el análisis.",
                "info",
                UiDron.Btn("Reportar novedad", "outline", Ico.Alerta, true,
                    () => navegar(new MisNovedadesView())),
                Ico.Info));
        }

        if (completado?.Resumen is { } resumen) Raiz.Children.Add(TarjetaResumen(completado, resumen));

        Raiz.Children.Add(UiDron.Pestanas(new[] { "Imágenes", "Análisis" }, pestana == "analisis" ? "Análisis" : "Imágenes", t =>
        {
            pestana = t == "Análisis" ? "analisis" : "imagenes";
            Pintar();
        }));

        if (pestana == "imagenes") PintarImagenes(analizando);
        else PintarAnalisis(motivoNoAnalizar);

        var debePreguntar = vuelo.Estado == "ANALIZANDO" || analisis.Any(EnCurso);
        if (debePreguntar && !temporizador.IsEnabled) temporizador.Start();
        if (!debePreguntar && temporizador.IsEnabled) temporizador.Stop();
    }

    private Control TarjetaInfo(Dron? dron, bool hayCompletado, bool analizando)
    {
        var panel = new StackPanel { Spacing = 12 };
        var datos = new WrapPanel { ItemSpacing = 20, LineSpacing = 8 };
        datos.Children.Add(UiDron.BadgeEstadoVuelo(vuelo!.Estado));
        datos.Children.Add(UiDron.IconoTexto(Ico.Calendario, FormatoDron.FechaCorta(vuelo.FechaVuelo), UiDron.Muted, 14));
        datos.Children.Add(UiDron.IconoTexto(Ico.Pin, (lote ?? $"Lote #{vuelo.LoteId}") + (sublote != null ? $" · {sublote}" : string.Empty), UiDron.Muted, 14));
        if (cultivo != null) datos.Children.Add(UiDron.IconoTexto(Ico.Brote, cultivo, UiDron.Muted, 14));
        if (vuelo.AlturaVueloM is double altura) datos.Children.Add(UiDron.IconoTexto(Ico.Montana, $"{altura:0.#} m", UiDron.Muted, 14));
        datos.Children.Add(UiDron.IconoTexto(Ico.Imagenes, $"{vuelo.TotalCapturas} capturas · {Completas} completas", UiDron.Muted, 14));
        if (dron != null)
        {
            datos.Children.Add(dron.TipoCamara == "MULTIESPECTRAL"
                ? UiDron.Badge("Multiespectral", "#569058", "#FFFFFF")
                : UiDron.Badge("RGB", "#DBEAFE", "#1D4ED8"));
        }
        panel.Children.Add(datos);

        if (!string.IsNullOrWhiteSpace(vuelo.Observaciones))
        {
            panel.Children.Add(new Border
            {
                BorderBrush = UiDron.C(UiDron.Borde),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(0, 12, 0, 0),
                Child = UiDron.T(vuelo.Observaciones, 14, UiDron.Muted),
            });
        }

        var pasos = new (string Titulo, bool Hecho, bool Activo)[]
        {
            ("Vuelo registrado", true, false),
            ("Imágenes cargadas", vuelo.TotalCapturas > 0, false),
            ("Análisis", hayCompletado, analizando),
            ("Resultados", hayCompletado, false),
        };
        var columnas = string.Join(",", Enumerable.Range(0, pasos.Length * 2 - 1).Select(i => i % 2 == 0 ? "Auto" : "*"));
        var linea = new Grid { ColumnDefinitions = new ColumnDefinitions(columnas) };
        for (var i = 0; i < pasos.Length; i++)
        {
            var (titulo, hecho, activo) = pasos[i];
            var (fondo, color) = hecho ? (UiDron.Primario, "#FFFFFF") : activo ? ("#FEF3C7", "#B45309") : (UiDron.MutedFondo, UiDron.Muted);
            Control interior = hecho ? UiDron.I(Ico.Check, color, 16) : activo ? UiDron.I(Ico.Cargando, color, 16) : UiDron.T($"{i + 1}", 12, color, FontWeight.Bold);
            interior.HorizontalAlignment = HorizontalAlignment.Center;
            var paso = new StackPanel { Spacing = 4, MinWidth = 64 };
            paso.Children.Add(new Border
            {
                Width = 32,
                Height = 32,
                CornerRadius = new CornerRadius(16),
                Background = UiDron.C(fondo),
                HorizontalAlignment = HorizontalAlignment.Center,
                Child = interior,
            });
            var etiqueta = UiDron.T(titulo, 11, UiDron.Muted);
            etiqueta.TextAlignment = TextAlignment.Center;
            etiqueta.HorizontalAlignment = HorizontalAlignment.Center;
            paso.Children.Add(etiqueta);
            Grid.SetColumn(paso, i * 2);
            linea.Children.Add(paso);
            if (i < pasos.Length - 1)
            {
                var siguiente = pasos[i + 1];
                var conector = new Border
                {
                    Height = 2,
                    Margin = new Thickness(4, 15, 4, 0),
                    VerticalAlignment = VerticalAlignment.Top,
                    Background = UiDron.C(siguiente.Hecho || siguiente.Activo ? UiDron.Primario : UiDron.Borde),
                };
                Grid.SetColumn(conector, i * 2 + 1);
                linea.Children.Add(conector);
            }
        }
        panel.Children.Add(new Border
        {
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(0, 16, 0, 0),
            Child = linea,
        });
        return UiDron.Card(panel);
    }

    private Control TarjetaResumen(Analisis completado, ResumenAnalisis resumen)
    {
        var saludable = resumen.DistribucionNdvi.TryGetValue("SALUDABLE", out var s) ? s : 0;
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        var pct = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
        var numero = UiDron.T($"{saludable:0}%", 30, FormatoDron.ColorSalud(saludable), FontWeight.Bold);
        numero.HorizontalAlignment = HorizontalAlignment.Center;
        pct.Children.Add(numero);
        var sub = UiDron.T("saludable", 12, UiDron.Muted);
        sub.HorizontalAlignment = HorizontalAlignment.Center;
        pct.Children.Add(sub);
        grid.Children.Add(pct);

        var centro = new StackPanel { Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        centro.Children.Add(UiDron.Barra(resumen.DistribucionNdvi, true));
        centro.Children.Add(UiDron.T($"NDVI promedio {(resumen.Ndvi != null ? UiDron.Num(resumen.Ndvi.Promedio) : "—")} · {resumen.CapturasCriticas} capturas críticas · analizado {UiDron.FechaHora(completado.FinalizadoEn)}", 12, UiDron.Muted));
        Grid.SetColumn(centro, 1);
        grid.Children.Add(centro);

        var ver = UiDron.Fila(6, UiDron.T("Ver resultados", 14, UiDron.Primario, FontWeight.SemiBold), UiDron.I("ArrowRight", UiDron.Primario, 16));
        ver.Margin = new Thickness(16, 0, 0, 0);
        ver.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(ver, 2);
        grid.Children.Add(ver);
        return UiDron.Card(grid, clic: () => VerResultados(completado.Id));
    }

    private void PintarImagenes(bool analizando)
    {
        if (puedeCargar)
        {
            carga.Bloquear(analizando, "El vuelo se está analizando. Espera a que termine para cargar más imágenes.");
            Raiz.Children.Add(tarjetaCarga);
        }

        var cabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        cabecera.Children.Add(UiDron.T($"Capturas ({capturas.Count})", 15, UiDron.Texto, FontWeight.SemiBold));
        var segmentos = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        foreach (var (clave, texto) in new[] { ("todas", "Todas"), ("completas", "Completas"), ("incompletas", "Incompletas") })
        {
            var boton = new Button { Content = texto };
            boton.Classes.Add("segmento");
            boton.Classes.Set("activo", filtro == clave);
            boton.Click += (_, _) =>
            {
                filtro = clave;
                Pintar();
            };
            segmentos.Children.Add(boton);
        }
        var selector = new Border { Background = UiDron.C(UiDron.MutedFondo), CornerRadius = new CornerRadius(8), Padding = new Thickness(4), Child = segmentos };
        Grid.SetColumn(selector, 1);
        cabecera.Children.Add(selector);
        Raiz.Children.Add(cabecera);

        if (cargandoCapturas)
        {
            Raiz.Children.Add(UiDron.Rejilla(5, 12, Enumerable.Range(0, 5).Select(_ => (Control)UiDron.Esqueleto(120))));
            return;
        }
        if (capturas.Count == 0)
        {
            Raiz.Children.Add(UiDron.Vacio(Ico.Imagenes, "Sin imágenes", puedeCargar ? "Sube las fotos que tomó el dron en este vuelo." : "Aún no se han cargado imágenes."));
            return;
        }

        var lista = capturas
            .Where(c => filtro == "todas" || (filtro == "completas" ? c.Completa : !c.Completa))
            .OrderBy(c => c.NumeroCaptura)
            .ToList();
        Raiz.Children.Add(UiDron.Rejilla(5, 12, lista.Select(TarjetaCaptura)));
    }

    private Control TarjetaCaptura(Captura captura)
    {
        var banda = captura.Archivos.ContainsKey("RGB") ? "RGB" : "G";
        var panel = new StackPanel();
        panel.Children.Add(UiDron.Imagen($"mini-{vueloId}-{captura.Id}-{banda}",
            () => AnalisisService.MiniaturaAsync(vueloId, captura.Id, banda), 112));
        var textos = new StackPanel { Margin = new Thickness(8) };
        textos.Children.Add(UiDron.T($"Captura {captura.NumeroCaptura}", 12, UiDron.Texto, FontWeight.SemiBold));
        if (captura.Completa)
        {
            textos.Children.Add(UiDron.Fila(4, UiDron.T("5 bandas", 11, "#047857"), UiDron.I(Ico.Check, "#047857", 12)));
        }
        else
        {
            var faltan = UiDron.T($"Faltan: {string.Join(", ", captura.BandasFaltantes)}", 11, "#B45309", envolver: false);
            ToolTip.SetTip(faltan, $"Faltan: {string.Join(", ", captura.BandasFaltantes)}");
            textos.Children.Add(faltan);
        }
        panel.Children.Add(textos);
        var tarjeta = UiDron.Card(panel, new Thickness(0), () => _ = AbrirVisorAsync(captura));
        tarjeta.ClipToBounds = true;
        return tarjeta;
    }

    private void PintarAnalisis(string? motivoNoAnalizar)
    {
        var enCurso = AnalisisEnCurso;
        if (enCurso != null)
        {
            var panel = new StackPanel { Spacing = 12 };
            var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
            var ico = UiDron.I(Ico.Cargando, "#D97706", 20);
            ico.Margin = new Thickness(0, 0, 12, 0);
            fila.Children.Add(ico);
            var textos = new StackPanel();
            textos.Children.Add(UiDron.T(enCurso.Estado == "PENDIENTE" ? "En cola…"
                : enCurso.Etapa == "INTERPRETACION_IA" ? "La IA está interpretando las capturas"
                : "Calculando índices de vegetación", 14, UiDron.Texto, FontWeight.SemiBold));
            textos.Children.Add(UiDron.T(enCurso.Etapa == "INTERPRETACION_IA"
                ? $"{enCurso.CapturasInterpretadas} de {enCurso.CapturasAInterpretar} capturas interpretadas"
                : $"{enCurso.CapturasProcesadas} de {enCurso.CapturasTotales} capturas procesadas", 12, UiDron.Muted));
            Grid.SetColumn(textos, 1);
            fila.Children.Add(textos);
            var pct = UiDron.T($"{enCurso.Progreso:0}%", 18, "#B45309", FontWeight.Bold);
            Grid.SetColumn(pct, 2);
            fila.Children.Add(pct);
            panel.Children.Add(fila);
            panel.Children.Add(UiDron.BarraSimple(enCurso.Progreso, "#F59E0B", 8));
            panel.Children.Add(UiDron.T("Puedes salir de esta pantalla; el análisis sigue en segundo plano.", 12, UiDron.Muted));
            var tarjeta = UiDron.Card(panel);
            tarjeta.Background = UiDron.C("#80FFFBEB");
            tarjeta.BorderBrush = UiDron.C("#FDE68A");
            Raiz.Children.Add(tarjeta);
        }

        if (analisis.Count == 0)
        {
            Raiz.Children.Add(UiDron.Vacio(Ico.Barras, "Este vuelo aún no se ha analizado",
                puedeAnalizar
                    ? motivoNoAnalizar ?? "Inicia el análisis para conocer la salud del cultivo."
                    : "Tu instructor iniciará el análisis cuando las imágenes estén completas.",
                puedeAnalizar && motivoNoAnalizar == null ? UiDron.Btn("Analizar", "primary", Ico.Play, clic: () => _ = AnalizarAsync()) : null));
            return;
        }

        foreach (var a in analisis.OrderByDescending(x => x.Id))
        {
            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            var izquierda = new StackPanel { Spacing = 2 };
            var titulo = new WrapPanel { ItemSpacing = 8 };
            titulo.Children.Add(UiDron.T($"Análisis #{a.Id}", 14, UiDron.Texto, FontWeight.SemiBold, false));
            if (a.Estado == "COMPLETADO") titulo.Children.Add(UiDron.Badge("Completado", "#D1FAE5", "#047857"));
            if (a.Estado == "ERROR") titulo.Children.Add(UiDron.Badge("Error", "#FEE2E2", "#B91C1C"));
            if (EnCurso(a)) titulo.Children.Add(UiDron.Badge($"{a.Progreso:0}%", "#FFF3E0", "#F16C07"));
            if (a.UsarIa) titulo.Children.Add(UiDron.Badge("IA", "#DBEAFE", "#1D4ED8", Ico.Bot));
            izquierda.Children.Add(titulo);
            var detalle = $"{UiDron.FechaHora(a.FinalizadoEn ?? a.IniciadoEn)} · {a.CapturasTotales} capturas";
            if (!string.IsNullOrWhiteSpace(a.Contexto)) detalle += $" · \"{a.Contexto}\"";
            izquierda.Children.Add(UiDron.T(detalle, 12, UiDron.Muted));
            if (a.Estado == "ERROR" && !string.IsNullOrWhiteSpace(a.MensajeError)) izquierda.Children.Add(UiDron.T(a.MensajeError, 12, "#DC2626"));
            grid.Children.Add(izquierda);

            if (a.Estado == "COMPLETADO" && a.Resumen != null)
            {
                var salud = a.Resumen.DistribucionNdvi.TryGetValue("SALUDABLE", out var v) ? v : (double?)null;
                var derecha = new StackPanel { Spacing = 4, Width = 256, Margin = new Thickness(16, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
                fila.Children.Add(UiDron.T("Saludable", 12, UiDron.Muted));
                var pct = UiDron.T(salud is double x ? $"{x:0}%" : "—", 12, FormatoDron.ColorSalud(salud), FontWeight.Bold);
                Grid.SetColumn(pct, 1);
                fila.Children.Add(pct);
                derecha.Children.Add(fila);
                derecha.Children.Add(UiDron.Barra(a.Resumen.DistribucionNdvi));
                Grid.SetColumn(derecha, 1);
                grid.Children.Add(derecha);
            }

            var id = a.Id;
            Raiz.Children.Add(a.Estado == "COMPLETADO" ? UiDron.Card(grid, clic: () => VerResultados(id)) : UiDron.Card(grid));
        }
    }

    private void VerResultados(int analisisId) => navegar(new AnalisisVueloView(navegar, vueloId, analisisId));

    private async Task AbrirVisorAsync(Captura captura)
    {
        if (TopLevel.GetTopLevel(this) is not Window ventana) return;
        await new VisorCapturaWindow(vueloId, captura).ShowDialog(ventana);
    }

    private async Task AnalizarAsync()
    {
        if (vuelo == null || TopLevel.GetTopLevel(this) is not Window ventana) return;
        var creado = await new AnalizarVueloWindow(vuelo.Id, Completas).ShowDialog<Analisis?>(ventana);
        if (creado == null) return;
        pestana = "analisis";
        await RefrescarAsync();
    }

    private async Task EliminarAsync()
    {
        if (vuelo == null || TopLevel.GetTopLevel(this) is not Window ventana) return;
        var eliminado = await new ConfirmarWindow("Eliminar vuelo",
            $"Se eliminará el vuelo {vuelo.Nombre} junto con sus imágenes y análisis. Esta acción no se puede deshacer.", "Eliminar",
            async () =>
            {
                var r = await DronesService.EliminarVueloAsync(vueloId);
                return r.Ok ? null : (string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo eliminar el vuelo" : r.Mensaje);
            }).ShowDialog<bool>(ventana);
        if (eliminado) navegar(new VuelosView(navegar));
    }
}
