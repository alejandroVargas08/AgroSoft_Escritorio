using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using AgroSoft.Escritorio.Vistas.Inicio;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Fichas;

public class AprendizDetalleWindow : VentanaModal
{
    private readonly AprendizAvance aprendiz;
    private readonly StackPanel tareas = new() { Spacing = 8 };

    public AprendizDetalleWindow(AprendizAvance aprendiz) : base(aprendiz.NombreCompleto)
    {
        this.aprendiz = aprendiz;
        Width = 680;

        string Texto(string? valor) => string.IsNullOrWhiteSpace(valor) ? "—" : valor;

        Cuerpo.Children.Add(UiDron.Rejilla(3, 8, new Control[]
        {
            UiDron.Dato("Identificación", Texto(aprendiz.Identificacion)),
            UiDron.Dato("Correo", Texto(aprendiz.Correo)),
            UiDron.Dato("Teléfono", Texto(aprendiz.Telefono)),
            UiDron.Dato("Ficha", Texto(aprendiz.IdFicha)),
            UiDron.Dato("Último ingreso", UiCultivo.Fecha(aprendiz.UltimoIngreso)),
            UiDron.Dato("Horas trabajadas", aprendiz.Horas.ToString("0.#", CultureInfo.InvariantCulture)),
        }));

        var fraccion = aprendiz.Tareas == 0 ? 0 : (double)aprendiz.Aprobadas / aprendiz.Tareas;
        var resumen = UiDron.Rejilla(4, 8, new Control[]
        {
            UiFicha.Mini("Tareas", aprendiz.Tareas.ToString()),
            UiFicha.Mini("Aprobadas", aprendiz.Aprobadas.ToString(), "#047857"),
            UiFicha.Mini("Por revisar", aprendiz.Entregadas.ToString(), aprendiz.Entregadas > 0 ? "#F16C07" : UiDron.Texto),
            UiFicha.Mini("Vencidas", aprendiz.Vencidas.ToString(), aprendiz.Vencidas > 0 ? "#B91C1C" : UiDron.Texto),
        });
        Cuerpo.Children.Add(resumen);
        Cuerpo.Children.Add(UiFicha.Progreso(fraccion));

        Cuerpo.Children.Add(UiDron.T("Tareas", 14, UiDron.Texto, FontWeight.SemiBold));
        Cuerpo.Children.Add(tareas);
        tareas.Children.Add(UiDron.T("Cargando tareas...", 14, UiDron.Muted));

        _ = CargarTareasAsync();
    }

    private async Task CargarTareasAsync()
    {
        var r = await FichasService.TareasDeAprendizAsync(aprendiz.Id);
        tareas.Children.Clear();

        if (!r.Ok)
        {
            tareas.Children.Add(UiDron.T(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudieron cargar las tareas." : r.Mensaje, 14, "#DC2626"));
            return;
        }

        var lista = (r.Dato ?? new List<TareaDeAprendiz>())
            .OrderByDescending(t => t.CreadoEn ?? string.Empty, System.StringComparer.Ordinal)
            .ToList();

        if (lista.Count == 0)
        {
            tareas.Children.Add(UiDron.T("Este aprendiz no tiene tareas asignadas.", 14, UiDron.Muted));
            return;
        }

        foreach (var tarea in lista) tareas.Children.Add(FilaTarea(tarea));
    }

    private static Control FilaTarea(TareaDeAprendiz tarea)
    {
        var nombre = tarea.Actividad?.Nombre ?? "Actividad";
        var horas = (tarea.HorasTrabajadas ?? 0).ToString("0.#", CultureInfo.InvariantCulture);

        var izquierda = new StackPanel { Spacing = 2 };
        izquierda.Children.Add(UiDron.T(nombre, 14, UiDron.Texto, FontWeight.SemiBold));
        izquierda.Children.Add(UiDron.T($"Límite: {UiCultivo.Fecha(tarea.FechaLimite)} · {horas} h", 12, UiDron.Muted));
        if (!string.IsNullOrWhiteSpace(tarea.ComentarioInstructor))
        {
            var comentario = UiDron.T($"Instructor: {tarea.ComentarioInstructor}", 12, UiDron.Muted);
            comentario.MaxLines = 2;
            comentario.TextTrimming = TextTrimming.CharacterEllipsis;
            izquierda.Children.Add(comentario);
        }

        var derecha = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Top };
        if (tarea.Vencida) derecha.Children.Add(UiDron.Badge("Vencida", "#FEE2E2", "#B91C1C"));
        derecha.Children.Add(UiInicio.EstadoTarea(tarea.Estado));

        var fila = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        fila.Children.Add(izquierda);
        Grid.SetColumn(derecha, 1);
        fila.Children.Add(derecha);

        return UiFicha.Fila(fila, null);
    }
}
