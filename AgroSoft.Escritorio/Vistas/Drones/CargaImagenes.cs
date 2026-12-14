using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;

namespace AgroSoft.Escritorio.Vistas.Drones;

public class CargaImagenes : UserControl
{
    private const int MaxArchivosPorCarga = 60;
    private const long MaxTamanoArchivo = 60L * 1024 * 1024;
    private const long MaxBytesPorLote = 400L * 1024 * 1024;
    private static readonly Regex Extension = new(@"\.(jpe?g|tiff?)$", RegexOptions.IgnoreCase);
    private static readonly Regex PatronBanda = new(@"_\d{4}_(D|G|R|RE|NIR|MS_G|MS_R|MS_RE|MS_NIR)\.(jpe?g|tiff?)$", RegexOptions.IgnoreCase);

    private class Item
    {
        public string Clave { get; init; } = string.Empty;
        public IStorageFile Archivo { get; init; } = null!;
        public string Nombre { get; init; } = string.Empty;
        public long Bytes { get; init; }
        public string Estado { get; set; } = "pendiente";
        public string? Motivo { get; set; }
    }

    private readonly int vueloId;
    private readonly Action<ResultadoCarga> alTerminar;
    private readonly StackPanel raiz = new() { Spacing = 12 };
    private readonly List<Item> cola = new();
    private bool bloqueado;
    private string motivoBloqueo = string.Empty;
    private bool subiendo;
    private double progreso;
    private (int Actual, int Total) loteActual;
    private string? error;
    private ResultadoCarga? resumen;

    public CargaImagenes(int vueloId, Action<ResultadoCarga> alTerminar)
    {
        this.vueloId = vueloId;
        this.alTerminar = alTerminar;
        Content = raiz;
        Pintar();
    }

    public void Bloquear(bool valor, string motivo)
    {
        if (bloqueado == valor && motivoBloqueo == motivo) return;
        bloqueado = valor;
        motivoBloqueo = motivo;
        Pintar();
    }

    private static string Tamano(long bytes) =>
        bytes < 1024 * 1024 ? $"{bytes / 1024.0:0} KB" : $"{bytes / (1024.0 * 1024.0):0.0} MB";

    private static string? BandaDe(string nombre)
    {
        var m = PatronBanda.Match(nombre);
        if (!m.Success) return Regex.IsMatch(nombre, @"\.jpe?g$", RegexOptions.IgnoreCase) ? "RGB" : null;
        return m.Groups[1].Value.ToUpperInvariant().Replace("MS_", "") switch
        {
            "D" => "RGB",
            var b => b,
        };
    }

    private void Pintar()
    {
        raiz.Children.Clear();
        if (bloqueado)
        {
            var panel = new StackPanel { Spacing = 8, HorizontalAlignment = HorizontalAlignment.Center };
            var ico = UiDron.I(Ico.Cargando, "#F59E0B", 24);
            ico.HorizontalAlignment = HorizontalAlignment.Center;
            panel.Children.Add(ico);
            var t = UiDron.T(motivoBloqueo, 13, UiDron.Muted);
            t.TextAlignment = TextAlignment.Center;
            panel.Children.Add(t);
            raiz.Children.Add(Zona(panel, "#80E8F0E6", null));
            return;
        }

        var contenido = new StackPanel { Spacing = 4, HorizontalAlignment = HorizontalAlignment.Center };
        var nube = UiDron.I(Ico.Nube, UiDron.Primario, 32);
        nube.HorizontalAlignment = HorizontalAlignment.Center;
        contenido.Children.Add(nube);
        contenido.Children.Add(Centrado(UiDron.T("Haz clic para elegir las imágenes del dron", 14, UiDron.Texto, FontWeight.SemiBold)));
        contenido.Children.Add(Centrado(UiDron.T("JPG o TIF · máximo 60 MB por archivo · se suben por partes automáticamente", 12, UiDron.Muted)));
        contenido.Children.Add(Centrado(UiDron.T("Para el análisis multiespectral sube las 5 bandas de cada captura (_D, _MS_G, _MS_R, _MS_RE, _MS_NIR)", 12, UiDron.Muted)));
        var elegir = UiDron.Btn("Elegir archivos", "outline", chico: true, clic: () => _ = ElegirAsync());
        elegir.IsEnabled = !subiendo;
        elegir.HorizontalAlignment = HorizontalAlignment.Center;
        elegir.Margin = new Thickness(0, 8, 0, 0);
        contenido.Children.Add(elegir);
        raiz.Children.Add(Zona(contenido, "#FFFFFF", () => { if (!subiendo) _ = ElegirAsync(); }));

        if (error != null) raiz.Children.Add(UiDron.Aviso(error));

        if (resumen != null && !subiendo)
        {
            var texto = $"El vuelo tiene {resumen.TotalCapturasVuelo} capturas, {resumen.CapturasCompletas} con todas las bandas.";
            if (resumen.Rechazados.Count > 0) texto += $" {resumen.Rechazados.Count} archivos fueron rechazados.";
            var bloque = new StackPanel { Spacing = 2 };
            bloque.Children.Add(UiDron.T($"{resumen.Aceptados} de {resumen.Recibidos} archivos cargados", 13, "#065F46", FontWeight.SemiBold));
            bloque.Children.Add(UiDron.T(texto, 12, "#065F46"));
            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
            var ico = UiDron.I(Ico.CheckCirculo, "#059669", 18);
            ico.VerticalAlignment = VerticalAlignment.Top;
            ico.Margin = new Thickness(0, 0, 8, 0);
            grid.Children.Add(ico);
            Grid.SetColumn(bloque, 1);
            grid.Children.Add(bloque);
            raiz.Children.Add(new Border
            {
                Background = UiDron.C("#ECFDF5"),
                BorderBrush = UiDron.C("#A7F3D0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12),
                Child = grid,
            });
        }

        if (subiendo)
        {
            var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            fila.Children.Add(UiDron.T($"Subiendo parte {loteActual.Actual} de {loteActual.Total}…", 12, UiDron.Muted));
            var pct = UiDron.T($"{progreso:0}%", 12, UiDron.Muted);
            Grid.SetColumn(pct, 1);
            fila.Children.Add(pct);
            var bloque = new StackPanel { Spacing = 4 };
            bloque.Children.Add(fila);
            bloque.Children.Add(UiDron.BarraSimple(progreso, UiDron.Primario, 8));
            raiz.Children.Add(bloque);
        }

        if (cola.Count > 0) raiz.Children.Add(Lista());

        var pendientes = cola.Count(a => a.Estado == "pendiente");
        if (pendientes > 0)
        {
            var subir = UiDron.Btn(subiendo ? "Subiendo…" : $"Subir {pendientes} archivos", "primary", subiendo ? Ico.Cargando : Ico.Nube, clic: () => _ = SubirAsync());
            subir.IsEnabled = !subiendo;
            subir.HorizontalAlignment = HorizontalAlignment.Stretch;
            raiz.Children.Add(subir);
        }
    }

    private static Control Centrado(TextBlock t)
    {
        t.TextAlignment = TextAlignment.Center;
        t.HorizontalAlignment = HorizontalAlignment.Center;
        return t;
    }

    private static Control Zona(Control contenido, string fondo, Action? clic)
    {
        var grid = new Grid { Background = UiDron.C(fondo), Cursor = clic != null ? new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand) : null };
        grid.Children.Add(new Rectangle
        {
            Stroke = UiDron.Tc(UiDron.Borde),
            StrokeThickness = 2,
            StrokeDashArray = new Avalonia.Collections.AvaloniaList<double> { 4, 3 },
            RadiusX = 12,
            RadiusY = 12,
        });
        grid.Children.Add(new Border { Padding = new Thickness(24), Child = contenido });
        if (clic != null)
        {
            grid.AddHandler(Avalonia.Input.InputElement.PointerReleasedEvent, (_, e) =>
            {
                if (e.InitialPressMouseButton == Avalonia.Input.MouseButton.Left) clic();
            }, Avalonia.Interactivity.RoutingStrategies.Bubble);
        }
        return new Border { CornerRadius = new CornerRadius(12), ClipToBounds = true, Child = grid };
    }

    private Control Lista()
    {
        var pendientes = cola.Where(a => a.Estado == "pendiente").ToList();
        var rechazados = cola.Count(a => a.Estado == "rechazado");
        var cabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var resumenTexto = $"{pendientes.Count} por subir ({Tamano(pendientes.Sum(a => a.Bytes))})";
        if (rechazados > 0) resumenTexto += $" · {rechazados} rechazados";
        cabecera.Children.Add(UiDron.T(resumenTexto, 12, UiDron.Muted));
        if (!subiendo)
        {
            var limpiar = UiDron.Btn("Limpiar lista", "ghost", chico: true, clic: () =>
            {
                cola.Clear();
                Pintar();
            });
            limpiar.Padding = new Thickness(6, 2);
            Grid.SetColumn(limpiar, 1);
            cabecera.Children.Add(limpiar);
        }

        var filas = new StackPanel();
        foreach (var item in cola)
        {
            var banda = BandaDe(item.Nombre);
            var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto") };
            var ico = UiDron.I(Ico.Archivo, UiDron.Muted, 16);
            ico.Margin = new Thickness(0, 0, 8, 0);
            fila.Children.Add(ico);
            var textos = new StackPanel();
            textos.Children.Add(UiDron.T(item.Nombre, 13, UiDron.Texto, envolver: false));
            var detalle = new TextBlock { FontSize = 12, Foreground = UiDron.Tc(UiDron.Muted), TextTrimming = TextTrimming.CharacterEllipsis };
            var partes = new Avalonia.Controls.Documents.InlineCollection
            {
                new Avalonia.Controls.Documents.Run(Tamano(item.Bytes) + (banda != null ? $" · Banda {banda}" : string.Empty)),
            };
            if (item.Motivo != null) partes.Add(new Avalonia.Controls.Documents.Run($" · Rechazado: {item.Motivo}") { Foreground = UiDron.Tc("#DC2626") });
            detalle.Inlines = partes;
            textos.Children.Add(detalle);
            Grid.SetColumn(textos, 1);
            fila.Children.Add(textos);

            Control? estado = item.Estado switch
            {
                "subiendo" => UiDron.I(Ico.Cargando, UiDron.Primario, 16),
                "aceptado" => UiDron.I(Ico.CheckCirculo, "#059669", 16),
                "rechazado" => UiDron.I(Ico.XCirculo, "#DC2626", 16),
                _ => null,
            };
            if (estado != null)
            {
                estado.Margin = new Thickness(8, 0, 0, 0);
                Grid.SetColumn(estado, 2);
                fila.Children.Add(estado);
            }
            if (item.Estado is "pendiente" or "rechazado" && !subiendo)
            {
                var quitar = UiDron.Btn(string.Empty, "ghost", Ico.X, true, () =>
                {
                    cola.Remove(item);
                    Pintar();
                });
                quitar.Padding = new Thickness(4);
                ToolTip.SetTip(quitar, "Quitar");
                Grid.SetColumn(quitar, 3);
                fila.Children.Add(quitar);
            }
            filas.Children.Add(new Border
            {
                BorderBrush = UiDron.C(UiDron.Borde),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(12, 8),
                Child = fila,
            });
        }

        var contenedor = new StackPanel();
        contenedor.Children.Add(new Border { Background = UiDron.C("#80E8F0E6"), Padding = new Thickness(12, 6), Child = cabecera });
        contenedor.Children.Add(new ScrollViewer { MaxHeight = 256, Content = filas });
        return new Border
        {
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            ClipToBounds = true,
            Child = contenedor,
        };
    }

    private async Task ElegirAsync()
    {
        if (bloqueado || subiendo || TopLevel.GetTopLevel(this) is not { } ventana) return;
        var elegidos = await ventana.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Imágenes del dron",
            AllowMultiple = true,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Imágenes del dron (JPG, TIF)")
                {
                    Patterns = new[] { "*.jpg", "*.jpeg", "*.JPG", "*.JPEG", "*.tif", "*.tiff", "*.TIF", "*.TIFF" },
                },
            },
        });
        if (elegidos.Count == 0) return;

        resumen = null;
        error = null;
        cola.RemoveAll(a => a.Estado == "aceptado");
        var existentes = cola.Select(a => a.Clave).ToHashSet();
        foreach (var archivo in elegidos)
        {
            var propiedades = await archivo.GetBasicPropertiesAsync();
            var bytes = (long)(propiedades.Size ?? 0);
            var clave = $"{archivo.Name}-{bytes}-{propiedades.DateModified?.Ticks}";
            if (!existentes.Add(clave)) continue;
            string? motivo = !Extension.IsMatch(archivo.Name) ? "Formato no permitido (solo JPG o TIF)"
                : bytes > MaxTamanoArchivo ? "Supera 60 MB"
                : null;
            cola.Add(new Item { Clave = clave, Archivo = archivo, Nombre = archivo.Name, Bytes = bytes, Estado = motivo == null ? "pendiente" : "rechazado", Motivo = motivo });
        }
        Pintar();
    }

    private static List<List<Item>> DividirEnLotes(List<Item> items)
    {
        var lotes = new List<List<Item>>();
        var actual = new List<Item>();
        long bytes = 0;
        foreach (var item in items)
        {
            if (actual.Count == MaxArchivosPorCarga || (actual.Count > 0 && bytes + item.Bytes > MaxBytesPorLote))
            {
                lotes.Add(actual);
                actual = new List<Item>();
                bytes = 0;
            }
            actual.Add(item);
            bytes += item.Bytes;
        }
        if (actual.Count > 0) lotes.Add(actual);
        return lotes;
    }

    private async Task SubirAsync()
    {
        var pendientes = cola.Where(a => a.Estado == "pendiente").ToList();
        if (pendientes.Count == 0 || subiendo) return;
        var lotes = DividirEnLotes(pendientes);
        var bytesTotales = Math.Max(1, pendientes.Sum(a => a.Bytes));
        long bytesEnviados = 0;
        ResultadoCarga? acumulado = null;

        subiendo = true;
        error = null;
        progreso = 0;
        Pintar();

        try
        {
            for (var i = 0; i < lotes.Count; i++)
            {
                var lote = lotes[i];
                loteActual = (i + 1, lotes.Count);
                foreach (var item in lote) item.Estado = "subiendo";
                Pintar();

                var flujos = new List<(string, Stream)>();
                try
                {
                    foreach (var item in lote) flujos.Add((item.Nombre, await item.Archivo.OpenReadAsync()));
                    var r = await AnalisisService.SubirAsync(vueloId, flujos);
                    if (!r.Ok || r.Dato == null)
                    {
                        foreach (var item in lote) item.Estado = "pendiente";
                        throw new InvalidOperationException(string.IsNullOrWhiteSpace(r.Mensaje)
                            ? "No se pudieron subir las imágenes. Revisa tu conexión e inténtalo de nuevo."
                            : r.Mensaje);
                    }
                    var motivos = r.Dato.Rechazados.ToDictionary(x => x.Archivo, x => x.Motivo);
                    foreach (var item in lote)
                    {
                        if (motivos.TryGetValue(item.Nombre, out var motivo))
                        {
                            item.Estado = "rechazado";
                            item.Motivo = motivo;
                        }
                        else
                        {
                            item.Estado = "aceptado";
                            item.Motivo = null;
                        }
                    }
                    acumulado = acumulado == null
                        ? r.Dato
                        : new ResultadoCarga
                        {
                            Recibidos = acumulado.Recibidos + r.Dato.Recibidos,
                            Aceptados = acumulado.Aceptados + r.Dato.Aceptados,
                            Rechazados = acumulado.Rechazados.Concat(r.Dato.Rechazados).ToList(),
                            CapturasActualizadas = acumulado.CapturasActualizadas + r.Dato.CapturasActualizadas,
                            CapturasCompletas = r.Dato.CapturasCompletas,
                            TotalCapturasVuelo = r.Dato.TotalCapturasVuelo,
                        };
                }
                finally
                {
                    foreach (var (_, flujo) in flujos) await flujo.DisposeAsync();
                }
                bytesEnviados += lote.Sum(a => a.Bytes);
                progreso = Math.Min(99, bytesEnviados * 100.0 / bytesTotales);
                Pintar();
            }
            progreso = 100;
            if (acumulado != null)
            {
                resumen = acumulado;
                alTerminar(acumulado);
            }
        }
        catch (Exception e)
        {
            foreach (var item in cola.Where(a => a.Estado == "subiendo")) item.Estado = "pendiente";
            error = e is InvalidOperationException ? e.Message : "No se pudieron subir las imágenes. Revisa tu conexión e inténtalo de nuevo.";
            if (acumulado != null) alTerminar(acumulado);
        }
        finally
        {
            subiendo = false;
            Pintar();
        }
    }
}
