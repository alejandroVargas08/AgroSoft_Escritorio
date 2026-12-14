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

public class MisTareasView : UserControl
{
    private static readonly string[] Grupos = { "Pendientes", "Entregadas", "Aprobadas" };
    private static readonly string[] EstadosPendientes = { "ASIGNADA", "EN_PROGRESO", "DEVUELTA" };

    private readonly StackPanel raiz = new() { Spacing = 16 };
    private readonly HashSet<int> abiertas = new();
    private readonly HashSet<int> ocupadas = new();
    private readonly DispatcherTimer reloj = new() { Interval = TimeSpan.FromSeconds(15) };
    private readonly DispatcherTimer avisoReloj = new() { Interval = TimeSpan.FromSeconds(6) };
    private List<TareaAsignada> tareas = new();
    private string pestana = "Pendientes";
    private bool cargando = true;
    private string? error;
    private string? aviso;
    private bool visible = true;
    private bool consultando;
    private bool enModal;

    public MisTareasView()
    {
        Content = raiz;
        reloj.Tick += (_, _) =>
        {
            if (!enModal && ocupadas.Count == 0) _ = CargarAsync(true);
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
        if (nuevas.Count > 0 && !enModal && ocupadas.Count == 0) _ = CargarAsync(true);
    }

    private async Task CargarAsync(bool silencioso)
    {
        if (consultando) return;
        consultando = true;
        var r = await TareasService.MisTareasAsync();
        consultando = false;
        if (r.Ok)
        {
            var nuevas = r.Dato ?? new List<TareaAsignada>();
            var cambio = cargando || error != null || Firma(nuevas) != Firma(tareas);
            tareas = nuevas;
            error = null;
            cargando = false;
            if (visible && (cambio || !silencioso)) Pintar();
            return;
        }
        if (silencioso && !cargando) return;
        error = string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudieron cargar tus tareas." : r.Mensaje;
        cargando = false;
        if (visible) Pintar();
    }

    private static string Firma(IEnumerable<TareaAsignada> lista) =>
        string.Join(",", lista.Select(t => $"{t.Id}:{t.Estado}:{t.ComentarioInstructor}:{t.FechaLimite}").OrderBy(x => x, StringComparer.Ordinal));

    private void MostrarAviso(string texto)
    {
        aviso = texto;
        avisoReloj.Stop();
        avisoReloj.Start();
    }

    private static Button BotonAccion(Button boton)
    {
        boton.HorizontalAlignment = HorizontalAlignment.Right;
        boton.HorizontalContentAlignment = HorizontalAlignment.Center;
        boton.MinWidth = 180;
        if (boton.Content is StackPanel contenido) contenido.HorizontalAlignment = HorizontalAlignment.Center;
        return boton;
    }

    private void Recargar() => _ = CargarAsync(true);

    private Window? Ventana() => TopLevel.GetTopLevel(this) as Window;

    private static string Grupo(TareaAsignada t) =>
        EstadosPendientes.Contains(t.Estado) ? "Pendientes" : t.Estado == "ENTREGADA" ? "Entregadas" : "Aprobadas";

    private static int Prioridad(TareaAsignada t) => t.Estado switch
    {
        "DEVUELTA" => 0,
        "EN_PROGRESO" => 1,
        _ => 2,
    };

    private static DateTime Fecha(string? valor) =>
        DateTime.TryParse(valor, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var f) ? f : DateTime.MaxValue;

    private List<TareaAsignada> Visibles()
    {
        var lista = tareas.Where(t => Grupo(t) == pestana);
        return pestana == "Pendientes"
            ? lista.OrderBy(Prioridad).ThenByDescending(t => t.Vencida).ThenBy(t => Fecha(t.FechaLimite)).ToList()
            : lista.OrderByDescending(t => Fecha(t.RevisadaEn ?? t.EntregadaEn)).ToList();
    }

    private void Pintar()
    {
        raiz.Children.Clear();
        var pendientes = tareas.Count(t => Grupo(t) == "Pendientes");
        raiz.Children.Add(UiDron.Cabecera(
            "Mis tareas",
            cargando ? "Actividades que te asignó tu instructor" : $"Tienes {pendientes} tarea(s) pendiente(s)",
            null));

        if (aviso != null)
        {
            raiz.Children.Add(UiDron.Aviso(aviso, "exito", icono: Ico.CheckCirculo));
        }

        if (cargando)
        {
            for (var i = 0; i < 3; i++) raiz.Children.Add(UiDron.Esqueleto(88));
            return;
        }

        if (error != null)
        {
            raiz.Children.Add(UiDron.Aviso(error + " Se volverá a intentar en unos segundos.", "error", icono: Ico.Alerta));
            if (tareas.Count == 0) return;
        }

        var titulos = Grupos.Select(g => $"{g} ({tareas.Count(t => Grupo(t) == g)})").ToArray();
        var activa = titulos[Array.IndexOf(Grupos, pestana)];
        raiz.Children.Add(UiDron.Pestanas(titulos, activa, t =>
        {
            pestana = t.Split(' ')[0];
            Pintar();
        }));

        var lista = Visibles();
        if (lista.Count == 0)
        {
            raiz.Children.Add(pestana switch
            {
                "Pendientes" => UiDron.Vacio(Ico.CheckCirculo, "Estás al día", "No tienes tareas pendientes. Cuando tu instructor te asigne una, aparecerá aquí."),
                "Entregadas" => UiDron.Vacio(Ico.Subir, "Nada en revisión", "Las tareas que entregues esperarán aquí la revisión de tu instructor."),
                _ => UiDron.Vacio(Ico.Hoja, "Aún no hay tareas aprobadas", "Cuando tu instructor apruebe una entrega la verás aquí."),
            });
            return;
        }

        var tarjetas = new StackPanel { Spacing = 12 };
        foreach (var t in lista) tarjetas.Children.Add(Tarjeta(t));
        raiz.Children.Add(tarjetas);
    }

    private Control Tarjeta(TareaAsignada t)
    {
        var abierta = abiertas.Contains(t.Id);
        var panel = new StackPanel { Spacing = 16 };

        var cabeza = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), Background = Brushes.Transparent };
        var textos = new StackPanel { Spacing = 6 };
        textos.Children.Add(UiDron.T(t.NombreActividad, 16, UiDron.Texto, FontWeight.SemiBold));
        var datos = new WrapPanel { ItemSpacing = 16, LineSpacing = 4 };
        // Como la web: aprobada dice cuándo se aprobó (verde), entregada cuándo se entregó (naranja),
        // y si no, el plazo (rojo si ya venció)
        if (t.Estado == "APROBADA" && t.RevisadaEn != null)
            datos.Children.Add(UiDron.IconoTexto(Ico.CheckCirculo, $"Aprobada {UiInicio.FechaCorta(t.RevisadaEn)}", "#047857"));
        else if (t.Estado == "ENTREGADA" && t.EntregadaEn != null)
            datos.Children.Add(UiDron.IconoTexto(Ico.Subir, $"Entregada {UiInicio.FechaCorta(t.EntregadaEn)}", "#F16C07"));
        else
        {
            var vencida = t.Vencida && EstadosPendientes.Contains(t.Estado);
            var plazo = string.IsNullOrWhiteSpace(t.FechaLimite) ? "Sin fecha límite" : $"{(vencida ? "Venció" : "Vence")} {UiInicio.FechaCorta(t.FechaLimite)}";
            datos.Children.Add(UiDron.IconoTexto(Ico.Calendario, plazo, vencida ? "#DC2626" : UiDron.Muted));
        }
        if (!string.IsNullOrWhiteSpace(t.Actividad?.Tipo)) datos.Children.Add(UiDron.IconoTexto(Ico.Hoja, Tipo(t.Actividad!)));
        if (t.AsignadoPor != null) datos.Children.Add(UiDron.IconoTexto(Ico.Info, $"Asignó {t.NombreAsignadoPor}"));
        textos.Children.Add(datos);
        cabeza.Children.Add(textos);

        var insignias = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(12, 0) };
        insignias.Children.Add(UiInicio.EstadoTarea(t.Estado));
        Grid.SetColumn(insignias, 1);
        cabeza.Children.Add(insignias);

        var flecha = UiDron.I(abierta ? Ico.Arriba : Ico.Abajo, UiDron.Muted, 18);
        flecha.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(flecha, 2);
        cabeza.Children.Add(flecha);

        UiInicio.Clic(cabeza, () =>
        {
            if (!abiertas.Remove(t.Id)) abiertas.Add(t.Id);
            Pintar();
        });
        panel.Children.Add(cabeza);

        if (abierta) panel.Children.Add(Detalle(t));
        var tarjeta = UiDron.Card(panel);
        // La web marca la vencida con el borde rojo
        if (t.Vencida && EstadosPendientes.Contains(t.Estado)) tarjeta.BorderBrush = UiDron.C("#FECACA");
        return tarjeta;
    }

    private static string Tipo(ActividadTarea a) =>
        string.IsNullOrWhiteSpace(a.Subtipo) ? Capital(a.Tipo) : $"{Capital(a.Tipo)} · {Capital(a.Subtipo)}";

    private static string Capital(string texto)
    {
        var limpio = texto.Replace('_', ' ').ToLowerInvariant();
        return limpio.Length == 0 ? limpio : char.ToUpperInvariant(limpio[0]) + limpio[1..];
    }

    private Control Detalle(TareaAsignada t)
    {
        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(new Border { Height = 1, Background = UiDron.C(UiDron.Borde) });

        if (!string.IsNullOrWhiteSpace(t.Actividad?.Descripcion)) panel.Children.Add(UiDron.T(t.Actividad!.Descripcion!, 14, UiDron.Muted));

        var datos = new List<Control>
        {
            UiDron.Dato("Asignada por", t.NombreAsignadoPor),
            UiDron.Dato("Fecha límite", UiInicio.FechaCorta(t.FechaLimite)),
            UiDron.Dato("Horas trabajadas", t.HorasTrabajadas is double h && h > 0 ? $"{UiInicio.Numero(h, 2)} h" : "—"),
        };
        if (t.EntregadaEn != null) datos.Add(UiDron.Dato("Entregada", UiDron.FechaHora(t.EntregadaEn)));
        if (t.RevisadaEn != null) datos.Add(UiDron.Dato("Revisada", UiDron.FechaHora(t.RevisadaEn)));
        panel.Children.Add(UiDron.Rejilla(datos.Count > 3 ? datos.Count : 3, 8, datos));

        if (!string.IsNullOrWhiteSpace(t.ComentarioInstructor))
        {
            // Como la web: devuelta en rojo ("Tu instructor pidió"), si no en verde
            var devuelta = t.Estado == "DEVUELTA";
            var caja = new StackPanel { Spacing = 2 };
            caja.Children.Add(UiDron.T(devuelta ? "Tu instructor pidió:" : "Comentario del instructor:", 12, devuelta ? "#B91C1C" : "#047857", FontWeight.SemiBold));
            caja.Children.Add(UiDron.T(t.ComentarioInstructor!, 12, devuelta ? "#DC2626" : "#059669"));
            panel.Children.Add(new Border
            {
                Background = UiDron.C(devuelta ? "#FEF2F2" : "#ECFDF5"),
                BorderBrush = UiDron.C(devuelta ? "#FECACA" : "#A7F3D0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12),
                Child = caja,
            });
        }

        if (!string.IsNullOrWhiteSpace(t.ComentarioAprendiz)) panel.Children.Add(UiDron.Dato("Tu comentario", t.ComentarioAprendiz!));

        var puedeSubir = EstadosPendientes.Contains(t.Estado);
        var galeria = new GaleriaEvidencias(t.Actividad?.Id ?? 0, puedeSubir);
        panel.Children.Add(galeria);

        var ocupada = ocupadas.Contains(t.Id);
        switch (t.Estado)
        {
            case "ASIGNADA":
                var iniciar = UiDron.Btn(ocupada ? "Iniciando..." : "Iniciar tarea", "primary", Ico.Play, clic: () => _ = IniciarAsync(t));
                iniciar.IsEnabled = !ocupada;
                panel.Children.Add(BotonAccion(iniciar));
                break;
            case "EN_PROGRESO":
            case "DEVUELTA":
                var entregar = UiDron.Btn(t.Estado == "DEVUELTA" ? "Volver a entregar" : "Entregar tarea", "primary", Ico.Check, clic: () => _ = EntregarAsync(t, galeria.Cantidad));
                panel.Children.Add(BotonAccion(entregar));
                break;
            case "ENTREGADA":
                panel.Children.Add(UiDron.Aviso("Entregaste esta tarea. Tu instructor la está revisando.", "info", icono: Ico.Info));
                break;
        }
        return panel;
    }

    private async Task IniciarAsync(TareaAsignada t)
    {
        if (!ocupadas.Add(t.Id)) return;
        error = null;
        Pintar();
        var r = await TareasService.IniciarAsync(t.Id);
        ocupadas.Remove(t.Id);
        if (!r.Ok)
        {
            error = string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo iniciar la tarea." : r.Mensaje;
            if (visible) Pintar();
            return;
        }
        t.Estado = "EN_PROGRESO";
        MostrarAviso($"Iniciaste \"{t.NombreActividad}\". Cuando termines, sube las fotos y entrégala.");
        if (visible) Pintar();
        Recargar();
    }

    private async Task EntregarAsync(TareaAsignada t, int fotos)
    {
        if (Ventana() is not { } ventana) return;
        enModal = true;
        var ok = await new EntregarTareaWindow(t, fotos).ShowDialog<bool>(ventana);
        enModal = false;
        if (!ok) return;
        t.Estado = "ENTREGADA";
        abiertas.Remove(t.Id);
        MostrarAviso($"Entregaste \"{t.NombreActividad}\". Te avisaremos cuando tu instructor la revise.");
        if (visible) Pintar();
        Recargar();
    }
}
