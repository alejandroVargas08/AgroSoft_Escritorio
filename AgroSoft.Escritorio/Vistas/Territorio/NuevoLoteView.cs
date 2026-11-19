using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Drones;
using AgroSoft.Escritorio.Vistas.Mapas;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Territorio;

public class NuevoLoteView : UserControl
{
    private const string ColorNuevo = "#F59E0B";
    private const string ColorPadre = "#2D7A3E";
    private const double AreaMaximaM2 = 5_000_000;

    private readonly Action<Control> navegar;
    private readonly List<Punto> vertices = new();
    private readonly MapaSatelital mapa = new() { Height = 520 };
    private readonly TextBlock titulo = UiDron.T("Nuevo Lote", 20, UiDron.Texto, FontWeight.Bold);
    private readonly Border panelError;
    private readonly TextBlock lblError = UiDron.T(string.Empty, 14, "#B91C1C");
    private readonly ComboBox cmbTipo = UiTerreno.Combo();
    private readonly ComboBox cmbPadre = UiTerreno.Combo();
    private readonly ComboBox cmbFicha = UiTerreno.Combo();
    private readonly StackPanel campoPadre;
    private readonly StackPanel campoFicha;
    private readonly TextBlock ayudaSublote = UiDron.T("El sublote tiene la misma visibilidad que su lote padre.", 12, UiDron.Muted);
    private readonly TextBox txtNombre = UiTerreno.Texto("Ej: Lote C - Oriente");
    private readonly TextBox txtDescripcion = UiTerreno.Texto("Descripción breve");
    private readonly TextBlock lblHa = UiDron.T("—", 14);
    private readonly TextBlock lblM2 = UiDron.T("—", 14);
    private readonly TextBlock lblEsquinas = UiDron.T("Esquinas marcadas: 0", 13, UiDron.Texto, FontWeight.SemiBold);
    private readonly Button btnGuardar;
    private readonly Button btnDeshacer;
    private readonly Button btnLimpiar;
    private List<Lote> lotes = new();
    private bool enviando;

    private bool EsSublote => cmbTipo.SelectedIndex == 1;

    public NuevoLoteView(Action<Control> navegar)
    {
        this.navegar = navegar;

        var raiz = new StackPanel { Spacing = 16 };
        var atras = UiDron.Cabecera("Nuevo Lote", string.Empty, Volver);
        ((StackPanel)((Grid)atras).Children.OfType<StackPanel>().First()).Children[0] = titulo;
        raiz.Children.Add(atras);

        panelError = new Border
        {
            Background = UiDron.C("#FEF2F2"),
            BorderBrush = UiDron.C("#FECACA"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12),
            IsVisible = false,
            Child = lblError,
        };

        cmbTipo.Items.Add(UiTerreno.Opcion("Lote principal", "plot"));
        cmbTipo.Items.Add(UiTerreno.Opcion("Sublote", "subplot"));
        cmbTipo.SelectedIndex = 0;
        cmbTipo.SelectionChanged += (_, _) => Actualizar();

        cmbPadre.Items.Add(UiTerreno.Opcion("Seleccionar...", null));
        cmbPadre.SelectedIndex = 0;
        cmbPadre.SelectionChanged += (_, _) =>
        {
            var padre = Padre();
            if (padre != null && vertices.Count == 0 && padre.Vertices.Count > 0) mapa.AjustarVista(padre.Vertices);
            ActualizarMapa();
        };

        cmbFicha.Items.Add(UiTerreno.Opcion("Común (lo ven todos)", null));
        cmbFicha.SelectedIndex = 0;

        campoPadre = UiTerreno.Campo("Lote padre", cmbPadre);
        campoFicha = UiTerreno.Campo("Ficha a cargo", cmbFicha);
        campoFicha.Children.Add(UiDron.T("Si eliges una ficha, solo la verán sus aprendices, sus instructores y el administrador.", 12, UiDron.Muted));

        var areas = new Grid { ColumnDefinitions = new ColumnDefinitions("*,12,*") };
        var campoHa = UiTerreno.Campo("Área (ha)", Lectura(lblHa));
        var campoM2 = UiTerreno.Campo("Área (m²)", Lectura(lblM2));
        Grid.SetColumn(campoM2, 2);
        areas.Children.Add(campoHa);
        areas.Children.Add(campoM2);

        var info = new Border
        {
            Background = UiDron.C("#FFF3E0"),
            BorderBrush = UiDron.C("#4DF16C07"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12),
        };
        var infoGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        var icoInfo = UiDron.I(Ico.Info, "#E65100", 14);
        icoInfo.VerticalAlignment = VerticalAlignment.Top;
        icoInfo.Margin = new Thickness(0, 1, 8, 0);
        infoGrid.Children.Add(icoInfo);
        var textoInfo = UiDron.T("Haz clic en el mapa sobre cada esquina del terreno, en orden (mínimo 3). El área y el centroide se calculan automáticamente.", 12, "#E65100");
        Grid.SetColumn(textoInfo, 1);
        infoGrid.Children.Add(textoInfo);
        info.Child = infoGrid;

        btnGuardar = UiDron.Btn("Guardar Lote", "primary", clic: () => _ = GuardarAsync());
        btnGuardar.HorizontalAlignment = HorizontalAlignment.Stretch;
        var botones = new Grid { ColumnDefinitions = new ColumnDefinitions("*,12,Auto"), Margin = new Thickness(0, 8, 0, 0) };
        botones.Children.Add(btnGuardar);
        var cancelar = UiDron.Btn("Cancelar", "outline", clic: Volver);
        Grid.SetColumn(cancelar, 2);
        botones.Children.Add(cancelar);

        var formulario = new StackPanel { Spacing = 16 };
        formulario.Children.Add(panelError);
        formulario.Children.Add(UiTerreno.Campo("Tipo", cmbTipo));
        formulario.Children.Add(campoPadre);
        formulario.Children.Add(campoFicha);
        formulario.Children.Add(ayudaSublote);
        formulario.Children.Add(UiTerreno.Campo("Nombre", txtNombre));
        formulario.Children.Add(UiTerreno.Campo("Descripción", txtDescripcion));
        formulario.Children.Add(areas);
        formulario.Children.Add(info);
        formulario.Children.Add(botones);
        var tarjetaFormulario = UiDron.Card(formulario);
        tarjetaFormulario.VerticalAlignment = VerticalAlignment.Top;

        btnDeshacer = UiDron.Btn("Deshacer", "outline", IcoTerreno.Deshacer, true, () =>
        {
            if (vertices.Count > 0) vertices.RemoveAt(vertices.Count - 1);
            Actualizar();
        });
        btnLimpiar = UiDron.Btn("Limpiar", "outline", Ico.Basura, true, () =>
        {
            vertices.Clear();
            Actualizar();
        });
        var cabeceraMapa = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        cabeceraMapa.Children.Add(lblEsquinas);
        var accionesMapa = UiDron.Fila(8, btnDeshacer, btnLimpiar);
        Grid.SetColumn(accionesMapa, 1);
        cabeceraMapa.Children.Add(accionesMapa);

        mapa.AlClicMapa = p =>
        {
            vertices.Add(p);
            Actualizar();
        };
        var panelMapa = new StackPanel();
        panelMapa.Children.Add(UiTerreno.Encabezado(cabeceraMapa));
        panelMapa.Children.Add(MapaSatelital.ConControles(mapa));
        var tarjetaMapa = UiTerreno.CardSinRelleno(panelMapa);
        tarjetaMapa.VerticalAlignment = VerticalAlignment.Top;

        var cuerpo = new Grid { ColumnDefinitions = new ColumnDefinitions("2*,16,3*") };
        cuerpo.Children.Add(tarjetaFormulario);
        Grid.SetColumn(tarjetaMapa, 2);
        cuerpo.Children.Add(tarjetaMapa);
        raiz.Children.Add(cuerpo);

        Content = raiz;
        Actualizar();

        if (SesionActual.Usuario?.Puede(PermisosTerreno.GestionarLotes) != true)
        {
            Avalonia.Threading.Dispatcher.UIThread.Post(Volver);
            return;
        }
        _ = CargarAsync();
    }

    private static Border Lectura(TextBlock texto) => new()
    {
        Background = UiDron.C(UiDron.MutedFondo),
        BorderBrush = UiDron.C(UiDron.Borde),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(12, 0),
        Height = 40,
        Child = texto,
    };

    private void Volver() => navegar(new LotesView(navegar));

    private async Task CargarAsync()
    {
        var rLotes = await TerritorioService.ListarLotesAsync();
        lotes = rLotes.Dato ?? new List<Lote>();
        foreach (var l in lotes) cmbPadre.Items.Add(UiTerreno.Opcion(l.Nombre, l.Id));

        var rProgramas = await TerritorioService.ProgramasAsignablesAsync();
        foreach (var p in rProgramas.Dato ?? new List<ProgramaFormacion>()) cmbFicha.Items.Add(UiTerreno.Opcion(p.Etiqueta, p.Id));
    }

    private Lote? Padre() =>
        EsSublote && cmbPadre.SelectedItem is ComboBoxItem { Tag: int id } ? lotes.FirstOrDefault(l => l.Id == id) : null;

    private double AreaM2 => Math.Round(Geo.AreaM2(vertices));

    private void Actualizar()
    {
        titulo.Text = EsSublote ? "Nuevo Sublote" : "Nuevo Lote";
        campoPadre.IsVisible = EsSublote;
        campoFicha.IsVisible = !EsSublote;
        ayudaSublote.IsVisible = EsSublote;
        ((TextBlock)((StackPanel)btnGuardar.Content!).Children.OfType<TextBlock>().First()).Text =
            enviando ? "Guardando..." : EsSublote ? "Guardar Sublote" : "Guardar Lote";
        btnGuardar.IsEnabled = !enviando;

        var area = AreaM2;
        lblHa.Text = area > 0 ? UiTerreno.Ha(area / 10000) : "—";
        lblM2.Text = area > 0 ? UiTerreno.Ha(area) : "—";
        lblEsquinas.Text = $"Esquinas marcadas: {vertices.Count}";
        btnDeshacer.IsEnabled = vertices.Count > 0;
        btnLimpiar.IsEnabled = vertices.Count > 0;
        ActualizarMapa();
    }

    private void ActualizarMapa()
    {
        mapa.Poligonos.Clear();
        mapa.Lineas.Clear();
        mapa.Circulos.Clear();
        Action<Punto> agregar = p =>
        {
            vertices.Add(p);
            Actualizar();
        };
        var padre = Padre();
        if (padre != null)
        {
            mapa.Poligonos.Add(new CapaPoligono { Vertices = padre.Vertices, Color = ColorPadre, Opacidad = 0.15, ZIndex = 1, AlClic = agregar });
        }
        if (vertices.Count >= 3)
        {
            mapa.Poligonos.Add(new CapaPoligono { Vertices = vertices.ToList(), Color = ColorNuevo, Opacidad = 0.3, ZIndex = 2, AlClic = agregar });
        }
        if (vertices.Count == 2)
        {
            mapa.ColorLineas = ColorNuevo;
            mapa.Lineas.Add(vertices.ToList());
        }
        foreach (var v in vertices) mapa.Circulos.Add(new CapaCirculo { Centro = v, RadioM = 1.5, Color = ColorNuevo });
        mapa.Refrescar();
    }

    private void MostrarError(string? mensaje)
    {
        lblError.Text = mensaje ?? string.Empty;
        panelError.IsVisible = !string.IsNullOrEmpty(mensaje);
    }

    private async Task GuardarAsync()
    {
        MostrarError(null);
        var nombre = txtNombre.Text?.Trim() ?? string.Empty;
        var padre = Padre();
        if (string.IsNullOrEmpty(nombre))
        {
            MostrarError("Escribe el nombre del terreno");
            return;
        }
        if (EsSublote && padre == null)
        {
            MostrarError("Selecciona el lote padre del sublote");
            return;
        }
        if (vertices.Count < 3)
        {
            MostrarError("Marca al menos 3 esquinas del terreno haciendo clic en el mapa");
            return;
        }
        var area = AreaM2;
        if (area <= 0)
        {
            MostrarError("El polígono no encierra un área válida");
            return;
        }
        if (area > AreaMaximaM2)
        {
            MostrarError("El terreno supera 500 ha; revisa las esquinas marcadas");
            return;
        }

        enviando = true;
        Actualizar();
        var descripcion = string.IsNullOrWhiteSpace(txtDescripcion.Text) ? null : txtDescripcion.Text.Trim();
        string? errorApi;
        if (EsSublote)
        {
            var r = await TerritorioService.CrearSubloteAsync(padre!.Id, nombre, vertices.ToList(), descripcion);
            errorApi = r.Ok ? null : r.Mensaje;
        }
        else
        {
            var ficha = cmbFicha.SelectedItem is ComboBoxItem { Tag: int id } ? id : (int?)null;
            var r = await TerritorioService.CrearLoteAsync(nombre, vertices.ToList(), descripcion, ficha);
            errorApi = r.Ok ? null : r.Mensaje;
        }
        enviando = false;
        if (errorApi == null)
        {
            Volver();
            return;
        }
        MostrarError(string.IsNullOrWhiteSpace(errorApi) ? "No se pudo guardar el lote" : errorApi);
        Actualizar();
    }
}
