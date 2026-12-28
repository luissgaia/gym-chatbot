namespace Gimnasio.CORE.Lib;

public sealed class AccionModuloDefinicion
{
    public string Id { get; init; } = string.Empty;
    public string Operacion { get; init; } = string.Empty;
    public string Entidad { get; init; } = string.Empty;
    public string Etiqueta { get; init; } = string.Empty;
    public string DescripcionBase { get; init; } = string.Empty;
}

public sealed class ModuloDefinicion
{
    public string Id { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public string Ruta { get; init; } = string.Empty;
    public string Descripcion { get; init; } = string.Empty;
    public IReadOnlyList<string> Aliases { get; init; } = Array.Empty<string>();
    public IReadOnlyList<AccionModuloDefinicion> Acciones { get; init; } = Array.Empty<AccionModuloDefinicion>();
}

/// <summary>
/// Catálogo único de módulos y acciones del gimnasio. Lo usan la API para
/// validar/registrar acciones, el asistente para navegación y la app como
/// contrato de referencia.
/// </summary>
public static class CatalogoModulos
{
    public static readonly IReadOnlyList<ModuloDefinicion> Modulos = new[]
    {
        new ModuloDefinicion
        {
            Id = "inicio", Nombre = "Panel general", Ruta = "inicio",
            Descripcion = "Resumen operativo del gimnasio y cierre de jornada.",
            Aliases = new[] { "inicio", "panel", "panel general", "dashboard", "jornada" },
            Acciones = new[]
            {
                new AccionModuloDefinicion { Id = "registrar_jornada", Operacion = OperacionBitacora.Registro, Entidad = "Jornada", Etiqueta = "Registrar cierre de jornada", DescripcionBase = "Cierre de jornada registrado" }
            }
        },
        new ModuloDefinicion
        {
            Id = "socios", Nombre = "Socios", Ruta = "socios",
            Descripcion = "Altas, actualizaciones y bajas de socios.",
            Aliases = new[] { "socios", "socio", "miembros", "miembro", "clientes", "cliente" },
            Acciones = new[]
            {
                new AccionModuloDefinicion { Id = "alta_socio", Operacion = OperacionBitacora.Alta, Entidad = "Socio", Etiqueta = "Registrar alta de socio", DescripcionBase = "Alta de socio" },
                new AccionModuloDefinicion { Id = "actualizar_contacto", Operacion = OperacionBitacora.Actualizacion, Entidad = "Socio", Etiqueta = "Actualizar contacto", DescripcionBase = "Actualización de contacto de socio" },
                new AccionModuloDefinicion { Id = "baja_socio", Operacion = OperacionBitacora.Baja, Entidad = "Socio", Etiqueta = "Dar de baja socio", DescripcionBase = "Baja de socio" }
            }
        },
        new ModuloDefinicion
        {
            Id = "membresias", Nombre = "Membresías", Ruta = "membresias",
            Descripcion = "Renovaciones, cambios de plan y cancelaciones.",
            Aliases = new[] { "membresias", "membresia", "renovaciones", "suscripciones" },
            Acciones = new[]
            {
                new AccionModuloDefinicion { Id = "renovar_membresia", Operacion = OperacionBitacora.Actualizacion, Entidad = "Membresia", Etiqueta = "Renovar membresía", DescripcionBase = "Renovación de membresía" },
                new AccionModuloDefinicion { Id = "cambiar_plan", Operacion = OperacionBitacora.Actualizacion, Entidad = "Membresia", Etiqueta = "Cambiar plan", DescripcionBase = "Cambio de plan de membresía" },
                new AccionModuloDefinicion { Id = "cancelar_membresia", Operacion = OperacionBitacora.Baja, Entidad = "Membresia", Etiqueta = "Cancelar membresía", DescripcionBase = "Cancelación de membresía" }
            }
        },
        new ModuloDefinicion
        {
            Id = "pagos", Nombre = "Pagos", Ruta = "pagos",
            Descripcion = "Cobros, reembolsos y facturación.",
            Aliases = new[] { "pagos", "pago", "cobros", "cobro", "caja", "facturacion", "facturas" },
            Acciones = new[]
            {
                new AccionModuloDefinicion { Id = "registrar_pago", Operacion = OperacionBitacora.Registro, Entidad = "Pago", Etiqueta = "Registrar pago", DescripcionBase = "Pago registrado" },
                new AccionModuloDefinicion { Id = "reembolsar_pago", Operacion = OperacionBitacora.Reembolso, Entidad = "Pago", Etiqueta = "Reembolsar pago", DescripcionBase = "Reembolso de pago" },
                new AccionModuloDefinicion { Id = "emitir_factura", Operacion = OperacionBitacora.Registro, Entidad = "Factura", Etiqueta = "Emitir factura", DescripcionBase = "Factura emitida" }
            }
        },
        new ModuloDefinicion
        {
            Id = "clases", Nombre = "Clases", Ruta = "clases",
            Descripcion = "Programación de clases, reservas y cancelaciones.",
            Aliases = new[] { "clases", "clase", "reservas", "sesiones" },
            Acciones = new[]
            {
                new AccionModuloDefinicion { Id = "programar_clase", Operacion = OperacionBitacora.Alta, Entidad = "Clase", Etiqueta = "Programar clase", DescripcionBase = "Clase programada" },
                new AccionModuloDefinicion { Id = "inscribir_clase", Operacion = OperacionBitacora.Inscripcion, Entidad = "Reserva", Etiqueta = "Inscribir socio a clase", DescripcionBase = "Inscripción a clase" },
                new AccionModuloDefinicion { Id = "cancelar_clase", Operacion = OperacionBitacora.Baja, Entidad = "Clase", Etiqueta = "Cancelar clase", DescripcionBase = "Clase cancelada" }
            }
        },
        new ModuloDefinicion
        {
            Id = "entrenadores", Nombre = "Entrenadores", Ruta = "entrenadores",
            Descripcion = "Asignaciones, horarios y evaluaciones del equipo de entrenadores.",
            Aliases = new[] { "entrenadores", "entrenador", "coaches", "coach", "personal trainer" },
            Acciones = new[]
            {
                new AccionModuloDefinicion { Id = "asignar_entrenador", Operacion = OperacionBitacora.Asignacion, Entidad = "Entrenador", Etiqueta = "Asignar entrenador", DescripcionBase = "Asignación de entrenador" },
                new AccionModuloDefinicion { Id = "cambiar_horario", Operacion = OperacionBitacora.Actualizacion, Entidad = "Horario", Etiqueta = "Cambiar horario", DescripcionBase = "Cambio de horario de entrenador" },
                new AccionModuloDefinicion { Id = "registrar_evaluacion", Operacion = OperacionBitacora.Registro, Entidad = "Evaluacion", Etiqueta = "Registrar evaluación física", DescripcionBase = "Evaluación física registrada" }
            }
        },
        new ModuloDefinicion
        {
            Id = "asistencia", Nombre = "Asistencia", Ruta = "asistencia",
            Descripcion = "Accesos del día y faltas o incidencias.",
            Aliases = new[] { "asistencia", "asistencias", "accesos", "checkin", "check-in" },
            Acciones = new[]
            {
                new AccionModuloDefinicion { Id = "registrar_acceso", Operacion = OperacionBitacora.Registro, Entidad = "Asistencia", Etiqueta = "Registrar acceso", DescripcionBase = "Acceso registrado" },
                new AccionModuloDefinicion { Id = "marcar_falta", Operacion = OperacionBitacora.Registro, Entidad = "IncidenciaAsistencia", Etiqueta = "Marcar falta", DescripcionBase = "Falta o incidencia de asistencia registrada" }
            }
        },
        new ModuloDefinicion
        {
            Id = "rutinas", Nombre = "Rutinas", Ruta = "rutinas",
            Descripcion = "Creación, asignación y actualización de rutinas de ejercicio.",
            Aliases = new[] { "rutinas", "rutina", "programas de entrenamiento" },
            Acciones = new[]
            {
                new AccionModuloDefinicion { Id = "crear_rutina", Operacion = OperacionBitacora.Alta, Entidad = "Rutina", Etiqueta = "Crear rutina", DescripcionBase = "Rutina creada" },
                new AccionModuloDefinicion { Id = "asignar_rutina", Operacion = OperacionBitacora.Asignacion, Entidad = "Rutina", Etiqueta = "Asignar rutina", DescripcionBase = "Rutina asignada" },
                new AccionModuloDefinicion { Id = "actualizar_rutina", Operacion = OperacionBitacora.Actualizacion, Entidad = "Rutina", Etiqueta = "Actualizar rutina", DescripcionBase = "Rutina actualizada" }
            }
        },
        new ModuloDefinicion
        {
            Id = "nutricion", Nombre = "Nutrición", Ruta = "nutricion",
            Descripcion = "Planes nutricionales, asignación de dietas y mediciones.",
            Aliases = new[] { "nutricion", "plan nutricional", "planes nutricionales" },
            Acciones = new[]
            {
                new AccionModuloDefinicion { Id = "crear_plan", Operacion = OperacionBitacora.Alta, Entidad = "PlanNutricional", Etiqueta = "Crear plan nutricional", DescripcionBase = "Plan nutricional creado" },
                new AccionModuloDefinicion { Id = "asignar_dieta", Operacion = OperacionBitacora.Asignacion, Entidad = "Dieta", Etiqueta = "Asignar dieta", DescripcionBase = "Dieta asignada" },
                new AccionModuloDefinicion { Id = "registrar_medicion", Operacion = OperacionBitacora.Registro, Entidad = "Antropometria", Etiqueta = "Registrar medición", DescripcionBase = "Medición antropométrica registrada" }
            }
        },
        new ModuloDefinicion
        {
            Id = "inventario", Nombre = "Inventario", Ruta = "inventario",
            Descripcion = "Equipos, fallas y mantenimiento.",
            Aliases = new[] { "inventario", "equipos", "equipo", "maquinas", "mantenimiento" },
            Acciones = new[]
            {
                new AccionModuloDefinicion { Id = "registrar_equipo", Operacion = OperacionBitacora.Alta, Entidad = "Equipo", Etiqueta = "Registrar equipo", DescripcionBase = "Equipo registrado" },
                new AccionModuloDefinicion { Id = "reportar_falla", Operacion = OperacionBitacora.Registro, Entidad = "IncidenciaEquipo", Etiqueta = "Reportar falla", DescripcionBase = "Falla de equipo reportada" },
                new AccionModuloDefinicion { Id = "mantenimiento_equipo", Operacion = OperacionBitacora.Actualizacion, Entidad = "MantenimientoEquipo", Etiqueta = "Registrar mantenimiento", DescripcionBase = "Mantenimiento de equipo registrado" }
            }
        }
    };

    public static ModuloDefinicion? Buscar(string? modulo) =>
        Modulos.FirstOrDefault(m => string.Equals(m.Id, modulo, StringComparison.OrdinalIgnoreCase))
        ?? Modulos.FirstOrDefault(m =>
            m.Aliases.Any(a => string.Equals(Normalizar(a), Normalizar(modulo), StringComparison.Ordinal)));

    public static AccionModuloDefinicion? BuscarAccion(string modulo, string? accionId)
    {
        var definicion = Buscar(modulo);
        return definicion?.Acciones.FirstOrDefault(a =>
            string.Equals(a.Id, accionId, StringComparison.OrdinalIgnoreCase));
    }

    public static string Normalizar(string? texto)
    {
        var descompuesto = (texto ?? string.Empty).Normalize(System.Text.NormalizationForm.FormD);
        var sb = new System.Text.StringBuilder(descompuesto.Length);
        foreach (var c in descompuesto)
        {
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c)
                != System.Globalization.UnicodeCategory.NonSpacingMark)
            {
                sb.Append(char.ToLowerInvariant(c));
            }
        }
        return System.Text.RegularExpressions.Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
    }
}
