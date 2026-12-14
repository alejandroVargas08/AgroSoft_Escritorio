using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using AgroSoft.Escritorio.Api;
using AgroSoft.Escritorio.Vistas.Cultivos;
using AgroSoft.Escritorio.Vistas.Drones;
using AgroSoft.Escritorio.Vistas.Incidencias;
using AgroSoft.Escritorio.Vistas.Inicio;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Novedades;

public static class UiNovedad
{
    public static readonly (string Valor, string Texto)[] Tipos =
    {
        ("insumo_bajo", "Insumo bajo"),
        ("herramienta_danada", "Herramienta dañada"),
        ("problema_cultivo", "Problema en el cultivo"),
        ("otro", "Otro"),
    };

    public static string EtiquetaTipo(string tipo) => Tipos.FirstOrDefault(t => t.Valor == tipo).Texto ?? "Otro";

    public static string IconoTipo(string tipo) => tipo == "insumo_bajo" ? Ico.Info : Ico.Alerta;

    public static Border Estado(string estado) => estado switch
    {
        // Como la web: pendiente amarillo pollo, atendida verde, descartada gris
        "atendida" => UiDron.Badge("Atendida", "#D1FAE5", "#047857"),
        "descartada" => UiDron.Badge("Descartada", "#F3F4F6", "#4B5563"),
        _ => UiDron.Badge("Pendiente", "#FFFAD1", "#E6B800"),
    };

    /// <summary>Etiqueta, icono y colores de cada tipo, los mismos de la web.</summary>
    public static (string Etiqueta, string Icono, string Fondo, string Tinta) MetaTipo(string tipo) => tipo switch
    {
        "insumo_bajo" => ("Insumo por acabarse", "Package", "#FFF3E0", "#F16C07"),
        "herramienta_danada" => ("Herramienta dañada", "Wrench", "#E0F2FE", "#0369A1"),
        "problema_cultivo" => ("Problema en el cultivo", "Sprout", "#FEE2E2", "#DC2626"),
        _ => ("Otro", "MessageCircle", "#E8F0E6", "#5A6C5A"),
    };

    /// <summary>La tarjeta de "Mis novedades" de la web: tipo, cuándo, estado y urgencia, y la respuesta del instructor.</summary>
    public static Control TarjetaWeb(Novedad n)
    {
        var (etiqueta, icono, fondo, tinta) = MetaTipo(n.Tipo);
        var arriba = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(0, 0, 0, 8) };
        arriba.Children.Add(new Border
        {
            Background = UiDron.C(fondo),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8),
            VerticalAlignment = VerticalAlignment.Top,
            Child = UiDron.I(icono, tinta, 16),
        });
        var textos = new StackPanel { Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        textos.Children.Add(UiDron.T(etiqueta, 14, UiDron.Texto, FontWeight.SemiBold));
        textos.Children.Add(UiDron.T(UiInicio.HaceCuanto(n.CreadoEn), 12, UiDron.Muted));
        Grid.SetColumn(textos, 1);
        arriba.Children.Add(textos);
        var insignias = new StackPanel { Spacing = 4, HorizontalAlignment = HorizontalAlignment.Right };
        var estado = Estado(n.Estado);
        estado.HorizontalAlignment = HorizontalAlignment.Right;
        insignias.Children.Add(estado);
        var urgencia = UiIncidencia.Severidad(n.Urgencia);
        urgencia.HorizontalAlignment = HorizontalAlignment.Right;
        insignias.Children.Add(urgencia);
        Grid.SetColumn(insignias, 2);
        arriba.Children.Add(insignias);

        var panel = new StackPanel();
        panel.Children.Add(arriba);
        var descripcion = UiDron.T(n.Descripcion, 14, UiDron.Muted);
        descripcion.Margin = new Thickness(0, 0, 0, 8);
        panel.Children.Add(descripcion);

        if (!string.IsNullOrWhiteSpace(n.RespuestaInstructor))
        {
            var descartada = n.Estado == "descartada";
            var caja = new StackPanel { Spacing = 2 };
            caja.Children.Add(UiDron.T("Respuesta del instructor:", 12, descartada ? UiDron.Texto : "#047857", FontWeight.SemiBold));
            caja.Children.Add(UiDron.T(n.RespuestaInstructor, 12, descartada ? UiDron.Muted : "#059669"));
            if (!string.IsNullOrWhiteSpace(n.RespondidaEn))
            {
                var cuando = UiDron.T(UiInicio.HaceCuanto(n.RespondidaEn), 10, UiDron.Muted);
                cuando.Margin = new Thickness(0, 2, 0, 0);
                caja.Children.Add(cuando);
            }
            panel.Children.Add(new Border
            {
                Background = UiDron.C(descartada ? UiDron.MutedFondo : "#ECFDF5"),
                BorderBrush = UiDron.C(descartada ? UiDron.Borde : "#A7F3D0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12),
                Child = caja,
            });
        }
        return UiDron.Card(panel);
    }

    public static int OrdenEstado(string estado) => estado == "pendiente" ? 0 : 1;

    public static int OrdenUrgencia(string urgencia) => urgencia switch
    {
        "high" => 0,
        "medium" => 1,
        _ => 2,
    };

    public static Dictionary<int, string> Nombres(IEnumerable<InsumoOpcion>? insumos) =>
        (insumos ?? Enumerable.Empty<InsumoOpcion>())
            .GroupBy(i => i.Id)
            .ToDictionary(g => g.Key, g => g.First().Nombre);

    public static string? Referencia(Novedad n, Dictionary<int, string> insumos)
    {
        var partes = new List<string>();
        if (n.Tipo == "insumo_bajo" && n.InsumoId is int insumoId)
            partes.Add(insumos.TryGetValue(insumoId, out var nombre) ? nombre : $"Insumo #{insumoId}");
        if (n.Tipo == "herramienta_danada" && !string.IsNullOrWhiteSpace(n.NombreHerramienta))
            partes.Add(n.NombreHerramienta);
        if (n.ActividadId is int actividadId)
            partes.Add($"Tarea #{actividadId}");
        return partes.Count == 0 ? null : string.Join(" · ", partes);
    }

    public static string Normalizar(string? texto)
    {
        var d = (texto ?? string.Empty).Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        return new string(d.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
    }

    public static Control Tarjeta(Novedad n, bool mostrarAutor, Dictionary<int, string> insumos, Action? abrir)
    {
        var (fondo, tinta) = UiIncidencia.ColorSeveridad(n.Urgencia);

        var arriba = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(0, 0, 0, 8) };
        arriba.Children.Add(new Border
        {
            Background = UiDron.C(fondo),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(6),
            Child = UiDron.I(IconoTipo(n.Tipo), tinta, 16),
        });
        var urgencia = UiIncidencia.Severidad(n.Urgencia);
        urgencia.VerticalAlignment = VerticalAlignment.Top;
        Grid.SetColumn(urgencia, 2);
        arriba.Children.Add(urgencia);

        var panel = new StackPanel();
        panel.Children.Add(arriba);

        var titulo = UiDron.T(EtiquetaTipo(n.Tipo), 14, UiDron.Texto, FontWeight.SemiBold);
        titulo.Margin = new Thickness(0, 0, 0, 2);
        panel.Children.Add(titulo);

        var subtitulo = string.Join(" · ", new[] { Referencia(n, insumos), mostrarAutor ? n.Reportante : null }
            .Where(s => !string.IsNullOrWhiteSpace(s)));
        if (subtitulo.Length > 0)
        {
            var sub = UiDron.T(subtitulo, 12, UiDron.Primario, FontWeight.Medium);
            sub.MaxLines = 1;
            sub.TextTrimming = TextTrimming.CharacterEllipsis;
            sub.Margin = new Thickness(0, 0, 0, 6);
            panel.Children.Add(sub);
        }

        var descripcion = UiDron.T(n.Descripcion, 12, UiDron.Muted);
        descripcion.MaxLines = 3;
        descripcion.TextTrimming = TextTrimming.CharacterEllipsis;
        descripcion.Margin = new Thickness(0, 0, 0, 8);
        panel.Children.Add(descripcion);

        if (!string.IsNullOrWhiteSpace(n.RespuestaInstructor))
        {
            var respuesta = UiDron.T(n.RespuestaInstructor, 12, UiDron.Texto);
            respuesta.MaxLines = 3;
            respuesta.TextTrimming = TextTrimming.CharacterEllipsis;

            var caja = new StackPanel { Spacing = 2 };
            caja.Children.Add(UiDron.T("Respuesta del instructor", 11, UiDron.Primario, FontWeight.SemiBold));
            caja.Children.Add(respuesta);

            panel.Children.Add(new Border
            {
                Background = UiDron.C("#F0FDF4"),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(8),
                Margin = new Thickness(0, 0, 0, 8),
                Child = caja,
            });
        }

        var pie = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        pie.Children.Add(UiDron.IconoTexto(Ico.Calendario, UiInicio.HaceCuanto(n.CreadoEn), UiDron.Muted, 12));
        var estado = Estado(n.Estado);
        Grid.SetColumn(estado, 1);
        pie.Children.Add(estado);
        panel.Children.Add(new Border
        {
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(0, 8, 0, 0),
            Child = pie,
        });

        var tarjeta = new Border
        {
            Background = UiDron.C("#FFFFFF"),
            BorderBrush = UiDron.C(UiDron.Borde),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12),
            Child = panel,
        };
        tarjeta.PointerEntered += (_, _) => tarjeta.BoxShadow = BoxShadows.Parse("0 4 6 -1 #1A000000");
        tarjeta.PointerExited += (_, _) => tarjeta.BoxShadow = default;
        return abrir == null ? tarjeta : UiCultivo.Clic(tarjeta, abrir);
    }
}
