using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Drones;
using AgroSoft.Escritorio.Vistas.Inicio;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace AgroSoft.Escritorio.Vistas.Tareas;

public class PorRevisarView : UserControl
{
    private readonly StackPanel raiz = new() { Spacing = 16 };
    private readonly HashSet<int> abiertas = new();
    private readonly DispatcherTimer reloj = new() { Interval = TimeSpan.FromSeconds(15) };
    private readonly DispatcherTimer avisoReloj = new() { Interval = TimeSpan.FromSeconds(6) };
    private List<TareaAsignada> entregas = new();
    private bool cargando = true;
    private bool consultando;
    private bool enModal;
    private string? error;
    private string? aviso;
    private bool visible = true;

    public PorRevisarView()
    {
        Content = raiz;
        reloj.Tick += (_, _) =>
        {
            if (!enModal) _ = CargarAsync(true);
        };
        avisoReloj.Tick += (_, _) =>
        {
            avisoReloj.Stop();
            aviso = null;
            if (visible) Pintar();
        };
        AttachedToVisualTree += (_, _) =>
        {
            visible = true;
            reloj.Start();
            AvisosEnVivo.Nuevas -= AlLlegarAvisos;
            AvisosEnVivo.Nuevas += AlLlegarAvisos;
        };
        DetachedFromVisualTree += (_, _) =>
        {
            visible = false;
            reloj.Stop();
            AvisosEnVivo.Nuevas -= AlLlegarAvisos;
            avisoReloj.Stop();
        };
        Pintar();
        _ = CargarAsync(false);
    }

    private void AlLlegarAvisos(List<Notificacion> nuevas)
    {
        if (nuevas.Count > 0 && !enModal) _ = CargarAsync(true);
    }

    private async Task CargarAsync(bool silencioso)
    {
        if (consultando) return;
        consultando = true;
        var r = await TareasService.PorRevisarAsync();
        consultando = false;
        if (r.Ok)
        {
            var nuevas = r.Dato ?? new List<TareaAsignada>();
            var cambio = cargando || error != null || Firma(nuevas) != Firma(entregas);
            entregas = nuevas;
            error = null;
            cargando = false;
            abiertas.IntersectWith(entregas.Select(e => e.Id));
            if (visible && (cambio || !silencioso)) Pintar();
            return;
        }
        if (silencioso && !cargando) return;
        error = string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudieron cargar las entregas." : r.Mensaje;
        cargando = false;
        if (visible) Pintar();
    }

    private static string Firma(IEnumerable<TareaAsignada> lista) =>
        string.Join(",", lista.Select(e => $"{e.Id}:{e.Estado}:{e.EntregadaEn}").OrderBy(x => x, StringComparer.Ordinal));

    private void Recargar() => _ = CargarAsync(true);

    private Window? Ventana() => TopLevel.GetTopLevel(this) as Window;

    private static DateTime Fecha(string? valor) =>
        DateTime.TryParse(valor, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var f) ? f : DateTime.MaxValue;

    private void Pintar()
    {
        raiz.Children.Clear();
        var subtitulo = cargando
            ? "Entregas de tus aprendices pendientes de revisión"
            : entregas.Count == 0 ? "No hay entregas esperando revisión" : $"{entregas.Count} entrega(s) esperan tu revisión";
        raiz.Children.Add(UiDron.Cabecera("Por revisar", subtitulo, null));

        if (aviso != null)
        {
            raiz.Children.Add(UiDron.Aviso(aviso, "exito", icono: Ico.CheckCirculo));
        }

        if (cargando)
        {
            for (var i = 0; i < 3; i++) raiz.Children.Add(UiDron.Esqueleto(80));
            return;
        }

        if (error != null)
        {
            raiz.Children.Add(UiDron.Aviso(error + " Se volverá a intentar en unos segundos.", "error", icono: Ico.Alerta));
            if (entregas.Count == 0) return;
        }

        if (entregas.Count == 0)
        {
            raiz.Children.Add(UiDron.Vacio(Ico.CheckCirculo, "Todo revisado", "Cuando un aprendiz entregue una tarea aparecerá aquí. La lista se actualiza sola."));
            return;
        }

        var tarjetas = new StackPanel { Spacing = 12 };
        foreach (var e in entregas.OrderByDescending(x => x.Vencida).ThenBy(x => Fecha(x.EntregadaEn))) tarjetas.Children.Add(Tarjeta(e));
        raiz.Children.Add(tarjetas);
    }

    private static Control Iniciales(TareaAsignada e)
    {
        var nombre = e.Aprendiz?.Nombre ?? string.Empty;
        var apellido = e.Aprendiz?.Apellido ?? string.Empty;
        var letras = $"{(nombre.Length > 0 ? nombre[0] : 'A')}{(apellido.Length > 0 ? apellido[0].ToString() : string.Empty)}".ToUpperInvariant();
        var texto = UiDron.T(letras, 14, UiDron.Primario, FontWeight.Bold, false);
        texto.HorizontalAlignment = HorizontalAlignment.Center;
        texto.VerticalAlignment = VerticalAlignment.Center;
        return new Border
        {
            Width = 40,
            Height = 40,
            CornerRadius = new CornerRadius(20),
            Background = UiDron.C(UiDron.MutedFondo),
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 0, 12, 0),
            Child = texto,
        };
    }

    private Control Tarjeta(TareaAsignada e)
    {
        var abierta = abiertas.Contains(e.Id);
        var panel = new StackPanel { Spacing = 16 };

        var cabeza = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto"), Background = Brushes.Transparent };
        cabeza.Children.Add(Iniciales(e));

        var textos = new StackPanel { Spacing = 4 };
        textos.Children.Add(UiDron.T(e.NombreAprendiz, 15, UiDron.Texto, FontWeight.SemiBold));
        textos.Children.Add(UiDron.T(e.NombreActividad, 14, UiDron.Muted));
        var datos = new WrapPanel { ItemSpacing = 16, LineSpacing = 4 };
        if (e.EntregadaEn != null) datos.Children.Add(UiDron.IconoTexto(Ico.Subir, $"Entregó {UiInicio.HaceCuanto(e.EntregadaEn).ToLowerInvariant()}"));
        if (e.HorasTrabajadas is double h && h > 0) datos.Children.Add(UiDron.IconoTexto(Ico.Calendario, $"{UiInicio.Numero(h, 2)} h trabajadas"));
        datos.Children.Add(UiDron.IconoTexto(Ico.Calendario, $"Límite {UiInicio.FechaCorta(e.FechaLimite)}", e.Vencida ? "#B91C1C" : UiDron.Muted));
        textos.Children.Add(datos);
        Grid.SetColumn(textos, 1);
        cabeza.Children.Add(textos);

        var insignias = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(12, 0) };
        if (e.Vencida) insignias.Children.Add(UiDron.Badge("Entregó tarde", "#FEE2E2", "#B91C1C", Ico.Alerta));
        insignias.Children.Add(UiInicio.EstadoTarea(e.Estado));
        Grid.SetColumn(insignias, 2);
        cabeza.Children.Add(insignias);

        var flecha = UiDron.I(abierta ? Ico.Arriba : Ico.Abajo, UiDron.Muted, 18);
        flecha.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(flecha, 3);
        cabeza.Children.Add(flecha);

        UiInicio.Clic(cabeza, () =>
        {
            if (!abiertas.Remove(e.Id)) abiertas.Add(e.Id);
            Pintar();
        });
        panel.Children.Add(cabeza);

        if (abierta) panel.Children.Add(Detalle(e));
        return UiDron.Card(panel);
    }

    private Control Detalle(TareaAsignada e)
    {
        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(new Border { Height = 1, Background = UiDron.C(UiDron.Borde) });

        if (!string.IsNullOrWhiteSpace(e.Actividad?.Descripcion)) panel.Children.Add(UiDron.T(e.Actividad!.Descripcion!, 14, UiDron.Muted));

        panel.Children.Add(UiDron.Rejilla(3, 8, new Control[]
        {
            UiDron.Dato("Entregada", UiDron.FechaHora(e.EntregadaEn)),
            UiDron.Dato("Horas trabajadas", e.HorasTrabajadas is double h && h > 0 ? $"{UiInicio.Numero(h, 2)} h" : "—"),
            UiDron.Dato("Fecha límite", UiInicio.FechaCorta(e.FechaLimite)),
        }));

        panel.Children.Add(string.IsNullOrWhiteSpace(e.ComentarioAprendiz)
            ? UiDron.T("El aprendiz no dejó comentario.", 13, UiDron.Muted)
            : UiDron.Dato("Comentario del aprendiz", e.ComentarioAprendiz!));

        panel.Children.Add(new GaleriaEvidencias(e.Actividad?.Id ?? 0, false));

        var acciones = new Grid { ColumnDefinitions = new ColumnDefinitions("*,12,*"), HorizontalAlignment = HorizontalAlignment.Right, Width = 340 };
        var devolver = BotonAccion(UiDron.Btn("Devolver", "outline", Ico.X, clic: () => _ = RevisarAsync(e, false)));
        var aprobar = BotonAccion(UiDron.Btn("Aprobar", "primary", Ico.Check, clic: () => _ = RevisarAsync(e, true)));
        acciones.Children.Add(devolver);
        Grid.SetColumn(aprobar, 2);
        acciones.Children.Add(aprobar);
        panel.Children.Add(acciones);
        return panel;
    }

    private static Button BotonAccion(Button boton)
    {
        boton.HorizontalAlignment = HorizontalAlignment.Stretch;
        boton.HorizontalContentAlignment = HorizontalAlignment.Center;
        if (boton.Content is StackPanel contenido) contenido.HorizontalAlignment = HorizontalAlignment.Center;
        return boton;
    }

    private void MostrarAviso(string texto)
    {
        aviso = texto;
        avisoReloj.Stop();
        avisoReloj.Start();
    }

    private async Task RevisarAsync(TareaAsignada e, bool aprobar)
    {
        if (Ventana() is not { } ventana) return;
        enModal = true;
        var ok = await new RevisarEntregaWindow(e, aprobar).ShowDialog<bool>(ventana);
        enModal = false;
        if (!ok) return;
        entregas.RemoveAll(x => x.Id == e.Id);
        abiertas.Remove(e.Id);
        MostrarAviso(aprobar
            ? $"Aprobaste la entrega de {e.NombreAprendiz}."
            : $"Devolviste la entrega a {e.NombreAprendiz}. Podrá corregirla y volver a entregar.");
        if (visible) Pintar();
        Recargar();
    }
}
