using System;
using System.Collections.Generic;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace AgroSoft.Escritorio.Vistas.Login;

public class RegistroBiometricoWindow : VentanaModal
{
    private enum Estado { Permiso, Listo, Capturando, Completo, Incompleto }

    private static readonly Dictionary<string, (string Nombre, string Titulo, string Icono, int Total, string Etiqueta)> Config = new()
    {
        ["face"] = ("Rostro", "Registrar tu rostro", "ScanFace", 30, "Muestras"),
        ["posture"] = ("Postura", "Registrar tu postura", "PersonStanding", 20, "Muestras"),
        ["voice"] = ("Voz", "Registrar tu voz", "Mic", 10, "Grabaciones"),
    };

    private static readonly string[] Posturas = { "Brazo derecho arriba", "Brazos en cruz", "Manos en la cintura" };

    private readonly string metodo;
    private readonly (string Nombre, string Titulo, string Icono, int Total, string Etiqueta) config;
    private readonly DispatcherTimer reloj;
    private readonly TextBox txtFrase = Texto("Tu frase de acceso");
    private Estado estado = Estado.Permiso;
    private int muestras;
    private int espera;
    private string postura = Posturas[0];
    private string frase = "AgroSoft, iniciar sesión";
    private bool editandoFrase;

    public RegistroBiometricoWindow(string metodo) : base(Config[metodo].Titulo)
    {
        this.metodo = metodo;
        config = Config[metodo];
        Width = 512;

        reloj = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(metodo == "voice" ? 260 : 90) };
        reloj.Tick += (_, _) => Avanzar();
        Closed += (_, _) => reloj.Stop();

        Pintar();
    }

    private void Pintar()
    {
        Cuerpo.Children.Clear();
        Cuerpo.Children.Add(UiDron.T("Reconocimiento con Teachable Machine", 12, UiDron.Muted));

        switch (estado)
        {
            case Estado.Permiso: PintarPermiso(); break;
            case Estado.Listo:
            case Estado.Capturando: PintarCaptura(); break;
            case Estado.Completo: PintarCompleto(); break;
            default: PintarIncompleto(); break;
        }
    }

    private static Border Caja(Control hijo, string fondo, string borde) => new()
    {
        Padding = new Thickness(24),
        CornerRadius = new CornerRadius(12),
        Background = UiDron.C(fondo),
        BorderBrush = UiDron.C(borde),
        BorderThickness = new Thickness(1),
        Child = hijo,
    };

    private void PintarPermiso()
    {
        var panel = new StackPanel { Spacing = 12, HorizontalAlignment = HorizontalAlignment.Stretch };
        var icono = new Border
        {
            Width = 56,
            Height = 56,
            CornerRadius = new CornerRadius(16),
            Background = UiDron.C("#EBF3ED"),
            HorizontalAlignment = HorizontalAlignment.Center,
            Child = UiDron.I(config.Icono, UiDron.Primario, 26),
        };
        icono.Child!.HorizontalAlignment = HorizontalAlignment.Center;
        panel.Children.Add(icono);

        var texto = UiDron.T(metodo == "voice" ? "Permite el acceso al micrófono" : "Permite el acceso a la cámara", 16, UiDron.Texto, FontWeight.SemiBold);
        texto.TextAlignment = TextAlignment.Center;
        panel.Children.Add(texto);

        var boton = new Button { Content = "Permitir acceso" };
        boton.Classes.Add("principal");
        boton.Click += (_, _) =>
        {
            estado = Estado.Listo;
            Pintar();
        };
        panel.Children.Add(boton);

        Cuerpo.Children.Add(Caja(panel, "#F8FAF7", UiDron.Borde));
    }

    private void PintarCaptura()
    {
        var capturando = estado == Estado.Capturando;

        if (metodo != "voice")
        {
            var visor = new Grid();
            visor.Children.Add(new Border
            {
                Height = metodo == "posture" ? 288 : 240,
                CornerRadius = new CornerRadius(16),
                Background = UiDron.C("#1A1A4D2E"),
                BorderBrush = UiDron.C(UiDron.Borde),
                BorderThickness = new Thickness(1),
            });
            if (metodo == "face")
            {
                visor.Children.Add(new Border
                {
                    Width = 160,
                    Height = 208,
                    CornerRadius = new CornerRadius(80, 80, 104, 104),
                    BorderBrush = UiDron.Tc(UiDron.Primario),
                    BorderThickness = new Thickness(3),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                });
            }
            else
            {
                var figura = UiDron.I(config.Icono, "#3A9C50", 120);
                figura.HorizontalAlignment = HorizontalAlignment.Center;
                visor.Children.Add(figura);
            }
            Cuerpo.Children.Add(visor);
        }
        else
        {
            var panelFrase = new StackPanel { Spacing = 4, HorizontalAlignment = HorizontalAlignment.Stretch };
            if (editandoFrase)
            {
                txtFrase.Text = frase;
                txtFrase.LostFocus += (_, _) =>
                {
                    frase = string.IsNullOrWhiteSpace(txtFrase.Text) ? frase : txtFrase.Text.Trim();
                    editandoFrase = false;
                    Pintar();
                };
                panelFrase.Children.Add(txtFrase);
            }
            else
            {
                var lblFrase = UiDron.T($"“{frase}”", 14, UiDron.Texto, FontWeight.SemiBold);
                lblFrase.TextAlignment = TextAlignment.Center;
                lblFrase.HorizontalAlignment = HorizontalAlignment.Center;
                panelFrase.Children.Add(lblFrase);
                var cambiar = new Button { Content = "Cambiar frase", FontSize = 12, FontWeight = FontWeight.SemiBold, HorizontalAlignment = HorizontalAlignment.Center };
                cambiar.Classes.Add("enlace");
                cambiar.Click += (_, _) =>
                {
                    editandoFrase = true;
                    Pintar();
                    txtFrase.Focus();
                };
                panelFrase.Children.Add(cambiar);
            }
            Cuerpo.Children.Add(new Border
            {
                Padding = new Thickness(16, 12),
                CornerRadius = new CornerRadius(12),
                Background = UiDron.C(UiDron.MutedFondo),
                Child = panelFrase,
            });
        }

        if (metodo == "face")
        {
            var guia = UiDron.T("Mueve lentamente la cabeza hacia los lados, arriba y abajo", 14, UiDron.Texto, FontWeight.SemiBold);
            guia.TextAlignment = TextAlignment.Center;
            Cuerpo.Children.Add(guia);
        }

        if (metodo == "posture")
        {
            Cuerpo.Children.Add(UiDron.T("Selecciona tu postura de acceso", 14, UiDron.Texto, FontWeight.SemiBold));
            var opciones = new Grid { ColumnDefinitions = new ColumnDefinitions("*,8,*,8,*") };
            for (var i = 0; i < Posturas.Length; i++)
            {
                var opcion = Posturas[i];
                var elegida = opcion == postura;
                var contenido = new StackPanel { Spacing = 4, HorizontalAlignment = HorizontalAlignment.Center };
                contenido.Children.Add(UiDron.I("PersonStanding", elegida ? UiDron.Primario : UiDron.Muted, 30));
                contenido.Children.Add(UiDron.T(opcion, 10, UiDron.Texto, FontWeight.Medium));
                var boton = new Button
                {
                    Content = contenido,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    HorizontalContentAlignment = HorizontalAlignment.Center,
                    Padding = new Thickness(6, 10),
                    CornerRadius = new CornerRadius(12),
                    BorderThickness = new Thickness(1),
                    Background = UiDron.C(elegida ? "#0D2D7A3E" : "#FFFFFF"),
                    BorderBrush = elegida ? UiDron.Tc(UiDron.Primario) : UiDron.C(UiDron.Borde),
                    IsEnabled = !capturando,
                };
                boton.Click += (_, _) =>
                {
                    postura = opcion;
                    Pintar();
                };
                Grid.SetColumn(boton, i * 2);
                opciones.Children.Add(boton);
            }
            Cuerpo.Children.Add(opciones);
        }

        var etiqueta = capturando
            ? metodo == "posture" && muestras == 0 ? $"Capturando en {Math.Max(1, (espera + 7) / 8)}…" : "Capturando…"
            : "Iniciar captura";
        var iniciar = new Button { Content = etiqueta, IsEnabled = !capturando };
        iniciar.Classes.Add("principal");
        iniciar.Click += (_, _) =>
        {
            muestras = 0;
            espera = metodo == "posture" ? 24 : 0;
            estado = Estado.Capturando;
            reloj.Start();
            Pintar();
        };
        Cuerpo.Children.Add(iniciar);

        var porcentaje = (int)Math.Round(muestras * 100.0 / config.Total);
        var cabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        cabecera.Children.Add(UiDron.T($"{config.Etiqueta}: {muestras} / {config.Total}", 12, UiDron.Muted, FontWeight.Medium, false));
        var lblPorcentaje = UiDron.T($"{porcentaje} %", 12, UiDron.Primario, FontWeight.Medium, false);
        Grid.SetColumn(lblPorcentaje, 1);
        cabecera.Children.Add(lblPorcentaje);

        var barra = new ProgressBar
        {
            Minimum = 0,
            Maximum = 100,
            Value = porcentaje,
            Height = 8,
            CornerRadius = new CornerRadius(4),
            Foreground = UiDron.Tc(UiDron.Primario),
            Background = UiDron.C(UiDron.MutedFondo),
        };
        var progreso = new StackPanel { Spacing = 6 };
        progreso.Children.Add(cabecera);
        progreso.Children.Add(barra);
        Cuerpo.Children.Add(progreso);
    }

    private void Avanzar()
    {
        if (estado != Estado.Capturando) return;
        if (espera > 0)
        {
            espera--;
            if (espera % 8 == 0) Pintar();
            return;
        }

        muestras = Math.Min(config.Total, muestras + 1);
        if (muestras >= config.Total)
        {
            reloj.Stop();
            estado = Estado.Completo;
        }
        Pintar();
    }

    private void PintarCompleto()
    {
        var panel = new StackPanel { Spacing = 12, HorizontalAlignment = HorizontalAlignment.Stretch };
        var circulo = new Border
        {
            Width = 64,
            Height = 64,
            CornerRadius = new CornerRadius(32),
            Background = UiDron.C("#FFFFFF"),
            HorizontalAlignment = HorizontalAlignment.Center,
            Child = UiDron.I("CircleCheck", UiDron.Primario, 34),
        };
        circulo.Child!.HorizontalAlignment = HorizontalAlignment.Center;
        panel.Children.Add(circulo);

        var texto = UiDron.T("¡Datos registrados!", 18, UiDron.Texto, FontWeight.Bold);
        texto.TextAlignment = TextAlignment.Center;
        panel.Children.Add(texto);

        var guardar = new Button { Content = "Guardar" };
        guardar.Classes.Add("principal");
        guardar.Click += (_, _) => Close(true);
        panel.Children.Add(guardar);

        Cuerpo.Children.Add(Caja(panel, "#0D2D7A3E", "#332D7A3E"));
    }

    private void PintarIncompleto()
    {
        var panel = new StackPanel { Spacing = 12, HorizontalAlignment = HorizontalAlignment.Stretch };
        var icono = UiDron.I("CircleExclamationPoint", "#EF4444", 34);
        icono.HorizontalAlignment = HorizontalAlignment.Center;
        panel.Children.Add(icono);

        var texto = UiDron.T("Captura incompleta, inténtalo de nuevo", 14, UiDron.Texto, FontWeight.Bold);
        texto.TextAlignment = TextAlignment.Center;
        panel.Children.Add(texto);

        var reintentar = new Button { Content = "Reintentar" };
        reintentar.Classes.Add("principal");
        reintentar.Click += (_, _) =>
        {
            muestras = 0;
            estado = Estado.Permiso;
            Pintar();
        };
        panel.Children.Add(reintentar);

        Cuerpo.Children.Add(Caja(panel, "#80FEF2F2", "#FECACA"));
    }
}
