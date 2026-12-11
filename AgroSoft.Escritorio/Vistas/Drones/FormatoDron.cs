using System;
using System.Globalization;
using Avalonia.Media;

namespace AgroSoft.Escritorio.Vistas.Drones;

public static class FormatoDron
{
    private static readonly CultureInfo Colombia = new("es-CO");

    public static IBrush Color(string hex) => new SolidColorBrush(Avalonia.Media.Color.Parse(hex));

    public static string FechaCorta(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor)) return "—";
        var texto = valor.Length == 10 ? $"{valor}T12:00:00" : valor;
        return DateTime.TryParse(texto, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var fecha)
            ? fecha.ToString("dd 'de' MMM 'de' yyyy", Colombia).Replace(".", string.Empty)
            : valor;
    }

    public static (string Texto, string Fondo, string Color) Estado(string estado) => estado switch
    {
        "CON_IMAGENES" => ("Con imágenes", "#DBEAFE", "#1D4ED8"),
        "ANALIZANDO" => ("Analizando", "#FEF3C7", "#B45309"),
        "ANALIZADO" => ("Analizado", "#D1FAE5", "#047857"),
        "ERROR" => ("Error", "#FEE2E2", "#B91C1C"),
        _ => ("Registrado", "#E8F0E6", "#5A6C5A"),
    };

    public static string ColorSalud(double? porcentaje) => porcentaje switch
    {
        null => "#9CA3AF",
        >= 70 => "#10B981",
        >= 40 => "#F59E0B",
        _ => "#DC2626",
    };
}
