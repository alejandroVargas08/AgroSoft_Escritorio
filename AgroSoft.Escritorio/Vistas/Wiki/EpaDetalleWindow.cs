using System.Linq;
using System.Threading.Tasks;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Wiki;

public class EpaDetalleWindow : VentanaModal
{
    private readonly EpaWiki epa;
    private Button? btnEliminar;
    private bool confirmando;
    private bool trabajando;

    public EpaDetalleWindow(EpaWiki epa, bool gestionar) : base(epa.Nombre)
    {
        this.epa = epa;
        Width = 700;

        var insignia = UiEpa.Insignia(epa.TipoEpa);
        insignia.HorizontalAlignment = HorizontalAlignment.Left;
        Cuerpo.Children.Add(insignia);

        Cuerpo.Children.Add(UiDron.T("Meses más probables", 13, UiDron.Texto, FontWeight.SemiBold));
        Cuerpo.Children.Add(UiEpa.Calendario(UiEpa.Meses(epa), true));

        Seccion("Descripción", epa.Descripcion);
        Seccion("Síntomas", epa.Sintomas);
        Seccion("Manejo y control", epa.ManejoYControl);
        Seccion("Notas de estacionalidad", epa.NotasEstacionalidad);

        Chips("Temporadas", UiEpa.Temporadas(epa));
        Chips("Etiquetas", UiEpa.Etiquetas(epa));

        Fotos("Fotos de los síntomas", epa.FotosSintomas);
        Fotos("Fotos generales", epa.FotosGenerales);

        var btnCerrar = UiDron.Btn("Cerrar", "ghost", clic: () => Close(false));
        var botones = new WrapPanel { ItemSpacing = 8, LineSpacing = 8, Margin = new Thickness(0, 4, 0, 0) };

        if (gestionar)
        {
            botones.Children.Add(UiDron.Btn("Editar", "primary", Ico.Lapiz, true, () => _ = EditarAsync()));
            btnEliminar = UiDron.Btn("Eliminar", "rojo", Ico.Basura, true, () => _ = EliminarAsync());
            botones.Children.Add(btnEliminar);
        }
        botones.Children.Add(btnCerrar);
        Cuerpo.Children.Add(botones);
    }

    private void Seccion(string titulo, string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return;
        Cuerpo.Children.Add(UiDron.T(titulo, 13, UiDron.Texto, FontWeight.SemiBold));
        Cuerpo.Children.Add(UiDron.T(texto, 13, UiDron.Muted));
    }

    private void Chips(string titulo, System.Collections.Generic.List<string> valores)
    {
        if (valores.Count == 0) return;
        Cuerpo.Children.Add(UiDron.T(titulo, 13, UiDron.Texto, FontWeight.SemiBold));
        var chips = new WrapPanel { ItemSpacing = 6, LineSpacing = 6 };
        foreach (var v in valores) chips.Children.Add(UiEpa.Chip(v));
        Cuerpo.Children.Add(chips);
    }

    private void Fotos(string titulo, System.Collections.Generic.List<string>? urls)
    {
        if (urls == null || urls.Count == 0) return;
        Cuerpo.Children.Add(UiDron.T(titulo, 13, UiDron.Texto, FontWeight.SemiBold));
        var fotos = new WrapPanel { ItemSpacing = 8, LineSpacing = 8 };
        foreach (var url in urls.Where(u => !string.IsNullOrWhiteSpace(u))) fotos.Children.Add(UiEpa.Foto(url));
        Cuerpo.Children.Add(fotos);
    }

    private async Task EditarAsync()
    {
        var guardado = await new EpaFormWindow(epa).ShowDialog<bool>(this);
        if (guardado) Close(true);
    }

    private async Task EliminarAsync()
    {
        if (trabajando || btnEliminar == null) return;
        if (!confirmando)
        {
            confirmando = true;
            TextoBoton(btnEliminar, "Confirmar eliminación");
            return;
        }

        MostrarError(null);
        trabajando = true;
        btnEliminar.IsEnabled = false;
        var r = await WikiService.EliminarEpaAsync(epa.Id);
        trabajando = false;
        btnEliminar.IsEnabled = true;

        if (r.Ok)
        {
            Close(true);
            return;
        }

        confirmando = false;
        TextoBoton(btnEliminar, "Eliminar");
        MostrarError(string.IsNullOrWhiteSpace(r.Mensaje) ? "No se pudo eliminar la ficha." : r.Mensaje);
    }
}
