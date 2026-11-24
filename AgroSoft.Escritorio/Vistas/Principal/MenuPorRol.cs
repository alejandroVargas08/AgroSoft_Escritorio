using System.Collections.Generic;
using System.Linq;
using AgroSoft.Escritorio.Api;

namespace AgroSoft.Escritorio.Vistas.Principal;

public record OpcionMenu(string Clave, string Titulo, string Icono, string Descripcion);

public static class MenuPorRol
{
    private const string Inicio = "M15 21 V13 A1 1 0 0 0 14 12 H10 A1 1 0 0 0 9 13 V21 M3 10 L12 3 L21 10 V19 A2 2 0 0 1 19 21 H5 A2 2 0 0 1 3 19 Z";
    private const string Tareas = "M9 2 H15 A1 1 0 0 1 16 3 V5 A1 1 0 0 1 15 6 H9 A1 1 0 0 1 8 5 V3 A1 1 0 0 1 9 2 Z M16 4 H18 A2 2 0 0 1 20 6 V20 A2 2 0 0 1 18 22 H6 A2 2 0 0 1 4 20 V6 A2 2 0 0 1 6 4 H8 M12 11 H16 M12 16 H16 M8 11 H8.01 M8 16 H8.01";
    private const string Mensaje = "M21 15 A2 2 0 0 1 19 17 H7 L3 21 V5 A2 2 0 0 1 5 3 H19 A2 2 0 0 1 21 5 Z";
    private const string Hoja = "M11 20 A7 7 0 0 1 9.8 6.1 C15.5 5 17 4.48 19 2 C20 4 21 6.18 21 10 C21 15.5 16.22 20 11 20 Z M2 21 C2 18 3.85 15.64 7.08 15 C9.5 14.52 12 13 13 12";
    private const string Mapa = "M14.106 5.553 A2 2 0 0 0 15.894 5.553 L19.553 3.723 A1 1 0 0 1 21 4.619 V17.383 A1 1 0 0 1 20.447 18.277 L15.894 20.554 A2 2 0 0 1 14.106 20.554 L9.894 18.448 A2 2 0 0 0 8.106 18.448 L4.447 20.278 A1 1 0 0 1 3 19.381 V6.618 A1 1 0 0 1 3.553 5.724 L8.106 3.447 A2 2 0 0 1 9.894 3.447 Z M15 5.764 V20.764 M9 3.236 V18.236";
    private const string Alerta = "M21.73 18 L13.73 4 A2 2 0 0 0 10.25 4 L2.25 18 A2 2 0 0 0 4 21 H20 A2 2 0 0 0 21.73 18 M12 9 V13 M12 17 H12.01";
    private const string Caja = "M11 21.73 A2 2 0 0 0 13 21.73 L20 17.73 A2 2 0 0 0 21 16 V8 A2 2 0 0 0 20 6.27 L13 2.27 A2 2 0 0 0 11 2.27 L4 6.27 A2 2 0 0 0 3 8 V16 A2 2 0 0 0 4 17.73 Z M12 22 V12 M3.3 7 L11.003 11.734 A2 2 0 0 0 12.997 11.734 L20.7 7 M7.5 4.27 L16.5 9.42";
    private const string Libro = "M12 7 V21 M3 18 A1 1 0 0 1 2 17 V4 A1 1 0 0 1 3 3 H8 A4 4 0 0 1 12 7 A4 4 0 0 1 16 3 H21 A1 1 0 0 1 22 4 V17 A1 1 0 0 1 21 18 H15 A3 3 0 0 0 12 21 A3 3 0 0 0 9 18 Z";
    private const string Conexiones = "M17 21 V19 A1 1 0 0 1 16 18 V17 A2 2 0 0 1 18 15 H20 A2 2 0 0 1 22 17 V18 A1 1 0 0 1 21 19 V21 M19 15 V6.5 A3.5 3.5 0 0 0 12 6.5 V17.5 A3.5 3.5 0 0 1 5 17.5 V9 M3 5 H7 V3 M7 5 A1 1 0 0 1 8 6 V7 A2 2 0 0 1 6 9 H4 A2 2 0 0 1 2 7 V6 A1 1 0 0 1 3 5 V3";
    private const string Dron = "M17.8 19.2 L16 11 L19.5 7.5 C21 6 21.5 4 21 3 C20 2.5 18 3 16.5 4.5 L13 8 L4.8 6.2 C4.3 6.1 3.9 6.3 3.7 6.7 L3.4 7.2 C3.2 7.7 3.3 8.2 3.7 8.5 L9 12 L7 15 H4 L3 16 L6 18 L8 21 L9 20 V17 L12 15 L15.5 20.3 C15.8 20.7 16.3 20.8 16.8 20.6 L17.3 20.4 C17.7 20.1 17.9 19.7 17.8 19.2 Z";
    private const string Bot = "M12 8 V4 H8 M6 8 H18 A2 2 0 0 1 20 10 V18 A2 2 0 0 1 18 20 H6 A2 2 0 0 1 4 18 V10 A2 2 0 0 1 6 8 Z M2 14 H4 M20 14 H22 M15 13 V15 M9 13 V15";
    private const string Birrete = "M21.42 10.922 A1 1 0 0 0 21.401 9.084 L12.83 5.18 A2 2 0 0 0 11.17 5.18 L2.6 9.08 A1 1 0 0 0 2.6 10.912 L11.17 14.82 A2 2 0 0 0 12.83 14.82 Z M22 10 V16 M6 12.5 V16 A6 3 0 0 0 18 16 V12.5";
    private const string Check = "M2 12 A10 10 0 1 0 22 12 A10 10 0 1 0 2 12 Z M9 12 L11 14 L15 10";
    private const string Bandeja = "M22 12 H16 L14 15 H10 L8 12 H2 M5.45 5.11 L2 12 V18 A2 2 0 0 0 4 20 H20 A2 2 0 0 0 22 18 V12 L18.55 5.11 A2 2 0 0 0 16.76 4 H7.24 A2 2 0 0 0 5.45 5.11 Z";
    private const string Matraz = "M14 2 V8 A2 2 0 0 0 14.245 8.96 L19.755 19.04 A2 2 0 0 1 18 22 H6 A2 2 0 0 1 4.245 19.04 L9.755 8.96 A2 2 0 0 0 10 8 V2 M6.453 15 H17.547 M8.5 2 H15.5";
    private const string Barras = "M3 3 V19 A2 2 0 0 0 5 21 H21 M18 17 V9 M13 17 V5 M8 17 V14";
    private const string UsuarioCheck = "M16 11 L18 13 L22 9 M16 21 V19 A4 4 0 0 0 12 15 H6 A4 4 0 0 0 2 19 V21 M5 7 A4 4 0 1 0 13 7 A4 4 0 1 0 5 7 Z";
    private const string Brote = "M7 20 H17 M10 20 C15.5 17.5 10.8 13.6 13 10 M9.5 9.4 C10.6 10.2 11.3 11.6 11.8 13.1 C9.8 13.5 8.3 13.5 7 12.8 C5.8 12.2 4.7 10.9 4 8.6 C6.8 8.1 8.4 8.6 9.5 9.4 Z M14.1 6 A7 7 0 0 0 13 10 C14.9 9.9 16.3 9.4 17.3 8.6 C18.3 7.6 18.9 6.3 19 4 C16.3 4.1 15 5 14.1 6 Z";
    private const string Usuarios = "M16 21 V19 A4 4 0 0 0 12 15 H6 A4 4 0 0 0 2 19 V21 M5 7 A4 4 0 1 0 13 7 A4 4 0 1 0 5 7 Z M22 21 V19 A4 4 0 0 0 19 15.13 M16 3.13 A4 4 0 0 1 16 10.88";
    private const string Escudo = "M20 13 C20 18 16.5 20.5 12.34 21.95 A1 1 0 0 1 11.67 21.94 C7.5 20.5 4 18 4 13 V6 A1 1 0 0 1 5 5 C7 5 9.5 3.8 11.24 2.28 A1.17 1.17 0 0 1 12.76 2.28 C14.51 3.81 17 5 19 5 A1 1 0 0 1 20 6 Z";
    private const string Ajustes = "M20 7 H11 M14 17 H5 M14 17 A3 3 0 1 0 20 17 A3 3 0 1 0 14 17 Z M4 7 A3 3 0 1 0 10 7 A3 3 0 1 0 4 7 Z";

    private static readonly string[] GestionUsuarios = { "usuarios.gestionar" };

    private static readonly Dictionary<string, string[]> Requisitos = new()
    {
        ["mis-tareas"] = new[] { "actividades.ejecutar" },
        ["mis-novedades"] = new[] { "actividades.ejecutar" },
        ["cultivos"] = new[] { "cultivos.ver" },
        ["lotes"] = new[] { "lotes.ver" },
        ["actividades"] = new[] { "actividades.ver" },
        ["incidencias"] = new[] { "incidencias.ver" },
        ["tratamientos"] = new[] { "incidencias.ver" },
        ["conexiones"] = new[] { "sensores.ver" },
        ["anomalias"] = new[] { "sensores.ver" },
        ["drones"] = new[] { "drones.ver", "vuelos.ver" },
        ["mis-fichas"] = new[] { "actividades.asignar" },
        ["por-revisar"] = new[] { "actividades.revisar", "actividades.asignar" },
        ["novedades"] = new[] { "actividades.revisar", "actividades.asignar" },
        ["unidades"] = new[] { "lotes.ver" },
        ["solicitudes"] = GestionUsuarios,
        ["usuarios"] = GestionUsuarios,
        ["roles"] = GestionUsuarios,
        ["programas"] = GestionUsuarios,
        ["config-sistema"] = GestionUsuarios,
    };

    private static readonly OpcionMenu OpCultivos = new("cultivos", "Cultivos", Hoja, "Cultivos por lote y sublote, fechas de siembra y costos.");
    private static readonly OpcionMenu OpLotes = new("lotes", "Lotes y Sublotes", Mapa, "Mapa del territorio con lotes, sublotes y áreas.");
    private static readonly OpcionMenu OpActividades = new("actividades", "Actividades", Tareas, "Siembras, fertilizaciones y cosechas con responsables, insumos y horas.");
    private static readonly OpcionMenu OpIncidencias = new("incidencias", "Incidencias", Alerta, "Plagas y enfermedades reportadas en los cultivos.");
    private static readonly OpcionMenu OpInventario = new("inventario", "Inventario", Caja, "Insumos, herramientas y movimientos de bodega.");
    private static readonly OpcionMenu OpWiki = new("wiki-epa", "Wiki EPA", Libro, "Enfermedades, plagas y arvenses con síntomas y manejo.");
    private static readonly OpcionMenu OpConexiones = new("conexiones", "Conexiones", Conexiones, "Estaciones IoT y sensores conectados por MQTT.");
    private static readonly OpcionMenu OpAnomalias = new("anomalias", "Anomalías", Alerta, "Historial de lecturas fuera de rango de los sensores, con filtros y exportación.");
    private static readonly OpcionMenu OpDrones = new("drones", "Drones", Dron, "Drones, vuelos y análisis NDVI.");
    private static readonly OpcionMenu OpReportes = new("reportes", "Reportes", Barras, "Reportes de producción, tareas y ventas.");

    public static IReadOnlyList<OpcionMenu> Aprendiz { get; } = new[]
    {
        new OpcionMenu("inicio", "Inicio", Inicio, "Tus tareas del día, alertas y novedades."),
        new OpcionMenu("mis-tareas", "Mis Tareas", Tareas, "Actividades que te asignó tu instructor y su estado de entrega."),
        new OpcionMenu("mis-novedades", "Mis Novedades", Mensaje, "Novedades que reportaste y la respuesta del instructor."),
        OpCultivos, OpLotes, OpActividades, OpIncidencias, OpInventario, OpWiki, OpConexiones, OpDrones,
        new OpcionMenu("agrobot", "Consultas / AgroBot", Bot, "Asistente agrícola con IA: preguntas y análisis de fotos."),
    };

    public static IReadOnlyList<OpcionMenu> Instructor { get; } = new[]
    {
        new OpcionMenu("inicio", "Inicio", Inicio, "Panel del instructor: fichas, entregas por revisar y novedades."),
        new OpcionMenu("mis-fichas", "Mis fichas", Birrete, "Fichas a cargo, aprendices y su avance."),
        new OpcionMenu("por-revisar", "Por revisar", Check, "Tareas entregadas por los aprendices pendientes de aprobar o devolver."),
        new OpcionMenu("novedades", "Novedades", Bandeja, "Novedades reportadas por los aprendices."),
        OpActividades, OpCultivos, OpLotes, OpIncidencias,
        new OpcionMenu("tratamientos", "Tratamientos", Matraz, "Tratamientos aplicados a las incidencias."),
        OpInventario, OpDrones, OpConexiones, OpAnomalias, OpWiki, OpReportes,
        new OpcionMenu("agrobot", "Consultas", Bot, "Asistente agrícola con IA: preguntas y análisis de fotos."),
    };

    public static IReadOnlyList<OpcionMenu> Administrador { get; } = new[]
    {
        new OpcionMenu("inicio", "Dashboard Admin", Barras, "Resumen general del sistema: usuarios, cultivos, sensores y vuelos."),
        new OpcionMenu("solicitudes", "Solicitudes de acceso", UsuarioCheck, "Instructores y administradores pendientes de aprobación."),
        new OpcionMenu("unidades", "Unidades Productivas", Brote, "Unidades productivas, áreas y estado."),
        OpCultivos,
        new OpcionMenu("usuarios", "Gestión de Usuarios", Usuarios, "Usuarios del sistema, roles y estado de las cuentas."),
        new OpcionMenu("roles", "Roles y Permisos", Escudo, "Permisos de cada rol por módulo."),
        new OpcionMenu("programas", "Programas SENA", Birrete, "Programas de formación y fichas."),
        OpConexiones, OpAnomalias, OpDrones, OpInventario, OpWiki, OpReportes,
        new OpcionMenu("agrobot", "Consultas", Bot, "Asistente agrícola con IA: preguntas y análisis de fotos."),
        new OpcionMenu("config-sistema", "Config. Sistema", Ajustes, "Configuración global del sistema."),
    };

    public static IReadOnlyList<OpcionMenu> Para(RolUsuario rol)
    {
        var lista = rol switch
        {
            RolUsuario.Administrador => Administrador,
            RolUsuario.Instructor => Instructor,
            RolUsuario.Aprendiz => Aprendiz,
            _ => SinTareas(),
        };
        return Permitidas(lista, SesionActual.Usuario);
    }

    public static bool PuedeAbrir(string clave, Sesion? sesion) =>
        sesion == null || !Requisitos.TryGetValue(clave, out var permisos) || permisos.Any(sesion.Puede);

    private static IReadOnlyList<OpcionMenu> Permitidas(IReadOnlyList<OpcionMenu> lista, Sesion? sesion) =>
        lista.Where(op => PuedeAbrir(op.Clave, sesion)).ToList();

    private static IReadOnlyList<OpcionMenu> SinTareas()
    {
        var lista = new List<OpcionMenu>();
        foreach (var op in Aprendiz)
        {
            if (op.Clave is not ("mis-tareas" or "mis-novedades")) lista.Add(op);
        }
        return lista;
    }

    public static string Etiqueta(RolUsuario rol) => rol switch
    {
        RolUsuario.Administrador => "Administrador",
        RolUsuario.Instructor => "Instructor",
        RolUsuario.Aprendiz => "Aprendiz",
        _ => "Usuario",
    };
}
