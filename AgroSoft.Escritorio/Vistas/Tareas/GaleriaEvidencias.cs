using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Drones;
using AgroSoft.Escritorio.Vistas.Inicio;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using AgroSoft.Escritorio.Vistas.Comun;

namespace AgroSoft.Escritorio.Vistas.Tareas;

public class GaleriaEvidencias : UserControl
{
    private static readonly Dictionary<int, List<EvidenciaTarea>> Cache = new();

    private readonly int actividadId;
    private readonly bool permitirSubir;
    private readonly StackPanel raiz = new() { Spacing = 8 };
    private List<EvidenciaTarea> evidencias = new();
    private bool cargando = true;
    private bool subiendo;
    private string? error;

    public GaleriaEvidencias() : this(0, false)
    {
    }

    public GaleriaEvidencias(int actividadId, bool permitirSubir)
    {
        this.actividadId = actividadId;
        this.permitirSubir = permitirSubir;
        Content = raiz;
        if (Cache.TryGetValue(actividadId, out var guardadas))
        {
            evidencias = guardadas;
            cargando = false;
        }
        Pintar();
        _ = CargarAsync();
    }

    public event Action<int>? CantidadCambio;

    public int Cantidad => evidencias.Sum(e => e.Imagenes.Count);

    private async Task CargarAsync()
    {
        if (actividadId <= 0) return;
        var r = await TareasService.EvidenciasAsync(actividadId);
        if (r.Ok)
        {
            evidencias = r.Dato ?? new List<EvidenciaTarea>();
            Cache[actividadId] = evidencias;
            error = null;
        }
        else if (!Cache.ContainsKey(actividadId))
        {
            error = string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudieron cargar las fotos." : r.Mensaje;
        }
        cargando = false;
        Pintar();
        CantidadCambio?.Invoke(Cantidad);
    }

    private void Pintar()
    {
        raiz.Children.Clear();

        var cabeza = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        cabeza.Children.Add(UiDron.Fila(6,
            UiDron.I(Ico.Imagenes, UiDron.Primario, 16),
            UiDron.T($"Fotos de evidencia ({Cantidad})", 14, UiDron.Texto, FontWeight.SemiBold, false)));
        if (permitirSubir)
        {
            var subir = UiDron.Btn(subiendo ? "Subiendo..." : "Subir foto", "outline", Ico.Subir, true, () => _ = SubirAsync());
            subir.IsEnabled = !subiendo;
            Grid.SetColumn(subir, 1);
            cabeza.Children.Add(subir);
        }
        raiz.Children.Add(cabeza);

        if (error != null) raiz.Children.Add(UiDron.Aviso(error, "error"));

        if (cargando)
        {
            raiz.Children.Add(UiDron.Fila(8, UiDron.Esqueleto(96, 96), UiDron.Esqueleto(96, 96), UiDron.Esqueleto(96, 96)));
            return;
        }

        var urls = evidencias.SelectMany(e => e.Imagenes.Select(u => (Url: u, e.Descripcion))).ToList();
        if (urls.Count == 0)
        {
            raiz.Children.Add(UiDron.T(permitirSubir
                ? "Todavía no hay fotos. Sube fotos del trabajo para que tu instructor pueda revisarlo."
                : "El aprendiz no subió fotos de esta actividad.", 13, UiDron.Muted));
            return;
        }

        var panel = new WrapPanel { ItemSpacing = 8, LineSpacing = 8 };
        foreach (var (url, descripcion) in urls)
        {
            var miniatura = new Border
            {
                Width = 112,
                Height = 112,
                CornerRadius = new CornerRadius(8),
                ClipToBounds = true,
                Child = UiDron.Imagen(url, () => TareasService.ImagenAsync(url), 112),
            };
            ToolTip.SetTip(miniatura, string.IsNullOrWhiteSpace(descripcion) ? "Ver foto" : descripcion);
            UiInicio.Clic(miniatura, () => VerFoto(url, descripcion));
            panel.Children.Add(miniatura);
        }
        raiz.Children.Add(panel);
    }

    private void VerFoto(string url, string? descripcion)
    {
        if (TopLevel.GetTopLevel(this) is not Window ventana) return;
        var contenido = new StackPanel { Spacing = 12, Margin = new Thickness(16) };
        contenido.Children.Add(new Border
        {
            CornerRadius = new CornerRadius(8),
            ClipToBounds = true,
            Child = UiDron.Imagen(url, () => TareasService.ImagenAsync(url), 520, Stretch.Uniform, "#111111"),
        });
        if (!string.IsNullOrWhiteSpace(descripcion)) contenido.Children.Add(UiDron.T(descripcion, 14, UiDron.Muted));
        var visor = new Window
        {
            Title = "Foto de evidencia",
            Width = 760,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = UiDron.C("#FFFFFF"),
            Content = contenido,
        };
        ModalSuperpuesto.Preparar(visor, true);
        _ = visor.ShowDialog(ventana);
    }

    private async Task SubirAsync()
    {
        if (subiendo || TopLevel.GetTopLevel(this) is not { } ventana) return;
        var elegidos = await ventana.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Fotos de evidencia",
            AllowMultiple = true,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Imágenes (JPG, PNG, WEBP)")
                {
                    Patterns = new[] { "*.jpg", "*.jpeg", "*.png", "*.webp", "*.JPG", "*.JPEG", "*.PNG", "*.WEBP" },
                },
            },
        });
        if (elegidos.Count == 0) return;

        subiendo = true;
        error = null;
        Pintar();

        var fallas = new List<string>();
        foreach (var archivo in elegidos)
        {
            byte[] bytes;
            try
            {
                await using var flujo = await archivo.OpenReadAsync();
                using var memoria = new MemoryStream();
                await flujo.CopyToAsync(memoria);
                bytes = memoria.ToArray();
            }
            catch (Exception)
            {
                fallas.Add($"{archivo.Name}: no se pudo leer");
                continue;
            }
            if (bytes.Length > TareasService.TamanoMaximoFoto)
            {
                fallas.Add($"{archivo.Name}: pesa más de 10 MB");
                continue;
            }
            var r = await TareasService.SubirFotoAsync(actividadId, bytes, archivo.Name);
            if (!r.Ok) fallas.Add($"{archivo.Name}: {r.Mensaje}");
        }

        subiendo = false;
        error = fallas.Count == 0 ? null : "No se subieron algunas fotos. " + string.Join(". ", fallas);
        await CargarAsync();
    }
}
