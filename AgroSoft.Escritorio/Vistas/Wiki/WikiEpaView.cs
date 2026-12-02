using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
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
        "ARVENSE" => UiDron.Badge("Arvense", "#D1FAE5", "#047857"),
        _ => UiDron.Badge(tipo, UiDron.MutedFondo, UiDron.Muted),
    };

    public static string Icono(string tipo) => tipo switch
    {
        "ENFERMEDAD" => "Bug",
        "PLAGA" => Ico.Alerta,
        _ => Ico.Hoja,
    };

    public static (string Fondo, string Tinta) ColorIcono(string tipo) => tipo switch
    {
        "ENFERMEDAD" => ("#FEE2E2", "#B91C1C"),
        "PLAGA" => ("#FFF3E0", "#F16C07"),
        _ => ("#569058", "#FFFFFF"),
    };

    public static Border CajaIcono(string tipo)
    {
        var (fondo, tinta) = ColorIcono(tipo);
        return new Border
        {
            Background = UiDron.C(fondo),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Child = UiDron.I(Icono(tipo), tinta, 18),
        };
    }

    public static List<int> Meses(EpaWiki e) => e.MesesProbables ?? new List<int>();

    public static List<string> Temporadas(EpaWiki e) => e.Temporadas ?? new List<string>();

    public static List<string> Etiquetas(EpaWiki e) => e.Etiquetas ?? new List<string>();

    public static List<string> EtiquetasVisibles(EpaWiki e) => Etiquetas(e).Where(t => !t.StartsWith("agrovision:", StringComparison.Ordinal)).ToList();

    public static List<CultivoSusceptibleWiki> Cultivos(EpaWiki e) => e.CultivosSusceptibles ?? new List<CultivoSusceptibleWiki>();

    public static List<string> FotosDe(EpaWiki e) =>
        (e.FotosSintomas ?? new List<string>()).Concat(e.FotosGenerales ?? new List<string>())
            .Where(u => !string.IsNullOrWhiteSpace(u))
            .ToList();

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

    public static Control Etiqueta(string texto, double relleno) => new Border
    {
        Background = UiDron.C(UiDron.MutedFondo),
        CornerRadius = new CornerRadius(999),
        Padding = new Thickness(relleno, 2),
        Child = UiDron.T("#" + texto, 12, UiDron.Muted, envolver: false),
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

    public static Border FotoEpa(string url)
    {
        var contenedor = new Grid { Background = UiDron.C(UiDron.MutedFondo) };
        var imagen = new Image { Stretch = Stretch.UniformToFill };
        contenedor.Children.Add(imagen);
        _ = CargarConRespaldoAsync(contenedor, imagen, url);
        return new Border
        {
            CornerRadius = new CornerRadius(8),
            ClipToBounds = true,
            Child = contenedor,
        };
    }

    public static string UrlFoto(string url) => TareasService.UrlImagen(url);

    private static async Task<byte[]?> BytesFotoAsync(string url)
    {
        try
        {
            var resuelta = UrlFoto(url);
            if (resuelta.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                var coma = resuelta.IndexOf(',');
                return coma < 0 ? null : Convert.FromBase64String(resuelta[(coma + 1)..]);
            }
            if (ApiCliente.Configurado
                && Uri.TryCreate(resuelta, UriKind.Absolute, out var uri)
                && !uri.Host.Equals(new Uri(ApiCliente.UrlBase).Host, StringComparison.OrdinalIgnoreCase))
            {
                return await Externo.GetByteArrayAsync(uri);
            }
            return await ApiCliente.BytesAsync(resuelta);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static async Task CargarFotoAsync(Image imagen, string url)
    {
        var bytes = await BytesFotoAsync(url);
        if (bytes == null) return;
        try
        {
            imagen.Source = new Bitmap(new MemoryStream(bytes));
        }
        catch (Exception)
        {
        }
    }

    private static async Task CargarConRespaldoAsync(Grid contenedor, Image imagen, string url)
    {
        var bytes = await BytesFotoAsync(url);
        try
        {
            if (bytes == null) throw new InvalidDataException();
            imagen.Source = new Bitmap(new MemoryStream(bytes));
        }
        catch (Exception)
        {
            contenedor.Children.Clear();
            var icono = UiDron.I("ImageOff", UiDron.Muted, 20);
            icono.HorizontalAlignment = HorizontalAlignment.Center;
            icono.VerticalAlignment = VerticalAlignment.Center;
            contenedor.Children.Add(icono);
        }
    }
}

public class WikiEpaView : UserControl
{
    private static readonly string[] Filtros = { "Todos", "Enfermedades", "Plagas", "Arvenses" };
    private static readonly string[] InicialesMeses = { "E", "F", "M", "A", "M", "J", "J", "A", "S", "O", "N", "D" };

    private readonly Action<string>? abrir;
    private readonly StackPanel raiz = new() { MaxWidth = 1280, HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly Grid barra = new() { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 16) };
    private readonly WrapPanel pildoras = new() { ItemSpacing = 8, LineSpacing = 8, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
    private readonly ContentControl lista = new();
    private readonly TextBox txtBusqueda = new() { PlaceholderText = "Buscar en la wiki...", FontSize = 14 };

    private List<EpaWiki> epas = new();
    private EpaWiki? seleccionada;
    private string filtro = "Todos";
    private string busqueda = string.Empty;
    private bool cargando = true;
    private string? error;
    private bool visible = true;

    public WikiEpaView() : this(null)
    {
    }

    public WikiEpaView(Action<string>? abrir)
    {
        this.abrir = abrir;
        Content = raiz;

        var lupa = UiDron.I(Ico.Buscar, UiDron.Muted, 16);
        lupa.Margin = new Thickness(12, 0, 0, 0);
        lupa.VerticalAlignment = VerticalAlignment.Center;
        txtBusqueda.InnerLeftContent = lupa;
        txtBusqueda.PropertyChanged += (_, e) =>
        {
            if (e.Property != TextBox.TextProperty) return;
            busqueda = txtBusqueda.Text ?? string.Empty;
            PintarLista();
        };
        barra.Children.Add(txtBusqueda);
        Grid.SetColumn(pildoras, 1);
        barra.Children.Add(pildoras);

        DetachedFromVisualTree += (_, _) => visible = false;
        AttachedToVisualTree += (_, _) => visible = true;
        Pintar();
        _ = CargarAsync();
    }

    private async Task CargarAsync()
    {
        var r = await WikiService.EpasAsync();
        epas = r.Dato ?? new List<EpaWiki>();
        error = r.Ok ? null : string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo cargar la wiki." : r.Mensaje;
        cargando = false;
        if (!visible) return;
        Pintar();
    }

    private void Soltar(Control control)
    {
        if (control.Parent is Panel panel) panel.Children.Remove(control);
        else if (control.Parent is ContentControl contenido) contenido.Content = null;
        else if (control.Parent is Decorator decorador) decorador.Child = null;
    }

    private void Pintar()
    {
        raiz.Children.Clear();
        if (seleccionada != null)
        {
            PintarDetalle(seleccionada);
            return;
        }

        var cabecera = UiDron.Cabecera("Wiki EPA", "Enciclopedia de Enfermedades, Plagas y Arvenses", null);
        cabecera.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(cabecera);

        if (error != null)
        {
            raiz.Children.Add(new Border
            {
                Background = UiDron.C("#FEF2F2"),
                BorderBrush = UiDron.C("#FECACA"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 16),
                Child = UiDron.T(error, 14, "#B91C1C", FontWeight.Medium),
            });
        }

        Soltar(barra);
        PintarPildoras();
        raiz.Children.Add(barra);

        if (cargando)
        {
            var t = UiDron.T("Cargando la wiki...", 14, UiDron.Muted);
            t.Margin = new Thickness(0, 0, 0, 16);
            raiz.Children.Add(t);
        }

        Soltar(lista);
        raiz.Children.Add(lista);
        PintarLista();
    }

    private void PintarPildoras()
    {
        pildoras.Children.Clear();
        foreach (var opcion in Filtros)
        {
            var activo = filtro == opcion;
            var pildora = new Border
            {
                Background = UiDron.C(activo ? UiDron.Primario : UiDron.MutedFondo),
                CornerRadius = new CornerRadius(999),
                Padding = new Thickness(12, 6),
                Cursor = new Cursor(StandardCursorType.Hand),
                Child = UiDron.T(opcion, 12, activo ? "#FFFFFF" : UiDron.Muted, FontWeight.SemiBold, false),
            };
            var elegido = opcion;
            pildora.PointerReleased += (_, e) =>
            {
                if (e.InitialPressMouseButton != MouseButton.Left) return;
                filtro = elegido;
                PintarPildoras();
                PintarLista();
            };
            pildoras.Children.Add(pildora);
        }
    }

    private IEnumerable<EpaWiki> Filtradas()
    {
        var texto = busqueda.Trim().ToLowerInvariant();
        return epas.Where(e =>
        {
            var coincideTipo = filtro switch
            {
                "Enfermedades" => e.TipoEpa == "ENFERMEDAD",
                "Plagas" => e.TipoEpa == "PLAGA",
                "Arvenses" => e.TipoEpa == "ARVENSE",
                _ => true,
            };
            if (!coincideTipo) return false;
            if (texto.Length == 0) return true;
            return e.Nombre.ToLowerInvariant().Contains(texto)
                || e.Descripcion.ToLowerInvariant().Contains(texto)
                || e.Sintomas.ToLowerInvariant().Contains(texto)
                || UiEpa.Etiquetas(e).Any(t => t.ToLowerInvariant().Contains(texto));
        });
    }

    private void PintarLista()
    {
        var entradas = Filtradas().ToList();
        if (!cargando && error == null && entradas.Count == 0)
        {
            lista.Content = UiDron.Vacio("BookOpen", "Sin resultados", "No hay entradas que coincidan con la búsqueda o el filtro.");
            return;
        }
        lista.Content = UiDron.Rejilla(3, 16, entradas.Select(TarjetaEpa));
    }

    private void Abrir(EpaWiki epa)
    {
        seleccionada = epa;
        Pintar();
    }

    private void Volver()
    {
        seleccionada = null;
        Pintar();
    }

    private Control TarjetaEpa(EpaWiki epa)
    {
        var panel = new StackPanel();

        var fotos = UiEpa.FotosDe(epa);
        if (fotos.Count > 0)
        {
            var foto = UiEpa.FotoEpa(fotos[0]);
            foto.Height = 144;
            foto.Margin = new Thickness(0, 0, 0, 12);
            panel.Children.Add(foto);
        }

        var arriba = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 8) };
        arriba.Children.Add(UiEpa.CajaIcono(epa.TipoEpa));
        var insignia = UiEpa.Insignia(epa.TipoEpa);
        insignia.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(insignia, 1);
        arriba.Children.Add(insignia);
        panel.Children.Add(arriba);

        var nombre = UiDron.T(epa.Nombre, 16, UiDron.Texto, FontWeight.SemiBold);
        nombre.Margin = new Thickness(0, 0, 0, 4);
        panel.Children.Add(nombre);

        var sintomas = UiDron.T(epa.Sintomas, 12, UiDron.Muted);
        sintomas.MaxLines = 2;
        sintomas.TextTrimming = TextTrimming.CharacterEllipsis;
        sintomas.Margin = new Thickness(0, 0, 0, 12);
        panel.Children.Add(sintomas);

        var etiquetas = new WrapPanel { ItemSpacing = 4, LineSpacing = 4 };
        foreach (var etiqueta in UiEpa.EtiquetasVisibles(epa).Take(3)) etiquetas.Children.Add(UiEpa.Etiqueta(etiqueta, 6));
        panel.Children.Add(etiquetas);

        var cultivos = UiEpa.Cultivos(epa);
        if (cultivos.Count > 0)
        {
            var fila = new WrapPanel { ItemSpacing = 4, LineSpacing = 4, Margin = new Thickness(0, 8, 0, 0) };
            foreach (var c in cultivos.Take(2)) fila.Children.Add(UiDron.Badge(c.Nombre, "#FFF3E0", "#F16C07"));
            if (cultivos.Count > 2)
            {
                var mas = UiDron.T($"+{cultivos.Count - 2}", 12, UiDron.Muted, envolver: false);
                mas.VerticalAlignment = VerticalAlignment.Center;
                fila.Children.Add(mas);
            }
            panel.Children.Add(fila);
        }

        return UiDron.Card(panel, null, () => Abrir(epa));
    }

    private static TextBlock Titulo(string texto, double abajo)
    {
        var t = UiDron.T(texto, 16, UiDron.Texto, FontWeight.SemiBold);
        t.Margin = new Thickness(0, 0, 0, abajo);
        return t;
    }

    private static Control TituloConIcono(string icono, string color, string texto)
    {
        var fila = UiDron.Fila(8, UiDron.I(icono, color, 16), UiDron.T(texto, 16, UiDron.Texto, FontWeight.SemiBold, false));
        fila.Margin = new Thickness(0, 0, 0, 8);
        return fila;
    }

    private static TextBlock Parrafo(string? texto) => UiDron.T(texto ?? string.Empty, 14, UiDron.Texto);

    private static Control Tarjeta(params Control[] hijos)
    {
        var panel = new StackPanel();
        foreach (var h in hijos) panel.Children.Add(h);
        return UiDron.Card(panel);
    }

    private void PintarDetalle(EpaWiki epa)
    {
        var cabecera = UiDron.Cabecera(epa.Nombre, UiEpa.Etiqueta(epa.TipoEpa), Volver);
        cabecera.Margin = new Thickness(0, 0, 0, 24);
        raiz.Children.Add(cabecera);

        var principal = new StackPanel { Spacing = 16 };

        var tipo = UiDron.Fila(8, UiEpa.CajaIcono(epa.TipoEpa), UiEpa.Insignia(epa.TipoEpa));
        tipo.Margin = new Thickness(0, 0, 0, 12);
        principal.Children.Add(Tarjeta(tipo, Titulo("Descripción", 8), Parrafo(epa.Descripcion)));
        principal.Children.Add(Tarjeta(TituloConIcono("CircleExclamationPoint", "#F16C07", "Síntomas"), Parrafo(epa.Sintomas)));
        principal.Children.Add(Tarjeta(TituloConIcono(Ico.CheckCirculo, "#10B981", "Manejo y control"), Parrafo(epa.ManejoYControl)));

        var fotos = UiEpa.FotosDe(epa);
        if (fotos.Count > 0)
        {
            var celdas = new List<Control>();
            for (var i = 0; i < fotos.Count; i++)
            {
                var url = fotos[i];
                var foto = UiEpa.FotoEpa(url);
                foto.Cursor = new Cursor(StandardCursorType.Hand);
                ToolTip.SetTip(foto, $"{epa.Nombre} — foto {i + 1}");
                foto.SizeChanged += (_, e) =>
                {
                    if (Math.Abs(e.NewSize.Width - foto.Height) > 0.5) foto.Height = e.NewSize.Width;
                };
                foto.PointerReleased += (_, e) =>
                {
                    if (e.InitialPressMouseButton == MouseButton.Left) _ = AbrirEnNavegadorAsync(url);
                };
                celdas.Add(foto);
            }
            principal.Children.Add(Tarjeta(Titulo($"Fotos ({fotos.Count})", 12), UiDron.Rejilla(3, 8, celdas)));
        }

        var lateral = new StackPanel { Spacing = 16 };

        var meses = new UniformGrid { Columns = 6, Margin = new Thickness(-2) };
        var activos = UiEpa.Meses(epa).ToHashSet();
        for (var i = 0; i < 12; i++)
        {
            var activo = activos.Contains(i + 1);
            var inicial = UiDron.T(InicialesMeses[i], 12, activo ? "#FFFFFF" : UiDron.Muted, FontWeight.Medium, false);
            inicial.HorizontalAlignment = HorizontalAlignment.Center;
            inicial.VerticalAlignment = VerticalAlignment.Center;
            var celda = new Border
            {
                Background = UiDron.C(activo ? UiDron.Primario : UiDron.MutedFondo),
                CornerRadius = new CornerRadius(6),
                Margin = new Thickness(2),
                Child = inicial,
            };
            ToolTip.SetTip(celda, $"Mes {i + 1}");
            celda.SizeChanged += (_, e) =>
            {
                if (Math.Abs(e.NewSize.Width - celda.Height) > 0.5) celda.Height = e.NewSize.Width;
            };
            meses.Children.Add(celda);
        }
        var estacionalidad = new StackPanel();
        estacionalidad.Children.Add(Titulo("Estacionalidad", 12));
        estacionalidad.Children.Add(meses);
        var temporadas = UiEpa.Temporadas(epa);
        if (temporadas.Count > 0)
        {
            var fila = new WrapPanel { ItemSpacing = 4, LineSpacing = 4, Margin = new Thickness(0, 12, 0, 0) };
            foreach (var t in temporadas) fila.Children.Add(UiDron.Badge(t, "#DBEAFE", "#1D4ED8"));
            estacionalidad.Children.Add(fila);
        }
        if (!string.IsNullOrWhiteSpace(epa.NotasEstacionalidad))
        {
            var notas = UiDron.T(epa.NotasEstacionalidad, 12, UiDron.Muted);
            notas.Margin = new Thickness(0, 12, 0, 0);
            estacionalidad.Children.Add(notas);
        }
        lateral.Children.Add(UiDron.Card(estacionalidad));

        var cultivos = UiEpa.Cultivos(epa);
        if (cultivos.Count > 0)
        {
            var fila = new WrapPanel { ItemSpacing = 4, LineSpacing = 4 };
            foreach (var c in cultivos) fila.Children.Add(UiDron.Badge(c.Nombre, "#FFF3E0", "#F16C07"));
            lateral.Children.Add(Tarjeta(Titulo("Cultivos susceptibles", 8), fila));
        }

        var etiquetas = UiEpa.EtiquetasVisibles(epa);
        if (etiquetas.Count > 0)
        {
            var fila = new WrapPanel { ItemSpacing = 4, LineSpacing = 4 };
            foreach (var e in etiquetas) fila.Children.Add(UiEpa.Etiqueta(e, 8));
            lateral.Children.Add(Tarjeta(Titulo("Etiquetas", 8), fila));
        }

        var todas = UiEpa.Etiquetas(epa);
        if (todas.Contains("AgroVisión"))
        {
            var fuente = "Fuente: AgroVisión — SENA, Análisis y Desarrollo de Software, ficha 3225853.";
            if (todas.Contains("Sin avalar")) fuente += " Esta ficha aún no la revisa un agrónomo: tómala como información de apoyo.";
            lateral.Children.Add(UiDron.T(fuente, 12, UiDron.Muted));
        }

        var reportar = UiDron.Btn("Reportar como incidencia", "outline", Ico.Alerta, clic: () => abrir?.Invoke("incidencias"));
        reportar.HorizontalAlignment = HorizontalAlignment.Stretch;
        reportar.HorizontalContentAlignment = HorizontalAlignment.Center;
        lateral.Children.Add(reportar);

        var columnas = new Grid { ColumnDefinitions = new ColumnDefinitions("2*,16,*") };
        columnas.Children.Add(principal);
        Grid.SetColumn(lateral, 2);
        columnas.Children.Add(lateral);
        raiz.Children.Add(columnas);
    }

    private async Task AbrirEnNavegadorAsync(string url)
    {
        var resuelta = UiEpa.UrlFoto(url);
        if (!Uri.TryCreate(resuelta, UriKind.Absolute, out var uri) || TopLevel.GetTopLevel(this) is not { } ventana) return;
        try
        {
            await ventana.Launcher.LaunchUriAsync(uri);
        }
        catch (Exception)
        {
        }
    }
}
