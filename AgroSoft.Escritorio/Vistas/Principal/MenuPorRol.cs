using System.Collections.Generic;
using System.Linq;
using AgroSoft.Escritorio.Api;

namespace AgroSoft.Escritorio.Vistas.Principal;

/// <param name="Seccion">Si empieza un grupo, el título pequeño que va encima (Mi trabajo, Producción...).</param>
public record OpcionMenu(string Clave, string Titulo, string Icono, string Descripcion, string? Seccion = null);

public static class MenuPorRol
{
    private const string Inicio = "House";
    private const string Tareas = "ClipboardList";
    private const string Mensaje = "MessageSquare";
    private const string Hoja = "Leaf";
    private const string Mapa = "Map";
    private const string Alerta = "TriangleExclamationPoint";
    private const string Caja = "Package";
    private const string Libro = "BookOpen";
    private const string Conexiones = "Cable";
    private const string Dron = "Drone";
    private const string Bot = "Bot";
    private const string Birrete = "GraduationCap";
    private const string Check = "CircleCheck";
    private const string Bandeja = "Inbox";
    private const string Matraz = "FlaskConical";
    private const string Barras = "ChartColumn";
    private const string UsuarioCheck = "UserCheck";
    private const string Brote = "Sprout";
    private const string Usuarios = "Users";
    private const string Escudo = "Shield";
    private const string Ajustes = "SlidersHorizontal";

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
        ["conexiones"] = new[] { "sensores.ver", "sensores.gestionar", "usuarios.gestionar" },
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
    private static readonly OpcionMenu OpActividades = new("actividades", "Actividades", "Activity", "Siembras, fertilizaciones y cosechas con responsables, insumos y horas.");
    private static readonly OpcionMenu OpIncidencias = new("incidencias", "Incidencias", Alerta, "Plagas y enfermedades reportadas en los cultivos.");
    private static readonly OpcionMenu OpInventario = new("inventario", "Inventario", Caja, "Insumos, herramientas y movimientos de bodega.");
    private static readonly OpcionMenu OpWiki = new("wiki-epa", "Wiki EPA", Libro, "Enfermedades, plagas y arvenses con síntomas y manejo.");
    private static readonly OpcionMenu OpConexiones = new("conexiones", "Conexiones", Conexiones, "Protocolos, sensores y alertas en tiempo real.");
    private static readonly OpcionMenu OpDrones = new("drones", "Drones", Dron, "Drones, vuelos y análisis NDVI.");
    private static readonly OpcionMenu OpAlertas = new("alertas", "Alertas", "TriangleExclamationPoint", "Sensores fuera de rango, stock bajo y tareas por vencer.");
    private static readonly OpcionMenu OpReportes = new("reportes", "Reportes", Barras, "Reportes de producción, tareas y ventas.");

    // Agrupados por sección, como en la web
    private static OpcionMenu Con(OpcionMenu op, string seccion) => op with { Seccion = seccion };

    public static IReadOnlyList<OpcionMenu> Aprendiz { get; } = new[]
    {
        new OpcionMenu("inicio", "Inicio", Inicio, "Tus tareas del día, alertas y novedades.", "Mi trabajo"),
        new OpcionMenu("mis-tareas", "Mis Tareas", Tareas, "Actividades que te asignó tu instructor y su estado de entrega."),
        new OpcionMenu("mis-novedades", "Mis Novedades", "CircleExclamationPoint", "Novedades que reportaste y la respuesta del instructor."),
        Con(OpCultivos, "Producción"), OpLotes, OpActividades, OpIncidencias, OpInventario,
        Con(OpConexiones, "Monitoreo"), OpDrones, OpAlertas,
        Con(OpWiki, "Consulta"),
        new OpcionMenu("agrobot", "Consultas / AgroBot", Bot, "Asistente agrícola con IA: preguntas y análisis de fotos."),
    };

    public static IReadOnlyList<OpcionMenu> Instructor { get; } = new[]
    {
        new OpcionMenu("inicio", "Inicio", Inicio, "Panel del instructor: fichas, entregas por revisar y novedades.", "Mi trabajo"),
        new OpcionMenu("mis-fichas", "Mis fichas", Birrete, "Fichas a cargo, aprendices y su avance."),
        new OpcionMenu("por-revisar", "Por revisar", Check, "Tareas entregadas por los aprendices pendientes de aprobar o devolver."),
        new OpcionMenu("novedades", "Novedades", Bandeja, "Novedades reportadas por los aprendices."),
        Con(OpActividades, "Producción"), OpCultivos, OpLotes, OpIncidencias,
        new OpcionMenu("tratamientos", "Tratamientos", Matraz, "Tratamientos aplicados a las incidencias."),
        OpInventario,
        Con(OpConexiones, "Monitoreo"), OpDrones, OpAlertas,
        Con(OpReportes, "Consulta"), OpWiki,
        new OpcionMenu("agrobot", "Consultas", Bot, "Asistente agrícola con IA: preguntas y análisis de fotos."),
    };

    public static IReadOnlyList<OpcionMenu> Administrador { get; } = new[]
    {
        new OpcionMenu("inicio", "Dashboard Admin", "LayoutDashboard", "Resumen general del sistema: usuarios, cultivos, sensores y vuelos.", "Gestión"),
        new OpcionMenu("solicitudes", "Solicitudes de acceso", UsuarioCheck, "Instructores y administradores pendientes de aprobación."),
        new OpcionMenu("usuarios", "Gestión de Usuarios", Usuarios, "Usuarios del sistema, roles y estado de las cuentas."),
        new OpcionMenu("roles", "Roles y Permisos", Escudo, "Permisos de cada rol por módulo."),
        new OpcionMenu("programas", "Programas SENA", Birrete, "Programas de formación y fichas."),
        new OpcionMenu("unidades", "Unidades Productivas", Brote, "Unidades productivas, áreas y estado.", "Producción"),
        OpCultivos, OpInventario,
        Con(OpConexiones, "Monitoreo"), OpDrones,
        Con(OpReportes, "Consulta"), OpWiki,
        new OpcionMenu("agrobot", "Consultas", Bot, "Asistente agrícola con IA: preguntas y análisis de fotos."),
        new OpcionMenu("config-sistema", "Config. Sistema", Ajustes, "Configuración global del sistema.", "Sistema"),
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

    // Si se oculta la primera opción de una sección, su título pasa a la siguiente visible
    private static IReadOnlyList<OpcionMenu> Permitidas(IReadOnlyList<OpcionMenu> lista, Sesion? sesion)
    {
        var resultado = new List<OpcionMenu>();
        string? pendiente = null;
        foreach (var op in lista)
        {
            if (!PuedeAbrir(op.Clave, sesion))
            {
                pendiente = op.Seccion ?? pendiente;
                continue;
            }
            resultado.Add(op.Seccion == null && pendiente != null ? op with { Seccion = pendiente } : op);
            pendiente = null;
        }
        return resultado;
    }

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
