using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace AgroSoft.Escritorio.Vistas.Cultivos;

public class PanelCultivo : Border
{
    private readonly int cultivoId;
    private readonly Action alCambiar;
    private readonly Action cerrar;
    private readonly bool puedeGestionar;
    private readonly DockPanel raiz = new();
    private Cultivo? cultivo;
    private List<Cosecha> cosechas = new();
    private List<ActividadCultivo> actividades = new();
    private List<Lote> lotes = new();
    private List<SubLote> sublotes = new();
    private string pestana = "Resumen";
    private bool cargando = true;
    private string? error;

    private PanelCultivo(int cultivoId, Action alCambiar, Action cerrar)
    {
        this.cultivoId = cultivoId;
        this.alCambiar = alCambiar;
        this.cerrar = cerrar;
        puedeGestionar = SesionActual.Usuario?.Puede(PermisosCultivo.Gestionar) == true;
        Background = UiDron.C("#F8FAF7");
        BorderBrush = UiDron.C(UiDron.Borde);
        BorderThickness = new Thickness(1, 0, 0, 0);
        BoxShadow = BoxShadows.Parse("0 25 50 -12 #40000000");
        HorizontalAlignment = HorizontalAlignment.Right;
        Child = raiz;
        Pintar();
        _ = CargarAsync();
    }

    public static void Abrir(Control origen, int cultivoId, Action alCambiar)
    {
        var capa = OverlayLayer.GetOverlayLayer(origen);
        if (capa == null) return;
        var contenedor = new Grid();
        var fondo = new Border { Background = UiDron.C("#40000000") };
        contenedor.Children.Add(fondo);
        void Cerrar() => capa.Children.Remove(contenedor);
        var panel = new PanelCultivo(cultivoId, alCambiar, Cerrar);
        contenedor.Children.Add(panel);
        UiCultivo.Clic(fondo, Cerrar);
        fondo.Cursor = null;

        void Ajustar()
        {
            contenedor.Width = capa.Bounds.Width;
            contenedor.Height = capa.Bounds.Height;
            panel.Width = capa.Bounds.Width >= 1024 ? capa.Bounds.Width * 0.65 : capa.Bounds.Width >= 640 ? capa.Bounds.Width * 0.78 : capa.Bounds.Width;
        }
        Ajustar();
        capa.SizeChanged += (_, _) => Ajustar();
        capa.Children.Add(contenedor);
    }

    private async Task CargarAsync()
    {
        var tCultivo = CultivosService.ObtenerAsync(cultivoId);
        var tCosechas = CultivosService.CosechasDeCultivoAsync(cultivoId);
        var tActividades = CultivosService.ActividadesAsync(cultivoId);
        var tLotes = TerritorioService.ListarLotesAsync();
        var rCultivo = await tCultivo;
        cultivo = rCultivo.Dato;
        error = rCultivo.Ok ? null : rCultivo.Mensaje;
        var rCosechas = await tCosechas;
        cosechas = rCosechas.Dato ?? new List<Cosecha>();
        if (!rCosechas.Ok && error == null) error = rCosechas.Mensaje;
        actividades = (await tActividades).Dato ?? new List<ActividadCultivo>();
        lotes = (await tLotes).Dato ?? new List<Lote>();
        if (cultivo != null) sublotes = (await TerritorioService.SublotesDeLoteAsync(cultivo.LoteId)).Dato ?? new List<SubLote>();
        cargando = false;
        Pintar();
    }

    private string Ubicacion()
    {
        if (cultivo == null) return "—";
        var lote = lotes.FirstOrDefault(l => l.Id == cultivo.LoteId)?.Nombre ?? $"Lote #{cultivo.LoteId}";
        var sub = cultivo.SubLoteId is int id ? sublotes.FirstOrDefault(s => s.Id == id)?.Nombre : null;
        return sub != null ? $"{lote} › {sub}" : lote;
    }

    private Button BotonCerrar()
    {
        var boton = UiDron.Btn(string.Empty, "ghost", Ico.X, false, cerrar);
        boton.Padding = new Thickness(6);
        boton.VerticalAlignment = VerticalAlignment.Top;
        return boton;
    }

    private void Pintar()
    {
        raiz.Children.Clear();
        if (cargando || cultivo == null)
        {
            var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(20) };
            fila.Children.Add(UiDron.T(cargando ? "Cargando el cultivo..." : string.IsNullOrWhiteSpace(error) ? "No se encontró el cultivo." : error, 14, UiDron.Muted));
            var x = BotonCerrar();
            Grid.SetColumn(x, 1);
            fila.Children.Add(x);
            DockPanel.SetDock(fila, Dock.Top);
            raiz.Children.Add(fila);
            return;
        }

        var cabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var textos = new StackPanel { Spacing = 4 };
        var titulo = new WrapPanel { ItemSpacing = 8, LineSpacing = 4 };
        titulo.Children.Add(UiDron.T(cultivo.NombreCultivo, 18, UiDron.Texto, FontWeight.Bold, false));
        titulo.Children.Add(new Border
        {
            Background = UiDron.C("#569058"),
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(8, 2),
            VerticalAlignment = VerticalAlignment.Center,
            Child = UiDron.T(UiCultivo.EtiquetaEstado(cultivo.Estado), 11, "#FFFFFF", FontWeight.SemiBold, false),
        });
        textos.Children.Add(titulo);
        textos.Children.Add(UiDron.T($"{cultivo.TipoCultivo} · {Ubicacion()}", 14, UiDron.Muted));
        cabecera.Children.Add(textos);

        var acciones = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(12, 0, 0, 0) };
        if (puedeGestionar)
        {
            acciones.Children.Add(UiDron.Btn("Editar", "outline", IcoCultivo.Editar, clic: () => _ = EditarAsync()));
            if (cultivo.Estado == "activo") acciones.Children.Add(UiDron.Btn("Registrar cosecha", "primary", Ico.Mas, clic: () => _ = RegistrarCosechaAsync()));
        }
        acciones.Children.Add(BotonCerrar());
        Grid.SetColumn(acciones, 1);
        cabecera.Children.Add(acciones);

        var encabezado = new Border
        {
            Background = UiDron.C("#FFFFFF"),
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(20),
            Child = cabecera,
        };
        DockPanel.SetDock(encabezado, Dock.Top);
        raiz.Children.Add(encabezado);

        var pestanas = new Border
        {
            Background = UiDron.C("#FFFFFF"),
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(20, 0),
            Child = UiCultivo.Subpestanas(new[] { "Resumen", $"Cosechas ({cosechas.Count})", $"Actividades ({actividades.Count})" }, pestana, t =>
            {
                pestana = t;
                Pintar();
            }),
        };
        DockPanel.SetDock(pestanas, Dock.Top);
        raiz.Children.Add(pestanas);

        Control contenido = pestana switch
        {
            "Cosechas" => Cosechas(),
            "Actividades" => Actividades(),
            _ => Resumen(),
        };
        raiz.Children.Add(new ScrollViewer { Content = new Border { Padding = new Thickness(20), Child = contenido } });
    }

    private static Border Caja(string etiqueta, string valor, string colorValor, string? sub, string fondo, string? borde)
    {
        var panel = new StackPanel { Spacing = 2 };
        panel.Children.Add(UiDron.T(etiqueta, 12, UiDron.Muted));
        panel.Children.Add(UiDron.T(valor, 24, colorValor, FontWeight.Bold));
        if (sub != null) panel.Children.Add(UiDron.T(sub, 12, UiDron.Muted));
        return new Border
        {
            Background = UiDron.C(fondo),
            BorderBrush = borde == null ? null : UiDron.C(borde),
            BorderThickness = new Thickness(borde == null ? 0 : 1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(16),
            Child = panel,
        };
    }

    private Control Resumen()
    {
        var c = cultivo!;
        var totalKg = cosechas.Sum(h => h.CantidadKg);
        var ingreso = cosechas.Sum(h => h.CantidadKg * h.PrecioSugeridoKg);
        var costo = c.CostoTotal > 0 ? c.CostoTotal : c.CostoEstimado ?? 0;
        double? retorno = costo > 0 ? Math.Round((ingreso - costo) / costo * 100) : null;
        var rendimiento = retorno is double r && ingreso > 0 ? $"{r:0}%" : "—";
        var costoMostrado = c.CostoTotal > 0 ? UiCultivo.Pesos(c.CostoTotal)
            : c.CostoEstimado is double e && e > 0 ? $"{UiCultivo.Pesos(e)} (estimado)" : UiCultivo.Pesos(0);
        var ultima = cosechas.Select(h => h.FechaCosecha).Where(f => !string.IsNullOrEmpty(f)).OrderBy(f => f).LastOrDefault();
        var plural = cosechas.Count != 1 ? "s" : string.Empty;

        var panel = new StackPanel { Spacing = 16 };
        panel.Children.Add(UiDron.Rejilla(3, 12, new Control[]
        {
            Caja("Total cosechado", $"{UiCultivo.Numero(totalKg, 2)} kg", UiDron.Primario, $"{cosechas.Count} cosecha{plural} registrada{plural}", "#0D2D7A3E", "#262D7A3E"),
            Caja("Ingreso estimado", ingreso > 0 ? UiCultivo.Pesos(ingreso) : "—", "#059669", "Precio de venta referencial", "#ECFDF5", "#D1FAE5"),
            Caja("Rendimiento", rendimiento, UiDron.Texto, "Retorno sobre inversión", UiDron.MutedFondo, null),
        }));

        var info = new StackPanel { Spacing = 8 };
        info.Children.Add(new TextBlock
        {
            Text = "INFORMACIÓN DEL CULTIVO",
            FontSize = 12,
            FontWeight = FontWeight.SemiBold,
            Foreground = UiDron.Tc(UiDron.Muted),
        });
        var datos = new (string, string)[]
        {
            ("Categoría", c.TipoCultivo),
            ("Estado", UiCultivo.EtiquetaEstado(c.Estado)),
            ("Ubicación", Ubicacion()),
            ("Costo total", costoMostrado),
            ("Fecha de siembra", UiCultivo.Fecha(c.FechaSiembra)),
            ("Fecha de fin", UiCultivo.Fecha(c.FechaFinalizacion)),
            ("Última cosecha", ultima != null ? UiCultivo.Fecha(ultima) : "Sin cosechas"),
            ("Cosechas registradas", cosechas.Count.ToString()),
        };
        info.Children.Add(UiDron.Rejilla(2, 8, datos.Select(d =>
        {
            var caja = new StackPanel { Spacing = 2 };
            caja.Children.Add(UiDron.T(d.Item1, 12, UiDron.Muted));
            caja.Children.Add(UiDron.T(d.Item2, 14, UiDron.Texto, FontWeight.SemiBold));
            return (Control)new Border { Background = UiDron.C(UiDron.MutedFondo), CornerRadius = new CornerRadius(12), Padding = new Thickness(12), Child = caja };
        })));
        panel.Children.Add(info);
        return panel;
    }

    private Control Cosechas()
    {
        var c = cultivo!;
        var puedeRegistrar = puedeGestionar && c.Estado == "activo";
        var panel = new StackPanel { Spacing = 12 };
        var cabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        cabecera.Children.Add(UiDron.T("Cosechas registradas", 14, UiDron.Texto, FontWeight.SemiBold));
        if (puedeRegistrar)
        {
            var boton = UiDron.Btn("Registrar cosecha", "primary", Ico.Mas, clic: () => _ = RegistrarCosechaAsync());
            Grid.SetColumn(boton, 1);
            cabecera.Children.Add(boton);
        }
        panel.Children.Add(cabecera);

        if (cosechas.Count == 0)
        {
            panel.Children.Add(UiCultivo.Vacio(IcoCultivo.Recorte, "Sin cosechas registradas", "Este cultivo todavía no tiene registros de cosecha.",
                puedeRegistrar ? UiDron.Btn("Registrar primera cosecha", "primary", Ico.Mas, true, () => _ = RegistrarCosechaAsync()) : null, true));
            return panel;
        }

        var filas = cosechas
            .OrderByDescending(h => h.FechaCosecha ?? string.Empty)
            .Select(h => new Control[]
            {
                UiCultivo.Celda(UiCultivo.Fecha(h.FechaCosecha), UiDron.Texto),
                UiCultivo.Celda(UiCultivo.Numero(h.Cantidad ?? h.CantidadKg, 2), UiDron.Texto, FontWeight.Bold),
                UiCultivo.Celda(UiCultivo.Unidad(h.Unidad)),
                UiCultivo.Calidad(h.Calidad),
                UiCultivo.Celda(string.IsNullOrWhiteSpace(h.Responsable) ? "—" : h.Responsable),
                UiCultivo.Celda(string.IsNullOrWhiteSpace(h.Destino) ? "—" : h.Destino),
                UiCultivo.Celda(string.IsNullOrWhiteSpace(h.Observaciones) ? "—" : h.Observaciones, max: 160),
            })
            .ToList();
        var pie = new Control[]
        {
            UiCultivo.Celda("Total", UiDron.Primario, FontWeight.Bold),
            UiCultivo.Celda(UiCultivo.Numero(cosechas.Sum(h => h.CantidadKg), 2), UiDron.Primario, FontWeight.Bold),
            UiCultivo.Celda("kg", UiDron.Primario),
        };
        panel.Children.Add(UiCultivo.Tabla(
            new[] { "Fecha", "Cantidad", "Unidad", "Calidad", "Responsable", "Destino", "Observaciones" },
            "Auto,Auto,Auto,Auto,Auto,Auto,*", filas, pie, 12));
        return panel;
    }

    private Control Actividades()
    {
        if (actividades.Count == 0)
        {
            return UiCultivo.Vacio(IcoCultivo.Tareas, "Sin actividades asociadas", "No hay actividades registradas para este cultivo.", punteado: true);
        }
        var lista = new StackPanel { Spacing = 8 };
        foreach (var a in actividades)
        {
            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
            grid.Children.Add(new Border
            {
                Background = UiDron.C(UiCultivo.IconoFondo),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(6),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 12, 0),
                Child = UiDron.I(IcoCultivo.Tareas, UiDron.Primario, 14),
            });
            var textos = new StackPanel();
            textos.Children.Add(UiDron.T(a.Tipo, 14, UiDron.Texto, FontWeight.SemiBold));
            textos.Children.Add(UiDron.T($"{(string.IsNullOrWhiteSpace(a.Subtipo) ? string.Empty : a.Subtipo + " · ")}{UiCultivo.Fecha(a.Fecha)}", 12, UiDron.Muted, envolver: false));
            Grid.SetColumn(textos, 1);
            grid.Children.Add(textos);
            var estado = UiCultivo.Estado(a.Estado);
            estado.Margin = new Thickness(12, 0, 0, 0);
            Grid.SetColumn(estado, 2);
            grid.Children.Add(estado);
            lista.Children.Add(new Border { Background = UiDron.C(UiDron.MutedFondo), CornerRadius = new CornerRadius(12), Padding = new Thickness(12), Child = grid });
        }
        return lista;
    }

    private Window? Ventana() => TopLevel.GetTopLevel(this) as Window;

    private async Task EditarAsync()
    {
        if (cultivo == null || Ventana() is not Window ventana) return;
        var guardado = await new CultivoFormWindow(lotes, cultivo).ShowDialog<bool>(ventana);
        if (!guardado) return;
        await RecargarAsync();
    }

    private async Task RegistrarCosechaAsync()
    {
        if (cultivo == null || Ventana() is not Window ventana) return;
        var guardado = await new RegistrarCosechaWindow(cultivo, new List<Cultivo>()).ShowDialog<bool>(ventana);
        if (!guardado) return;
        await RecargarAsync();
    }

    private async Task RecargarAsync()
    {
        await CargarAsync();
        Dispatcher.UIThread.Post(alCambiar);
    }
}
