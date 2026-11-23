using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Fichas;

public class FichaDetalleWindow : VentanaModal
{
    private readonly FichaFormacion ficha;
    private readonly List<AprendizAvance> aprendices;
    private readonly StackPanel zona = new() { Spacing = 12 };

    private string pestana = "Aprendices";
    private List<ActividadDeFicha>? actividades;
    private string? errorActividades;
    private bool cargandoActividades;

    public FichaDetalleWindow(FichaFormacion ficha, List<AprendizAvance> aprendices) : base(ficha.Nombre)
    {
        this.ficha = ficha;
        this.aprendices = aprendices;
        Width = 760;

        Cuerpo.Children.Add(UiFicha.Estado(ficha.Estado));
        Cuerpo.Children.Add(UiDron.Rejilla(4, 8, new Control[]
        {
            UiDron.Dato("Ficha", ficha.Ficha),
            UiDron.Dato("Tipo", string.IsNullOrWhiteSpace(ficha.Tipo) ? "—" : ficha.Tipo),
            UiDron.Dato("Vigencia", UiFicha.Fechas(ficha)),
            UiDron.Dato("Aprendices", aprendices.Count.ToString()),
        }));
        Cuerpo.Children.Add(zona);

        PintarZona();
    }

    private void PintarZona()
    {
        zona.Children.Clear();

        var segmentos = UiCultivo.Segmentos(new[] { "Aprendices", "Actividades" }, pestana, elegido =>
        {
            pestana = elegido;
            PintarZona();
        });
        zona.Children.Add(segmentos);

        if (pestana == "Aprendices") PintarAprendices();
        else PintarActividades();
    }

    private void PintarAprendices()
    {
        if (aprendices.Count == 0)
        {
            zona.Children.Add(UiDron.T("Esta ficha no tiene aprendices a tu cargo.", 14, UiDron.Muted));
            return;
        }

        foreach (var aprendiz in aprendices)
        {
            var a = aprendiz;
            var fraccion = a.Tareas == 0 ? 0 : (double)a.Aprobadas / a.Tareas;

            var nombre = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            nombre.Children.Add(UiDron.T(a.NombreCompleto, 14, UiDron.Texto, FontWeight.SemiBold));
            nombre.Children.Add(UiDron.T(string.IsNullOrWhiteSpace(a.Identificacion) ? "Sin identificación" : $"CC {a.Identificacion}", 12, UiDron.Muted));

            var minis = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 18 };
            minis.Children.Add(UiFicha.Mini("Tareas", a.Tareas.ToString()));
            minis.Children.Add(UiFicha.Mini("Aprobadas", a.Aprobadas.ToString(), "#047857"));
            minis.Children.Add(UiFicha.Mini("Por revisar", a.Entregadas.ToString(), a.Entregadas > 0 ? "#F16C07" : UiDron.Texto));
            minis.Children.Add(UiFicha.Mini("Vencidas", a.Vencidas.ToString(), a.Vencidas > 0 ? "#B91C1C" : UiDron.Texto));

            var arriba = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 8) };
            arriba.Children.Add(nombre);
            Grid.SetColumn(minis, 1);
            arriba.Children.Add(minis);

            var panel = new StackPanel();
            panel.Children.Add(arriba);
            panel.Children.Add(UiFicha.Progreso(fraccion));

            zona.Children.Add(UiFicha.Fila(panel, () => _ = AbrirAprendizAsync(a)));
        }
    }

    private async Task AbrirAprendizAsync(AprendizAvance aprendiz)
    {
        await new AprendizDetalleWindow(aprendiz).ShowDialog(this);
    }

    private void PintarActividades()
    {
        if (actividades == null && !cargandoActividades)
        {
            cargandoActividades = true;
            _ = CargarActividadesAsync();
        }

        if (errorActividades != null)
        {
            zona.Children.Add(UiDron.T(errorActividades, 14, "#DC2626"));
            return;
        }
        if (actividades == null)
        {
            zona.Children.Add(UiDron.T("Cargando actividades...", 14, UiDron.Muted));
            return;
        }
        if (actividades.Count == 0)
        {
            zona.Children.Add(UiDron.T("Esta ficha todavía no tiene actividades asignadas.", 14, UiDron.Muted));
            return;
        }

        foreach (var actividad in actividades)
        {
            var fraccion = actividad.Total == 0 ? 0 : (double)actividad.Aprobadas / actividad.Total;

            var titulo = new StackPanel();
            titulo.Children.Add(UiDron.T(actividad.Actividad, 14, UiDron.Texto, FontWeight.SemiBold));
            titulo.Children.Add(UiDron.T(actividad.Estado.Replace('_', ' '), 12, UiDron.Muted));

            var cifras = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            cifras.Children.Add(UiDron.T($"{actividad.Aprobadas} de {actividad.Total} aprobadas", 12, UiDron.Texto, FontWeight.Medium));
            cifras.Children.Add(UiDron.T(UiFicha.Porcentaje(fraccion), 12, UiDron.Muted));

            var arriba = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 8) };
            arriba.Children.Add(titulo);
            Grid.SetColumn(cifras, 1);
            arriba.Children.Add(cifras);

            var panel = new StackPanel();
            panel.Children.Add(arriba);
            panel.Children.Add(UiFicha.Progreso(fraccion, fraccion >= 1 ? "#569058" : "#F59E0B"));

            zona.Children.Add(UiFicha.Fila(panel, null));
        }
    }

    private async Task CargarActividadesAsync()
    {
        var r = await FichasService.ActividadesDeFichaAsync(ficha.Id);
        cargandoActividades = false;
        if (r.Ok) actividades = r.Dato ?? new List<ActividadDeFicha>();
        else errorActividades = string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudieron cargar las actividades." : r.Mensaje;
        if (pestana == "Actividades") PintarZona();
    }
}
