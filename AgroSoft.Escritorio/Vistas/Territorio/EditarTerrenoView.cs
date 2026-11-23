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

public class EditarTerrenoView : UserControl
{
    private const string ColorEditando = "#FACC15";

    private readonly Action<Control> navegar;
    private readonly bool esSublote;
    private readonly int objetivoId;
    private readonly StackPanel raiz = new() { Spacing = 16 };
    private readonly MapaSatelital mapa = new() { Height = 520 };
    private readonly TextBox txtNombre = UiTerreno.Texto();
    private readonly TextBox txtDescripcion = UiTerreno.Texto("Descripción breve");
    private readonly TextBlock lblHa = UiDron.T("—", 14, UiDron.Texto, FontWeight.SemiBold);
    private readonly TextBlock lblM2 = UiDron.T("—", 11, UiDron.Muted);
    private readonly TextBlock lblEsquinas = UiDron.T("0", 14, UiDron.Texto, FontWeight.SemiBold);
    private readonly TextBlock lblAntes = UiDron.T(string.Empty, 11, "#B45309");
    private readonly TextBlock lblError = UiDron.T(string.Empty, 12, "#B91C1C");
    private Button? btnGuardar;
    private Button? btnDeshacer;
    private Button? btnCancelar;

    private List<Lote> lotes = new();
    private List<SubLote> sublotes = new();
    private List<Punto> original = new();
    private List<Punto> vertices = new();
    private double areaOriginalHa;
    private bool guardando;

    public EditarTerrenoView(Action<Control> navegar, bool esSublote, int id)
    {
        this.navegar = navegar;
        this.esSublote = esSublote;
        objetivoId = id;
        Content = raiz;
        raiz.Children.Add(UiDron.Cabecera(esSublote ? "Editar sublote" : "Editar lote", "Cargando...", Volver));
        mapa.ColorEditable = ColorEditando;
        mapa.EditableCambio += nuevos =>
        {
            vertices = nuevos;
            ActualizarDatos();
        };

        if (SesionActual.Usuario?.Puede(PermisosTerreno.GestionarLotes) != true)
        {
            Avalonia.Threading.Dispatcher.UIThread.Post(Volver);
            return;
        }
        _ = CargarAsync();
    }

    private void Volver() => navegar(new LotesView(navegar));

    private async Task CargarAsync()
    {
        var (l, s, _) = await TerritorioService.CargarTodoAsync();
        lotes = l;
        sublotes = s;
        Pintar();
    }

    private void Pintar()
    {
        raiz.Children.Clear();
        string nombre;
        string? descripcion;
        int? loteId;
        if (esSublote)
        {
            var sub = sublotes.FirstOrDefault(x => x.Id == objetivoId);
            nombre = sub?.Nombre ?? string.Empty;
            descripcion = sub?.Descripcion;
            original = sub?.Vertices ?? new List<Punto>();
            areaOriginalHa = sub?.AreaHa ?? 0;
            loteId = sub?.LoteId;
            if (sub == null) loteId = null;
        }
        else
        {
            var lote = lotes.FirstOrDefault(x => x.Id == objetivoId);
            nombre = lote?.Nombre ?? string.Empty;
            descripcion = lote?.Descripcion;
            original = lote?.Vertices ?? new List<Punto>();
            areaOriginalHa = lote?.AreaHa ?? 0;
            loteId = lote?.Id;
        }
        var lotePadre = lotes.FirstOrDefault(x => x.Id == loteId);
        var encontrado = loteId != null && (esSublote ? sublotes.Any(x => x.Id == objetivoId) : lotePadre != null);

        var subtitulo = !encontrado ? string.Empty : esSublote && lotePadre != null ? $"{lotePadre.Nombre} / {nombre}" : nombre;
        raiz.Children.Add(UiDron.Cabecera(esSublote ? "Editar sublote" : "Editar lote", subtitulo, Volver));

        if (!encontrado)
        {
            raiz.Children.Add(UiDron.Aviso($"No se encontró ese {(esSublote ? "sublote" : "lote")} o no tienes acceso a él."));
            return;
        }

        txtNombre.Text = nombre;
        txtDescripcion.Text = descripcion ?? string.Empty;
        vertices = original.Select(p => new Punto(p.Lat, p.Lng)).ToList();

        var referencias = esSublote
            ? sublotes.Where(x => x.LoteId == loteId && x.Id != objetivoId).ToList()
            : sublotes.Where(x => x.LoteId == objetivoId).ToList();
        mapa.Poligonos.Clear();
        if (esSublote && lotePadre != null)
        {
            mapa.Poligonos.Add(new CapaPoligono { Vertices = lotePadre.Vertices, Color = "#FFFFFF", Opacidad = 0.05, Grosor = 2, ZIndex = 1 });
        }
        foreach (var r in referencias.Where(x => x.Vertices.Count >= 3))
        {
            mapa.Poligonos.Add(new CapaPoligono { Vertices = r.Vertices, Color = "#93C5FD", Opacidad = 0.15, Grosor = 1, ZIndex = 2 });
        }
        mapa.FijarEditable(vertices);
        mapa.AjustarVista(original.Concat(esSublote && lotePadre != null ? lotePadre.Vertices : new List<Punto>()).ToList());

        var cabeceraMapa = UiDron.Fila(8, UiDron.I(Ico.Lapiz, UiDron.Primario, 13),
            UiDron.T($"Mueve las esquinas para cuadrar el {(esSublote ? "sublote" : "lote")}", 13, UiDron.Texto, FontWeight.SemiBold));
        var ayudas = new StackPanel { Spacing = 2, Margin = new Thickness(12, 8) };
        ayudas.Children.Add(UiDron.T("• Arrastra los puntos blancos grandes para mover una esquina.", 11, UiDron.Muted));
        ayudas.Children.Add(UiDron.T("• Arrastra los puntos pequeños del medio de cada borde para agregar una esquina nueva.", 11, UiDron.Muted));
        ayudas.Children.Add(UiDron.T("• Haz clic derecho sobre una esquina para borrarla (mínimo 3).", 11, UiDron.Muted));
        if (esSublote) ayudas.Children.Add(UiDron.T("• La línea blanca es el borde del lote y las azules son los otros sublotes.", 11, UiDron.Muted));

        var panelMapa = new StackPanel();
        panelMapa.Children.Add(UiTerreno.Encabezado(cabeceraMapa));
        panelMapa.Children.Add(MapaSatelital.ConControles(mapa));
        panelMapa.Children.Add(ayudas);
        var tarjetaMapa = UiTerreno.CardSinRelleno(panelMapa);
        tarjetaMapa.VerticalAlignment = VerticalAlignment.Top;

        var formulario = new StackPanel { Spacing = 16 };
        formulario.Children.Add(UiTerreno.Campo("Nombre", txtNombre));
        formulario.Children.Add(UiTerreno.Campo("Descripción", txtDescripcion));

        var area = new StackPanel();
        area.Children.Add(UiDron.T("Área", 11, UiDron.Muted));
        area.Children.Add(lblHa);
        area.Children.Add(lblM2);
        var esquinas = new StackPanel();
        esquinas.Children.Add(UiDron.T("Esquinas", 11, UiDron.Muted));
        esquinas.Children.Add(lblEsquinas);
        esquinas.Children.Add(lblAntes);
        formulario.Children.Add(UiDron.Rejilla(2, 12, new Control[] { area, esquinas }));
        formulario.Children.Add(lblError);

        btnGuardar = UiDron.Btn("Guardar cambios", "primary", IcoTerreno.Guardar, clic: () => _ = GuardarAsync());
        btnDeshacer = UiDron.Btn("Deshacer forma", "ghost", IcoTerreno.Reiniciar, clic: () =>
        {
            vertices = original.Select(p => new Punto(p.Lat, p.Lng)).ToList();
            mapa.FijarEditable(vertices);
            ActualizarDatos();
        });
        btnCancelar = UiDron.Btn("Cancelar", "ghost", clic: Volver);
        var botones = new WrapPanel { ItemSpacing = 8, LineSpacing = 8 };
        botones.Children.Add(btnGuardar);
        botones.Children.Add(btnDeshacer);
        botones.Children.Add(btnCancelar);
        formulario.Children.Add(botones);
        var tarjetaFormulario = UiDron.Card(formulario);
        tarjetaFormulario.VerticalAlignment = VerticalAlignment.Top;

        var cuerpo = new Grid { ColumnDefinitions = new ColumnDefinitions("3*,16,2*") };
        cuerpo.Children.Add(tarjetaMapa);
        Grid.SetColumn(tarjetaFormulario, 2);
        cuerpo.Children.Add(tarjetaFormulario);
        raiz.Children.Add(cuerpo);

        ActualizarDatos();
    }

    private bool CambioForma =>
        vertices.Count != original.Count ||
        vertices.Where((v, i) => Math.Abs(v.Lat - original[i].Lat) > 1e-12 || Math.Abs(v.Lng - original[i].Lng) > 1e-12).Any();

    private void ActualizarDatos()
    {
        var area = vertices.Count >= 3 ? Geo.AreaM2(vertices) : 0;
        lblHa.Text = $"{UiTerreno.Ha(area / 10000)} ha";
        lblM2.Text = $"{UiTerreno.M2(area)} m²";
        lblEsquinas.Text = vertices.Count.ToString();
        var cambio = CambioForma;
        lblAntes.Text = cambio ? $"Antes: {UiTerreno.Ha(areaOriginalHa)} ha" : string.Empty;
        lblAntes.IsVisible = cambio;
        if (btnGuardar != null)
        {
            btnGuardar.IsEnabled = !guardando;
            ((TextBlock)((StackPanel)btnGuardar.Content!).Children.OfType<TextBlock>().First()).Text = guardando ? "Guardando..." : "Guardar cambios";
        }
        if (btnDeshacer != null) btnDeshacer.IsEnabled = cambio && !guardando;
    }

    private async Task GuardarAsync()
    {
        lblError.Text = string.Empty;
        var nombre = txtNombre.Text?.Trim() ?? string.Empty;
        if (nombre.Length == 0)
        {
            lblError.Text = "El nombre no puede quedar vacío";
            return;
        }
        if (vertices.Count < 3)
        {
            lblError.Text = "El polígono necesita al menos 3 puntos";
            return;
        }
        guardando = true;
        ActualizarDatos();
        var r = await TerritorioService.ActualizarAsync(esSublote, objetivoId, nombre, txtDescripcion.Text?.Trim() ?? string.Empty,
            CambioForma ? vertices.ToList() : null);
        guardando = false;
        if (r.Ok)
        {
            Volver();
            return;
        }
        lblError.Text = string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudieron guardar los cambios" : r.Mensaje;
        ActualizarDatos();
    }
}
