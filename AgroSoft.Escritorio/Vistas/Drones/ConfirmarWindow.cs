using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using AgroSoft.Escritorio.Vistas.Comun;

namespace AgroSoft.Escritorio.Vistas.Drones;

public class ConfirmarWindow : Window
{
    private readonly Func<Task<string?>> accion;
    private readonly Button boton;
    private readonly string textoBoton;
    private readonly Border error;
    private readonly TextBlock lblError;

    public ConfirmarWindow() : this("Confirmar", "¿Seguro?", "Aceptar", () => Task.FromResult<string?>(null))
    {
    }

    public ConfirmarWindow(string titulo, string mensaje, string textoBoton, Func<Task<string?>> accion)
    {
        this.accion = accion;
        this.textoBoton = textoBoton;
        Title = titulo;
        Width = 440;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = UiDron.C("#FFFFFF");

        lblError = UiDron.T(string.Empty, 13, "#B91C1C");
        error = new Border
        {
            Background = UiDron.C("#FEF2F2"),
            BorderBrush = UiDron.C("#FECACA"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12),
            Child = lblError,
            IsVisible = false,
        };

        boton = UiDron.Btn(textoBoton, "danger", clic: () => _ = EjecutarAsync());
        boton.HorizontalAlignment = HorizontalAlignment.Stretch;
        var cancelar = UiDron.Btn("Cancelar", "outline", clic: () => Close(false));

        var botones = new Grid { ColumnDefinitions = new ColumnDefinitions("*,12,Auto") };
        botones.Children.Add(boton);
        Grid.SetColumn(cancelar, 2);
        botones.Children.Add(cancelar);

        var panel = new StackPanel { Margin = new Thickness(24), Spacing = 16 };
        panel.Children.Add(UiDron.T(titulo, 18, UiDron.Texto, FontWeight.Bold));
        panel.Children.Add(UiDron.T(mensaje, 14, UiDron.Muted));
        panel.Children.Add(error);
        panel.Children.Add(botones);
        Content = panel;
        ModalSuperpuesto.Preparar(this);
    }

    private async Task EjecutarAsync()
    {
        boton.IsEnabled = false;
        ((TextBlock)((StackPanel)boton.Content!).Children[^1]).Text = "Eliminando...";
        error.IsVisible = false;
        var mensaje = await accion();
        if (mensaje == null)
        {
            Close(true);
            return;
        }
        lblError.Text = mensaje;
        error.IsVisible = true;
        boton.IsEnabled = true;
        ((TextBlock)((StackPanel)boton.Content!).Children[^1]).Text = textoBoton;
    }
}
