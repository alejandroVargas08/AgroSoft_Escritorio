using System;
using System.Collections.Generic;
using AgroSoft.Escritorio.Mqtt;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using AgroSoft.Escritorio.Vistas.Inicio;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace AgroSoft.Escritorio.Vistas.Conexiones;

/// <summary>
/// Tarjeta con los valores que la estación Arduino publica por MQTT, actualizada en el sitio
/// (sin repintar la pantalla) con cada mensaje. Si el DHT22 falla, temperatura y humedad
/// se marcan como "sin respuesta" en lugar de seguir mostrando un valor viejo.
/// </summary>
public class PanelEnVivo : UserControl
{
    /// <summary>El Arduino publica cada 2 s: tras 10 s sin mensajes se considera que dejó de enviar.</summary>
    private static readonly TimeSpan SinDatosTras = TimeSpan.FromSeconds(10);

    private sealed class Casilla
    {
        public TextBlock Valor = null!;
        public TextBlock Detalle = null!;
        public double? Ultimo;
        public DateTime? Fecha;
    }

    private static readonly (string Medida, string Etiqueta, bool Dht)[] Medidas =
    {
        ("temperatura", "Temperatura", true),
        ("humedad", "Humedad del aire", true),
        ("humedad_suelo", "Humedad del suelo", false),
        ("uv", "Índice UV", false),
    };

    private readonly Dictionary<string, Casilla> casillas = new();
    private readonly Border pastilla = new() { CornerRadius = new CornerRadius(999), Padding = new Thickness(10, 4), VerticalAlignment = VerticalAlignment.Top };
    private readonly TextBlock lblHace = UiDron.T("Esperando la primera lectura…", 12, UiDron.Muted, envolver: false);
    private readonly Border avisoDht = new() { IsVisible = false };
    private readonly Border avisoRegistro = new() { IsVisible = false };
    private readonly DispatcherTimer reloj = new() { Interval = TimeSpan.FromSeconds(1) };

    private readonly Border cajaTopico = new() { HorizontalAlignment = HorizontalAlignment.Left };
    private readonly TextBlock textoAvisoRegistro;

    private string estadoBroker = "Conectando...";
    private DateTime? ultimoMensaje;
    private bool dhtFallando;

    public PanelEnVivo()
    {
        var titulo = new StackPanel { Spacing = 2 };
        titulo.Children.Add(UiDron.T("Estación en vivo", 17, UiDron.Texto, FontWeight.Bold));
        titulo.Children.Add(cajaTopico);
        var cabecera = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 14) };
        cabecera.Children.Add(titulo);
        Grid.SetColumn(pastilla, 1);
        cabecera.Children.Add(pastilla);

        var tarjetas = new List<Control>();
        foreach (var (medida, etiqueta, _) in Medidas)
        {
            var c = new Casilla
            {
                Valor = UiDron.T("—", 22, UiDron.Texto, FontWeight.Bold, false),
                Detalle = UiDron.T("Sin datos", 12, UiDron.Muted, envolver: false),
            };
            casillas[medida] = c;
            var (fondo, tinta) = UiConexion.ColorMedida(medida);
            var textos = new StackPanel { Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
            textos.Children.Add(UiDron.T(etiqueta, 12, UiDron.Muted, envolver: false));
            textos.Children.Add(c.Valor);
            textos.Children.Add(c.Detalle);
            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
            grid.Children.Add(new Border
            {
                Background = UiDron.C(fondo),
                CornerRadius = new CornerRadius(10),
                Width = 40,
                Height = 40,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 12, 0),
                Child = UiDron.I(UiConexion.Icono(medida), tinta, 20),
            });
            Grid.SetColumn(textos, 1);
            grid.Children.Add(textos);
            tarjetas.Add(new Border
            {
                Background = UiDron.C("#F8FAF7"),
                BorderBrush = UiDron.C("#EEF2ED"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14),
                Child = grid,
            });
        }

        avisoDht.Child = Aviso("#FFFBEB", "#FDE68A", "#B45309",
            "El DHT22 no está respondiendo: solo llegan UV y humedad del suelo. Revisa el cableado o la alimentación del sensor.");
        avisoDht.Margin = new Thickness(0, 12, 0, 0);
        textoAvisoRegistro = UiDron.T(string.Empty, 12, UiDron.Muted);
        avisoRegistro.Child = new Border
        {
            Background = UiDron.C("#F2F6F1"),
            BorderBrush = UiDron.C("#E3EDE1"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 8),
            Child = textoAvisoRegistro,
        };
        avisoRegistro.Margin = new Thickness(0, 12, 0, 0);

        var panel = new StackPanel();
        panel.Children.Add(cabecera);
        panel.Children.Add(UiDron.Rejilla(4, 12, tarjetas));
        panel.Children.Add(avisoDht);
        panel.Children.Add(avisoRegistro);
        lblHace.Margin = new Thickness(0, 12, 0, 0);
        panel.Children.Add(lblHace);
        Content = UiDron.Card(panel, new Thickness(20));

        Topico = ConexionEnVivo.Actual.TopicoSuscripcion;

        reloj.Tick += (_, _) => Refrescar();
        AttachedToVisualTree += (_, _) => { Refrescar(); reloj.Start(); };
        DetachedFromVisualTree += (_, _) => reloj.Stop();
        Refrescar();
    }

    private static Control Aviso(string fondo, string borde, string tinta, string texto) => new Border
    {
        Background = UiDron.C(fondo),
        BorderBrush = UiDron.C(borde),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8),
        Padding = new Thickness(12, 8),
        Child = UiDron.T(texto, 12, tinta),
    };

    /// <summary>Tópico de suscripción de la conexión en vivo. Al cambiarlo se olvidan las lecturas anteriores.</summary>
    public string Topico
    {
        set
        {
            cajaTopico.Child = UiConexion.Codigo(value);
            textoAvisoRegistro.Text =
                $"Ningún sensor registrado usa este tópico ni está vinculado a la conexión, así que estos valores no aparecen en la tabla, la gráfica ni las alertas. Vincula los sensores a la conexión o regístralos con el tópico {value}.";
            ultimoMensaje = null;
            dhtFallando = false;
            foreach (var c in casillas.Values)
            {
                c.Ultimo = null;
                c.Fecha = null;
            }
            Refrescar();
        }
    }

    /// <summary>Estado del broker tal como lo informa <see cref="MqttService"/> ("Conectado", "Reconectando...", "Error: …").</summary>
    public void EstadoBroker(string estado)
    {
        estadoBroker = estado;
        Refrescar();
    }

    /// <summary>Muestra el aviso cuando ningún sensor del backend está suscrito al tópico de la estación.</summary>
    public bool SinSensoresRegistrados
    {
        set => avisoRegistro.IsVisible = value;
    }

    public void Aplicar(LecturaTelemetria lectura)
    {
        ultimoMensaje = lectura.Fecha;
        dhtFallando = !lectura.TieneDht22;
        foreach (var (medida, _, _) in Medidas)
        {
            if (!lectura.Valores.TryGetValue(medida, out var v)) continue;
            var c = casillas[medida];
            c.Ultimo = v;
            c.Fecha = lectura.Fecha;
        }
        Refrescar();
    }

    private void Refrescar()
    {
        var ahora = DateTime.Now;
        var conectado = estadoBroker == "Conectado";
        var recibiendo = conectado && ultimoMensaje is DateTime u && ahora - u < SinDatosTras;

        var (texto, fondo, tinta) =
            estadoBroker.StartsWith("Error", StringComparison.Ordinal) || estadoBroker == "Desconectado" ? ("Sin conexión al broker", "#FEE2E2", "#B91C1C")
            : !conectado ? (estadoBroker.TrimEnd('.') + "…", "#F3F4F6", "#4B5563")
            : recibiendo ? ("En vivo", "#DCFCE7", "#15803D")
            : ultimoMensaje == null ? ("Esperando datos…", "#F3F4F6", "#4B5563")
            : ("Sin datos recientes", "#FEF3C7", "#B45309");
        var punto = new Border { Width = 7, Height = 7, CornerRadius = new CornerRadius(4), Background = UiDron.C(tinta), VerticalAlignment = VerticalAlignment.Center };
        pastilla.Background = UiDron.C(fondo);
        pastilla.Child = UiDron.Fila(6, punto, UiDron.T(texto, 12, tinta, FontWeight.SemiBold, false));
        ToolTip.SetTip(pastilla, estadoBroker.StartsWith("Error", StringComparison.Ordinal) ? estadoBroker : null);

        lblHace.Text = ultimoMensaje is DateTime m
            ? $"Última lectura {Hace(ahora - m).ToLowerInvariant()} · se actualiza cada 2 s"
            : conectado ? "Conectado al broker. Esperando la primera lectura del Arduino…" : "Esperando la primera lectura…";

        avisoDht.IsVisible = recibiendo && dhtFallando;

        foreach (var (medida, _, dht) in Medidas)
        {
            var c = casillas[medida];
            // Si el último mensaje llegó sin DHT22, su valor anterior ya no es actual aunque sea reciente.
            var vigente = c.Fecha is DateTime f && ahora - f < SinDatosTras && !(dht && dhtFallando);
            if (c.Ultimo is not double v)
            {
                c.Valor.Text = "—";
                c.Valor.Foreground = UiDron.C(UiDron.Muted);
                c.Detalle.Text = dht && recibiendo && dhtFallando ? "DHT22 sin respuesta" : "Sin datos";
                c.Detalle.Foreground = UiDron.C(dht && recibiendo && dhtFallando ? "#B45309" : UiDron.Muted);
                continue;
            }

            if (vigente)
            {
                c.Valor.Text = Formato(medida, v);
                c.Valor.Foreground = UiDron.C(UiDron.Texto);
                c.Detalle.Text = medida == "uv" ? $"Nivel {UiInicio.NivelUv(v).ToLowerInvariant()}" : "Actualizado";
                c.Detalle.Foreground = UiDron.C(UiDron.Muted);
            }
            else
            {
                // Valor viejo: no se presenta como actual.
                c.Valor.Text = "—";
                c.Valor.Foreground = UiDron.C(UiDron.Muted);
                var motivo = dht && recibiendo && dhtFallando ? "DHT22 sin respuesta" : "Sin datos recientes";
                c.Detalle.Text = $"{motivo} · último {Formato(medida, v)} {Hace(ahora - c.Fecha!.Value).ToLowerInvariant()}";
                c.Detalle.Foreground = UiDron.C("#B45309");
            }
        }
    }

    private static string Formato(string medida, double v) => medida switch
    {
        "temperatura" => $"{UiCultivo.Numero(v, 1)} °C",
        "uv" => UiCultivo.Numero(v, 1),
        _ => $"{UiCultivo.Numero(v, 1)} %",
    };

    private static string Hace(TimeSpan d) =>
        d.TotalSeconds < 60 ? $"Hace {Math.Max(0, (int)d.TotalSeconds)} s"
        : d.TotalMinutes < 60 ? $"Hace {(int)d.TotalMinutes} min"
        : $"Hace {(int)d.TotalHours} h";
}
