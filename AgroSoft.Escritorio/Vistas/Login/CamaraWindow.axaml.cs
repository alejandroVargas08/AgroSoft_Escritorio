using System;
using Avalonia.Controls;
using AgroSoft.Escritorio.Vistas.Comun;

namespace AgroSoft.Escritorio.Vistas.Login;

public partial class CamaraWindow : Window
{
    public CamaraWindow() : this(new Uri("about:blank"))
    {
    }

    public CamaraWindow(Uri direccion)
    {
        InitializeComponent();
        ModalSuperpuesto.Preparar(this);
        Web.Source = direccion;
        Closing += (_, _) => Web.Source = new Uri("about:blank");
    }
}
