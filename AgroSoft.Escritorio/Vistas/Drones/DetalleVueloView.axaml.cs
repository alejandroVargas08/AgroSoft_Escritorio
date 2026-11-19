using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace AgroSoft.Escritorio.Vistas.Drones;

public class FilaArchivo : INotifyPropertyChanged
{
    private string estado = "EN_COLA";
    private string motivo = string.Empty;

    public IStorageFile? Archivo { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public long Bytes { get; init; }
    public string Banda { get; init; } = string.Empty;
    public bool TieneBanda => Banda.Length > 0;
    public string Tamano => Bytes < 1024 * 1024 ? $"{Bytes / 1024.0:0} KB" : $"{Bytes / (1024.0 * 1024.0):0.0} MB";
    public string Detalle => motivo.Length > 0 ? $"{Tamano} · {motivo}" : Tamano;

    public string Estado
    {
        get => estado;
        set
        {
            estado = value;
            Avisar(nameof(EstadoTexto));
            Avisar(nameof(EstadoFondo));
            Avisar(nameof(EstadoColor));
        }
    }

    public string Motivo
    {
        get => motivo;
        set
        {
            motivo = value;
            Avisar(nameof(Detalle));
        }
    }

    public string EstadoTexto => estado switch
    {
        "SUBIENDO" => "Subiendo",
        "LISTO" => "Listo",
        "RECHAZADO" => "Rechazado",
        "ERROR" => "Error",
        "CANCELADO" => "Cancelado",
        _ => "En cola",
    };

    public IBrush EstadoFondo => FormatoDron.Color(estado switch
    {
        "SUBIENDO" => "#FEF3C7",
        "LISTO" => "#D1FAE5",
        "RECHAZADO" or "ERROR" => "#FEE2E2",
        _ => "#F3F4F6",
    });

    public IBrush EstadoColor => FormatoDron.Color(estado switch
    {
        "SUBIENDO" => "#B45309",
        "LISTO" => "#047857",
        "RECHAZADO" or "ERROR" => "#B91C1C",
        _ => "#6B7280",
    });

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Avisar([CallerMemberName] string? propiedad = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propiedad));
}

public class TarjetaCaptura : INotifyPropertyChanged
{
    private Bitmap? imagen;

    public Captura Captura { get; init; } = new();
    public string Numero => $"#{Captura.NumeroCaptura}";
    public IBrush Borde => FormatoDron.Color(Captura.Completa ? "#262D7A3E" : "#F87171");
    public string Detalle => Captura.Completa
        ? $"Captura {Captura.NumeroCaptura} completa"
        : $"Captura {Captura.NumeroCaptura} · faltan: {string.Join(", ", Captura.BandasFaltantes)}";

    public Bitmap? Imagen
    {
        get => imagen;
        set
        {
            imagen = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Imagen)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

public partial class DetalleVueloView : UserControl
{
    private const int MaxArchivosPorEnvio = 5;
    private const long MaxBytesPorEnvio = 100L * 1024 * 1024;
    private const long MaxBytesArchivo = 60L * 1024 * 1024;
    private const int MaxMiniaturas = 24;
    private static readonly Regex PatronBanda = new(@"_\d{4}_(D|G|R|RE|NIR|MS_G|MS_R|MS_RE|MS_NIR)\.(jpe?g|tiff?)$", RegexOptions.IgnoreCase);
    private static readonly Regex PatronExtension = new(@"\.(jpe?g|tiff?)$", RegexOptions.IgnoreCase);

    private readonly Action<Control> navegar;
    private readonly int vueloId;
    private readonly bool puedeCargar;
    private readonly bool puedeAnalizar;
    private readonly DispatcherTimer temporizador = new() { Interval = TimeSpan.FromSeconds(3) };
    private readonly ObservableCollection<FilaArchivo> archivos = new();
    private Vuelo? vuelo;
    private List<Analisis> analisis = new();
    private int? analisisListoId;
    private CancellationTokenSource? carga;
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
        puedeCargar = SesionActual.Usuario?.Puede(Permisos.CargarImagenes) == true;
        puedeAnalizar = SesionActual.Usuario?.Puede(Permisos.SolicitarAnalisis) == true;
        ListaArchivos.ItemsSource = archivos;

        temporizador.Tick += async (_, _) => await RefrescarAsync();
        DetachedFromVisualTree += (_, _) =>
        {
            visible = false;
            temporizador.Stop();
            carga?.Cancel();
        };

        MostrarPestana(pestana);
        _ = CargarAsync();
    }

    private async Task CargarAsync()
    {
        PanelError.IsVisible = false;
        var r = await AnalisisService.ObtenerVueloAsync(vueloId);
        if (!r.Ok || r.Dato == null)
        {
            LblTitulo.Text = "Vuelo";
            LblError.Text = $"No se pudo cargar el vuelo. {r.Mensaje}";
            PanelError.IsVisible = true;
            return;
        }
        vuelo = r.Dato;

        var drones = await DronesService.ListarDronesAsync();
        var lotes = await DronesService.ListarLotesAsync();
        var cultivos = await DronesService.ListarCultivosAsync(vuelo.LoteId);
        var rAnalisis = await AnalisisService.AnalisisDelVueloAsync(vueloId);
        analisis = rAnalisis.Dato ?? new List<Analisis>();

        var dron = drones.Dato?.FirstOrDefault(d => d.Id == vuelo.DronId)?.Nombre ?? "—";
        var lote = lotes.Dato?.FirstOrDefault(l => l.Id == vuelo.LoteId)?.Nombre ?? $"Lote #{vuelo.LoteId}";
        var cultivo = cultivos.Dato?.FirstOrDefault(c => c.Id == vuelo.CultivoId)?.NombreCultivo ?? "—";

        LblTitulo.Text = vuelo.Nombre;
        LblSubtitulo.Text = $"{dron} · {lote}";
        LblFecha.Text = FormatoDron.FechaCorta(vuelo.FechaVuelo);
        LblAltura.Text = vuelo.AlturaVueloM is double a ? $"{a:0.#} m" : "—";
        LblCultivo.Text = cultivo;
        Contenido.IsVisible = true;

        PintarEstado();
        PintarAnalisis();
        await CargarHistorialAsync(drones.Dato ?? new List<Dron>(), lotes.Dato ?? new List<LoteSimple>());
        await CargarCapturasAsync();
    }

    private async Task RefrescarAsync()
    {
        if (refrescando || !visible) return;
        refrescando = true;
        var r = await AnalisisService.ObtenerVueloAsync(vueloId);
        var rAnalisis = await AnalisisService.AnalisisDelVueloAsync(vueloId);
        if (r.Ok && r.Dato != null) vuelo = r.Dato;
        if (rAnalisis.Ok && rAnalisis.Dato != null) analisis = rAnalisis.Dato;
        if (visible)
        {
            PintarEstado();
            PintarAnalisis();
        }
        refrescando = false;
    }

    private void PintarEstado()
    {
        if (vuelo == null) return;
        var (texto, fondo, color) = FormatoDron.Estado(vuelo.Estado);
        LblEstado.Text = texto;
        LblEstado.Foreground = FormatoDron.Color(color);
        InsigniaEstado.Background = FormatoDron.Color(fondo);
        InsigniaEstado.IsVisible = true;
        LblCapturas.Text = vuelo.TotalCapturas.ToString();

        var analizando = vuelo.Estado == "ANALIZANDO";
        AvisoAnalizando.IsVisible = analizando;
        AvisoAnalizado.IsVisible = vuelo.Estado == "ANALIZADO" && puedeCargar;
        ZonaCarga.IsVisible = puedeCargar && !analizando && carga == null;
        BtnSubirMas.IsVisible = puedeCargar && !analizando;
        BtnAnalizar.IsVisible = puedeAnalizar && vuelo.TotalCapturas > 0 && !analizando;
        AvisoInstructor.IsVisible = !puedeAnalizar && vuelo.Estado is "REGISTRADO" or "CON_IMAGENES";

        PintarPasos(vuelo.Estado switch
        {
            "REGISTRADO" => 0,
            "CON_IMAGENES" => 1,
            "ANALIZADO" => 3,
            _ => 2,
        });

        var enCurso = analizando || analisis.Any(x => x.EnCurso);
        if (enCurso && !temporizador.IsEnabled) temporizador.Start();
        if (!enCurso && temporizador.IsEnabled) temporizador.Stop();
    }

    private void PintarPasos(int actual)
    {
        string[] pasos = { "Registrar", "Subir imágenes", "Analizar", "Resultados" };
        PanelPasos.Children.Clear();
        for (var i = 0; i < pasos.Length; i++)
        {
            var (fondo, color) = i == actual ? ("#2D7A3E", "#FFFFFF") : i < actual ? ("#569058", "#FFFFFF") : ("#E8F0E6", "#5A6C5A");
            PanelPasos.Children.Add(new Border
            {
                Background = FormatoDron.Color(fondo),
                CornerRadius = new Avalonia.CornerRadius(8),
                Padding = new Avalonia.Thickness(12, 6),
                Child = new TextBlock
                {
                    Text = (i < actual ? "✓  " : $"{i + 1}  ") + pasos[i],
                    FontSize = 13,
                    FontWeight = FontWeight.SemiBold,
                    Foreground = FormatoDron.Color(color),
                },
            });
            if (i < pasos.Length - 1)
            {
                PanelPasos.Children.Add(new Border
                {
                    Width = 24,
                    Height = 2,
                    Background = FormatoDron.Color("#262D7A3E"),
                    VerticalAlignment = VerticalAlignment.Center,
                });
            }
        }
    }

    private void PintarAnalisis()
    {
        AnalisisCurso.IsVisible = false;
        AnalisisListo.IsVisible = false;
        AnalisisError.IsVisible = false;
        AnalisisVacio.IsVisible = false;
        BtnReanalizar.IsVisible = puedeAnalizar;
        BtnReintentarAnalisis.IsVisible = puedeAnalizar;
        BtnAnalizarVacio.IsVisible = puedeAnalizar && vuelo?.TotalCapturas > 0;

        var enCurso = analisis.FirstOrDefault(a => a.EnCurso);
        if (enCurso != null)
        {
            AnalisisCurso.IsVisible = true;
            LblCursoTitulo.Text = enCurso.Estado == "PENDIENTE" ? "En cola…"
                : enCurso.Etapa == "INTERPRETACION_IA" ? "La IA está interpretando las capturas"
                : "Calculando índices de vegetación";
            LblCursoDetalle.Text = enCurso.Etapa == "INTERPRETACION_IA"
                ? $"{enCurso.CapturasInterpretadas} de {enCurso.CapturasAInterpretar} capturas interpretadas"
                : $"{enCurso.CapturasProcesadas} de {enCurso.CapturasTotales} capturas procesadas";
            LblCursoPct.Text = $"{enCurso.Progreso:0}%";
            BarraCurso.Value = enCurso.Progreso;
            return;
        }

        var ultimo = analisis.OrderByDescending(a => a.Id).FirstOrDefault();
        if (ultimo == null)
        {
            AnalisisVacio.IsVisible = true;
            return;
        }
        if (ultimo.Estado == "ERROR" || ultimo.Resumen == null)
        {
            LblAnalisisError.Text = ultimo.MensajeError ?? "El análisis no terminó correctamente.";
            AnalisisError.IsVisible = true;
            return;
        }

        var resumen = ultimo.Resumen;
        analisisListoId = ultimo.Id;
        var saludable = resumen.DistribucionNdvi.TryGetValue("SALUDABLE", out var s) ? s : (double?)null;
        LblSaludable.Text = saludable is double v ? $"{v:0}%" : "—";
        LblSaludable.Foreground = FormatoDron.Color(FormatoDron.ColorSalud(saludable));
        LblNdvi.Text = resumen.Ndvi is { } ndvi ? ndvi.Promedio.ToString("0.00") : "—";
        LblNdre.Text = resumen.Ndre is { } ndre ? ndre.Promedio.ToString("0.00") : "—";
        LblCobertura.Text = resumen.Cobertura != null && resumen.Cobertura.TryGetValue("VEGETACION", out var c) ? $"{c:0}%" : "—";

        ListaHallazgos.Children.Clear();
        var sintesis = resumen.Ia?.Sintesis;
        if (sintesis != null)
        {
            LblResumenIa.Text = sintesis.Resumen;
            foreach (var h in sintesis.HallazgosPrincipales) ListaHallazgos.Children.Add(Hallazgo(h, "#ECFDF5", "#D1FAE5", "#065F46", "#059669"));
            foreach (var a in sintesis.Advertencias) ListaHallazgos.Children.Add(Hallazgo(a, "#FFF3E0", "#33F16C07", "#E65100", "#F16C07"));
            foreach (var r in sintesis.Recomendaciones) ListaHallazgos.Children.Add(Hallazgo(r, "#EFF6FF", "#DBEAFE", "#1E40AF", "#2563EB"));
            if (!string.IsNullOrWhiteSpace(sintesis.ZonasCandidatasSiembra))
                ListaHallazgos.Children.Add(Hallazgo($"Zonas para siembra: {sintesis.ZonasCandidatasSiembra}", "#F8FAF7", "#262D7A3E", "#1A2E1A", "#2D7A3E"));
        }
        else
        {
            LblResumenIa.Text = resumen.Ia?.Estado == "DESACTIVADO"
                ? "Este análisis se hizo sin inteligencia artificial. Solo se calcularon los índices de vegetación."
                : resumen.Ia?.Mensaje ?? "La IA no devolvió una interpretación para este vuelo.";
        }
        LblResumenIa.Text += $"  ({resumen.CapturasAnalizadas} capturas analizadas · {resumen.CapturasCriticas} críticas · {FormatoDron.FechaCorta(ultimo.FinalizadoEn)})";
        AnalisisListo.IsVisible = true;
    }

    private static Border Hallazgo(string texto, string fondo, string borde, string color, string punto) => new()
    {
        Background = FormatoDron.Color(fondo),
        BorderBrush = FormatoDron.Color(borde),
        BorderThickness = new Avalonia.Thickness(1),
        CornerRadius = new Avalonia.CornerRadius(8),
        Padding = new Avalonia.Thickness(10, 8),
        Child = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*"),
            Children =
            {
                new Avalonia.Controls.Shapes.Ellipse
                {
                    Width = 8,
                    Height = 8,
                    Fill = FormatoDron.Color(punto),
                    Margin = new Avalonia.Thickness(0, 5, 10, 0),
                    VerticalAlignment = VerticalAlignment.Top,
                },
                new TextBlock
                {
                    [Grid.ColumnProperty] = 1,
                    Text = texto,
                    FontSize = 13,
                    TextWrapping = TextWrapping.Wrap,
                    Foreground = FormatoDron.Color(color),
                },
            },
        },
    };

    private async Task CargarHistorialAsync(List<Dron> drones, List<LoteSimple> lotes)
    {
        if (vuelo == null) return;
        var r = await DronesService.ListarVuelosAsync();
        var filas = (r.Dato ?? new List<Vuelo>())
            .Where(v => v.LoteId == vuelo.LoteId && v.Id != vuelo.Id)
            .OrderByDescending(v => v.FechaVuelo)
            .Select(v => new FilaVuelo { Vuelo = v })
            .ToList();
        ListaHistorial.ItemsSource = filas;
        LblHistorialVacio.IsVisible = filas.Count == 0;
    }

    private async Task CargarCapturasAsync()
    {
        var r = await AnalisisService.CapturasAsync(vueloId);
        var capturas = (r.Dato ?? new List<Captura>()).OrderBy(c => c.NumeroCaptura).ToList();
        PanelCapturas.IsVisible = capturas.Count > 0;
        if (capturas.Count == 0) return;

        var completas = capturas.Count(c => c.Completa);
        LblCapturasVuelo.Text = $"{capturas.Count} capturas en el vuelo · {completas} completas";
        var tarjetas = capturas.Take(MaxMiniaturas).Select(c => new TarjetaCaptura { Captura = c }).ToList();
        ListaCapturas.ItemsSource = tarjetas;
        LblMasCapturas.Text = $"y {capturas.Count - tarjetas.Count} capturas más";
        LblMasCapturas.IsVisible = capturas.Count > tarjetas.Count;

        foreach (var t in tarjetas)
        {
            if (!visible) return;
            var banda = t.Captura.Archivos.ContainsKey("RGB") ? "RGB" : t.Captura.Archivos.Keys.FirstOrDefault();
            if (banda == null) continue;
            var bytes = await AnalisisService.MiniaturaAsync(vueloId, t.Captura.Id, banda);
            if (bytes == null) continue;
            try
            {
                t.Imagen = new Bitmap(new MemoryStream(bytes));
            }
            catch (Exception)
            {
            }
        }
    }

    private void Pestana_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string pestana }) MostrarPestana(pestana);
    }

    private void MostrarPestana(string pestana)
    {
        TabImagenes.Classes.Set("activa", pestana == "imagenes");
        TabAnalisis.Classes.Set("activa", pestana == "analisis");
        TabHistorial.Classes.Set("activa", pestana == "historial");
        PanelImagenes.IsVisible = pestana == "imagenes";
        PanelAnalisis.IsVisible = pestana == "analisis";
        PanelHistorial.IsVisible = pestana == "historial";
    }

    private async void Elegir_Click(object? sender, RoutedEventArgs e)
    {
        if (carga != null || vuelo == null || TopLevel.GetTopLevel(this) is not { } ventana) return;

        var elegidos = await ventana.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Fotos del vuelo",
            AllowMultiple = true,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Fotos del dron (JPG, TIF)")
                {
                    Patterns = new[] { "*.jpg", "*.jpeg", "*.JPG", "*.JPEG", "*.tif", "*.tiff", "*.TIF", "*.TIFF" },
                },
            },
        });
        if (elegidos.Count == 0) return;

        archivos.Clear();
        foreach (var archivo in elegidos)
        {
            var propiedades = await archivo.GetBasicPropertiesAsync();
            var bytes = (long)(propiedades.Size ?? 0);
            var fila = new FilaArchivo { Archivo = archivo, Nombre = archivo.Name, Bytes = bytes, Banda = BandaDe(archivo.Name) };
            if (!PatronExtension.IsMatch(archivo.Name))
            {
                fila.Estado = "RECHAZADO";
                fila.Motivo = "Formato no permitido (solo JPG o TIF)";
            }
            else if (bytes > MaxBytesArchivo)
            {
                fila.Estado = "RECHAZADO";
                fila.Motivo = "Supera 60 MB";
            }
            archivos.Add(fila);
        }

        await SubirAsync();
    }

    private static string BandaDe(string nombre)
    {
        var m = PatronBanda.Match(nombre);
        if (!m.Success) return Regex.IsMatch(nombre, @"\.jpe?g$", RegexOptions.IgnoreCase) ? "RGB" : string.Empty;
        return m.Groups[1].Value.ToUpperInvariant().Replace("MS_", "") switch
        {
            "D" => "RGB",
            var banda => banda,
        };
    }

    private async Task SubirAsync()
    {
        if (vuelo == null) return;
        carga = new CancellationTokenSource();
        var token = carga.Token;
        PanelCarga.IsVisible = true;
        ZonaCarga.IsVisible = false;
        BtnSubirMas.IsEnabled = false;
        BtnCancelarCarga.IsVisible = true;
        LblResultadoCarga.IsVisible = false;

        var validos = archivos.Where(a => a.Estado == "EN_COLA").ToList();
        var total = validos.Count;
        var procesados = 0;
        int aceptados = 0, rechazados = archivos.Count(a => a.Estado == "RECHAZADO");
        ResultadoCarga? ultimo = null;
        string? error = null;
        ActualizarProgreso(procesados, total);

        foreach (var lote in DividirEnLotes(validos))
        {
            if (token.IsCancellationRequested) break;
            foreach (var f in lote) f.Estado = "SUBIENDO";

            var flujos = new List<(string, Stream)>();
            try
            {
                foreach (var f in lote) flujos.Add((f.Nombre, await f.Archivo!.OpenReadAsync()));
                var r = await AnalisisService.SubirAsync(vuelo.Id, flujos);
                if (r.Ok && r.Dato != null)
                {
                    ultimo = r.Dato;
                    var motivos = r.Dato.Rechazados.ToDictionary(x => x.Archivo, x => x.Motivo);
                    foreach (var f in lote)
                    {
                        if (motivos.TryGetValue(f.Nombre, out var motivo))
                        {
                            f.Estado = "RECHAZADO";
                            f.Motivo = motivo;
                            rechazados++;
                        }
                        else
                        {
                            f.Estado = "LISTO";
                            aceptados++;
                        }
                    }
                }
                else
                {
                    error = r.Mensaje;
                    foreach (var f in lote)
                    {
                        f.Estado = "ERROR";
                        f.Motivo = r.Mensaje;
                    }
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                foreach (var f in lote)
                {
                    f.Estado = "ERROR";
                    f.Motivo = "No se pudo leer el archivo";
                }
            }
            finally
            {
                foreach (var (_, flujo) in flujos) await flujo.DisposeAsync();
            }

            procesados += lote.Count;
            ActualizarProgreso(procesados, total);
            if (error != null) break;
        }

        foreach (var f in archivos.Where(a => a.Estado == "EN_COLA")) f.Estado = "CANCELADO";

        var resumen = $"{aceptados} aceptados · {rechazados} rechazados";
        if (ultimo != null) resumen += $" · {ultimo.CapturasCompletas} de {ultimo.TotalCapturasVuelo} capturas completas";
        if (error != null) resumen += $" · {error}";
        LblResultadoCarga.Text = resumen;
        LblResultadoCarga.IsVisible = true;

        carga = null;
        BtnSubirMas.IsEnabled = true;
        BtnCancelarCarga.IsVisible = false;
        if (!visible) return;

        var rVuelo = await AnalisisService.ObtenerVueloAsync(vueloId);
        if (rVuelo.Ok && rVuelo.Dato != null) vuelo = rVuelo.Dato;
        PintarEstado();
        PintarAnalisis();
        await CargarCapturasAsync();
    }

    private void ActualizarProgreso(int procesados, int total)
    {
        LblCarga.Text = $"{archivos.Count(a => a.Estado == "LISTO")} de {archivos.Count} archivos subidos";
        BarraCarga.Value = total == 0 ? 100 : procesados * 100.0 / total;
    }

    private static List<List<FilaArchivo>> DividirEnLotes(List<FilaArchivo> filas)
    {
        var lotes = new List<List<FilaArchivo>>();
        var actual = new List<FilaArchivo>();
        long bytes = 0;
        foreach (var f in filas)
        {
            if (actual.Count == MaxArchivosPorEnvio || (actual.Count > 0 && bytes + f.Bytes > MaxBytesPorEnvio))
            {
                lotes.Add(actual);
                actual = new List<FilaArchivo>();
                bytes = 0;
            }
            actual.Add(f);
            bytes += f.Bytes;
        }
        if (actual.Count > 0) lotes.Add(actual);
        return lotes;
    }

    private void CancelarCarga_Click(object? sender, RoutedEventArgs e) => carga?.Cancel();

    private async void Analizar_Click(object? sender, RoutedEventArgs e)
    {
        if (vuelo == null || TopLevel.GetTopLevel(this) is not Window ventana) return;
        var creado = await new AnalizarVueloWindow(vuelo.Id, vuelo.TotalCapturas).ShowDialog<Analisis?>(ventana);
        if (creado == null) return;
        MostrarPestana("analisis");
        await RefrescarAsync();
    }

    private void Reintentar_Click(object? sender, RoutedEventArgs e) => _ = CargarAsync();

    private void VerAnalisisCompleto_Click(object? sender, RoutedEventArgs e)
    {
        if (analisisListoId is int id) navegar(new AnalisisVueloView(navegar, vueloId, id));
    }

    private void Atras_Click(object? sender, RoutedEventArgs e) => navegar(new VuelosView(navegar, null));

    private void VerHistorial_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: FilaVuelo fila }) navegar(new DetalleVueloView(navegar, fila.Vuelo.Id));
    }
}
