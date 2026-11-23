using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace AgroSoft.Escritorio.Vistas.Wiki;

public static class UiEpa
{
    public static readonly string[] Tipos = { "ENFERMEDAD", "PLAGA", "ARVENSE" };

    public static readonly string[] NombresMes = { "Ene", "Feb", "Mar", "Abr", "May", "Jun", "Jul", "Ago", "Sep", "Oct", "Nov", "Dic" };

    private static readonly HttpClient Externo = new() { Timeout = TimeSpan.FromSeconds(15) };

    public static string Etiqueta(string tipo) => tipo switch
    {
        "ENFERMEDAD" => "Enfermedad",
        "PLAGA" => "Plaga",
        "ARVENSE" => "Arvense",
        _ => tipo,
    };

    public static Border Insignia(string tipo) => tipo switch
    {
        "ENFERMEDAD" => UiDron.Badge("Enfermedad", "#FEE2E2", "#B91C1C"),
        "PLAGA" => UiDron.Badge("Plaga", "#FFF3E0", "#F16C07"),
        "ARVENSE" => UiDron.Badge("Arvense", "#DCFCE7", "#15803D"),
        _ => UiDron.Badge(tipo, UiDron.MutedFondo, UiDron.Muted),
    };

    public static List<int> Meses(EpaWiki e) => e.MesesProbables ?? new List<int>();

    public static List<string> Temporadas(EpaWiki e) => e.Temporadas ?? new List<string>();

    public static List<string> Etiquetas(EpaWiki e) => e.Etiquetas ?? new List<string>();

    public static List<string> Lista(string? texto) =>
        (texto ?? string.Empty)
            .Split(new[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Trim())
            .Where(x => x.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    public static Control Calendario(IEnumerable<int> meses, bool conEtiquetas)
    {
        var activos = meses.ToHashSet();
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions(string.Join(",", Enumerable.Repeat("*", 12))), ColumnSpacing = 2 };
        for (var i = 1; i <= 12; i++)
        {
            var activo = activos.Contains(i);
            var celda = new Border
            {
                Height = conEtiquetas ? 24 : 8,
                CornerRadius = new CornerRadius(3),
                Background = UiDron.C(activo ? "#569058" : UiDron.MutedFondo),
            };
            if (conEtiquetas)
            {
                celda.Child = new TextBlock
                {
                    Text = NombresMes[i - 1],
                    FontSize = 10,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Foreground = activo ? Brushes.White : UiDron.C(UiDron.Muted),
                };
            }
            Grid.SetColumn(celda, i - 1);
            grid.Children.Add(celda);
        }
        return grid;
    }

    public static Control Chip(string texto) => new Border
    {
        Background = UiDron.C(UiDron.MutedFondo),
        CornerRadius = new CornerRadius(10),
        Padding = new Thickness(8, 2),
        Child = UiDron.T(texto, 11, UiDron.Texto, FontWeight.Medium, false),
    };

    public static Control Foto(string url)
    {
        var imagen = new Image { Stretch = Stretch.UniformToFill, Width = 150, Height = 110 };
        _ = CargarFotoAsync(imagen, url);
        return new Border
        {
            Width = 150,
            Height = 110,
            CornerRadius = new CornerRadius(8),
            ClipToBounds = true,
            Background = UiDron.C(UiDron.MutedFondo),
            Child = imagen,
        };
    }

    private static async Task CargarFotoAsync(Image imagen, string url)
    {
        try
        {
            var resuelta = TareasService.UrlImagen(url);
            byte[]? bytes;
            if (ApiCliente.Configurado
                && Uri.TryCreate(resuelta, UriKind.Absolute, out var uri)
                && !uri.Host.Equals(new Uri(ApiCliente.UrlBase).Host, StringComparison.OrdinalIgnoreCase))
            {
                bytes = await Externo.GetByteArrayAsync(uri);
            }
            else
            {
                bytes = await ApiCliente.BytesAsync(resuelta);
            }
            if (bytes == null) return;
            imagen.Source = new Bitmap(new MemoryStream(bytes));
        }
        catch (Exception)
        {
        }
    }
}

public class WikiEpaView : UserControl
{
    private readonly StackPanel raiz = new() { Spacing = 0 };
    private readonly StackPanel barra = new() { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 0, 16) };
    private readonly StackPanel lista = new();
    private readonly TextBox txtBusqueda = VentanaModal.Texto("Buscar por nombre, descripción o etiqueta...");
    private readonly bool gestionar;

    private List<EpaWiki> epas = new();
    private List<CatalogoWiki> tiposEpa = new();
    private List<CatalogoWiki> tiposCultivo = new();

    private string pestana = "EPAs";
    private string filtro = "Todas";
    private string busqueda = string.Empty;
    private bool cargando = true;
    private string? error;
    private bool visible = true;

    public WikiEpaView()
    {
        Content = raiz;
        var usuario = SesionActual.Usuario;
        gestionar = usuario?.Puede("actividades.asignar") == true || usuario?.Puede("usuarios.gestionar") == true;

        txtBusqueda.Width = 340;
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
        var tEpas = WikiService.EpasAsync();
        var tTiposEpa = WikiService.CatalogoAsync(WikiService.RutaTiposEpa);
        var tTiposCultivo = WikiService.CatalogoAsync(WikiService.RutaTiposCultivo);

        var rEpas = await tEpas;
        var rTiposEpa = await tTiposEpa;
        var rTiposCultivo = await tTiposCultivo;

        epas = rEpas.Dato ?? new List<EpaWiki>();
        tiposEpa = rTiposEpa.Dato ?? new List<CatalogoWiki>();
        tiposCultivo = rTiposCultivo.Dato ?? new List<CatalogoWiki>();

        var falla = !rEpas.Ok ? rEpas.Mensaje : !rTiposEpa.Ok ? rTiposEpa.Mensaje : !rTiposCultivo.Ok ? rTiposCultivo.Mensaje : null;
        error = falla == null ? null : string.IsNullOrWhiteSpace(falla) ? "No se pudo cargar la wiki." : falla;
        cargando = false;
        if (!visible) return;
        Pintar();
    }

    private Window? Ventana() => TopLevel.GetTopLevel(this) as Window;

    private async Task AbrirEpaAsync(EpaWiki? epa)
    {
        if (Ventana() is not Window ventana) return;
        Window dialogo = epa == null ? new EpaFormWindow(null) : new EpaDetalleWindow(epa, gestionar);
        var cambio = await dialogo.ShowDialog<bool>(ventana);
        if (cambio) await CargarAsync();
    }

    private async Task AbrirCatalogoAsync(CatalogoWiki? item)
    {
        if (Ventana() is not Window ventana) return;
        var conTipo = pestana == "Tipos de EPA";
        var ruta = conTipo ? WikiService.RutaTiposEpa : WikiService.RutaTiposCultivo;
        var cambio = await new CatalogoWikiWindow(ruta, item, conTipo, conTipo ? "tipo de EPA" : "tipo de cultivo").ShowDialog<bool>(ventana);
        if (cambio) await CargarAsync();
    }

    private void Pintar()
    {
        raiz.Children.Clear();

        var acciones = new List<Control>();
        if (gestionar)
        {
            acciones.Add(pestana == "EPAs"
                ? UiDron.Btn("Nueva EPA", "primary", Ico.Mas, clic: () => _ = AbrirEpaAsync(null))
                : UiDron.Btn("Nuevo tipo", "primary", Ico.Mas, clic: () => _ = AbrirCatalogoAsync(null)));
        }
        var cabecera = UiDron.Cabecera("Wiki EPA", "Enfermedades, plagas y arvenses con síntomas y manejo", null, acciones.ToArray());
        cabecera.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(cabecera);

        var resumen = UiDron.Rejilla(4, 12, new Control[]
        {
            UiDron.StatCard(Ico.Info, "Fichas en la wiki", UiDron.T(epas.Count.ToString(), 20, UiDron.Texto, FontWeight.Bold)),
            UiDron.StatCard(Ico.Info, "Enfermedades", UiDron.T(epas.Count(e => e.TipoEpa == "ENFERMEDAD").ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "red"),
            UiDron.StatCard(Ico.Info, "Plagas", UiDron.T(epas.Count(e => e.TipoEpa == "PLAGA").ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "amber"),
            UiDron.StatCard(Ico.Brote, "Arvenses", UiDron.T(epas.Count(e => e.TipoEpa == "ARVENSE").ToString(), 20, UiDron.Texto, FontWeight.Bold), null, "emerald"),
        });
        resumen.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(resumen);

        var pestanas = UiCultivo.Segmentos(new[] { "EPAs", "Tipos de EPA", "Tipos de cultivo" }, pestana, elegido =>
        {
            pestana = elegido;
            Pintar();
        });
        pestanas.Margin = new Thickness(0, 0, 0, 16);
        raiz.Children.Add(pestanas);

        if (pestana == "EPAs")
        {
            var filtros = UiCultivo.Segmentos(new[] { "Todas", "Enfermedades", "Plagas", "Arvenses", "Este mes" }, filtro, elegido =>
            {
                filtro = elegido;
                Pintar();
            });
            filtros.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(filtros);
        }

        if (error != null)
        {
            var t = UiDron.T(error, 14, "#DC2626");
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }
        if (cargando)
        {
            var t = UiDron.T("Cargando wiki...", 14, UiDron.Muted);
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }

        if (pestana == "EPAs") raiz.Children.Add(barra);
        raiz.Children.Add(lista);
        PintarLista();
    }

    private IEnumerable<EpaWiki> Filtradas()
    {
        var q = Fichas.UiFicha.Normalizar(busqueda);
        var mes = DateTime.Now.Month;
        return epas
            .Where(e => filtro switch
            {
                "Enfermedades" => e.TipoEpa == "ENFERMEDAD",
                "Plagas" => e.TipoEpa == "PLAGA",
                "Arvenses" => e.TipoEpa == "ARVENSE",
                "Este mes" => UiEpa.Meses(e).Contains(mes),
                _ => true,
            })
            .Where(e => q.Length == 0 || Fichas.UiFicha.Normalizar($"{e.Nombre} {e.Descripcion} {string.Join(' ', UiEpa.Etiquetas(e))}").Contains(q))
            .OrderBy(e => e.Nombre, StringComparer.Create(new CultureInfo("es-CO"), true));
    }

    private void PintarLista()
    {
        lista.Children.Clear();

        if (pestana == "EPAs")
        {
            var items = Filtradas().ToList();
            if (!cargando && items.Count == 0)
            {
                lista.Children.Add(UiCultivo.Vacio(Ico.Info,
                    epas.Count == 0 ? "La wiki está vacía" : "Sin resultados",
                    epas.Count == 0 ? "Aún no hay enfermedades, plagas ni arvenses registradas." : "Prueba cambiando la búsqueda o el filtro."));
                return;
            }
            lista.Children.Add(UiDron.Rejilla(3, 12, items.Select(TarjetaEpa)));
            return;
        }

        var conTipo = pestana == "Tipos de EPA";
        var catalogo = (conTipo ? tiposEpa : tiposCultivo).OrderBy(c => c.Nombre, StringComparer.Create(new CultureInfo("es-CO"), true)).ToList();
        if (!cargando && catalogo.Count == 0)
        {
            lista.Children.Add(UiCultivo.Vacio(Ico.Info, "Sin registros", "No hay elementos en este catálogo."));
            return;
        }
        lista.Children.Add(UiDron.Rejilla(2, 12, catalogo.Select(c => TarjetaCatalogo(c, conTipo))));
    }

    private Control TarjetaEpa(EpaWiki epa)
    {
        var panel = new StackPanel { Spacing = 8 };

        var arriba = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var titulo = UiDron.T(epa.Nombre, 15, UiDron.Texto, FontWeight.SemiBold);
        titulo.TextTrimming = TextTrimming.CharacterEllipsis;
        arriba.Children.Add(titulo);
        var insignia = UiEpa.Insignia(epa.TipoEpa);
        insignia.VerticalAlignment = VerticalAlignment.Top;
        insignia.Margin = new Thickness(8, 0, 0, 0);
        Grid.SetColumn(insignia, 1);
        arriba.Children.Add(insignia);
        panel.Children.Add(arriba);

        var descripcion = UiDron.T(epa.Descripcion, 12, UiDron.Muted);
        descripcion.MaxLines = 3;
        descripcion.TextTrimming = TextTrimming.CharacterEllipsis;
        panel.Children.Add(descripcion);

        panel.Children.Add(UiDron.T("Meses más probables", 11, UiDron.Muted));
        panel.Children.Add(UiEpa.Calendario(UiEpa.Meses(epa), false));

        var etiquetas = UiEpa.Etiquetas(epa);
        if (etiquetas.Count > 0)
        {
            var chips = new WrapPanel { ItemSpacing = 4, LineSpacing = 4 };
            foreach (var e in etiquetas.Take(3)) chips.Children.Add(UiEpa.Chip(e));
            if (etiquetas.Count > 3) chips.Children.Add(UiEpa.Chip($"+{etiquetas.Count - 3}"));
            panel.Children.Add(chips);
        }

        var tarjeta = new Border
        {
            Background = Brushes.White,
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(16),
            Child = panel,
        };
        tarjeta.PointerEntered += (_, _) => tarjeta.BoxShadow = BoxShadows.Parse("0 4 6 -1 #1A000000");
        tarjeta.PointerExited += (_, _) => tarjeta.BoxShadow = default;
        return UiCultivo.Clic(tarjeta, () => _ = AbrirEpaAsync(epa));
    }

    private Control TarjetaCatalogo(CatalogoWiki item, bool conTipo)
    {
        var panel = new StackPanel { Spacing = 6 };

        var arriba = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        arriba.Children.Add(UiDron.T(item.Nombre, 15, UiDron.Texto, FontWeight.SemiBold));
        if (conTipo && !string.IsNullOrEmpty(item.TipoEpaEnum))
        {
            var insignia = UiEpa.Insignia(item.TipoEpaEnum);
            insignia.VerticalAlignment = VerticalAlignment.Top;
            Grid.SetColumn(insignia, 1);
            arriba.Children.Add(insignia);
        }
        panel.Children.Add(arriba);
        panel.Children.Add(UiDron.T(string.IsNullOrWhiteSpace(item.Descripcion) ? "Sin descripción." : item.Descripcion, 12, UiDron.Muted));

        var tarjeta = new Border
        {
            Background = Brushes.White,
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(16),
            Child = panel,
        };
        if (!gestionar) return tarjeta;

        tarjeta.PointerEntered += (_, _) => tarjeta.BoxShadow = BoxShadows.Parse("0 4 6 -1 #1A000000");
        tarjeta.PointerExited += (_, _) => tarjeta.BoxShadow = default;
        return UiCultivo.Clic(tarjeta, () => _ = AbrirCatalogoAsync(item));
    }
}
