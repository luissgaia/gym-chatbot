using Gimnasio.CORE.Lib;
using Gimnasio.CORE.Models;
using Microsoft.EntityFrameworkCore;

namespace Gimnasio.INFRASTRUCTURE.Context;

/// <summary>Datos de ejemplo para que el chatbot tenga bitácora y el entorno local funcione sin SQL Server.</summary>
public static class BitacoraSeed
{
    public static async Task SembrarSiVaciaAsync(GimnasioContext context, CancellationToken ct = default)
    {
        if (await context.Bitacora.AnyAsync(ct))
        {
            return;
        }

        context.Bitacora.AddRange(Crear(DateTime.UtcNow));
        await context.SaveChangesAsync(ct);
    }

    public static List<RegistroBitacora> Crear(DateTime ahoraUtc)
    {
        var lista = new List<RegistroBitacora>();
        var ajuste = 0;

        RegistroBitacora Add(int diasAtras, int hora, int minuto, string usuario, string modulo, string operacion,
            string entidad, string? entidadId, string descripcion, object? detalle = null)
        {
            var fecha = new DateTime(ahoraUtc.Year, ahoraUtc.Month, ahoraUtc.Day, 0, 0, 0, DateTimeKind.Utc)
                .AddDays(-diasAtras).AddHours(hora).AddMinutes(minuto);
            if (fecha > ahoraUtc)
            {
                fecha = ahoraUtc.AddMinutes(-(++ajuste % 50) - 5);
            }
            return new RegistroBitacora
            {
                Usuario = usuario,
                Modulo = modulo,
                Operacion = operacion,
                Entidad = entidad,
                EntidadId = entidadId,
                Descripcion = descripcion,
                Detalle = detalle is null ? null : System.Text.Json.JsonSerializer.Serialize(detalle),
                FechaUtc = fecha,
                Ruta = $"/{modulo}",
                Archivado = false
            };
        }

        lista.Add(Add(0, 8, 10, "ana", "asistencia", OperacionBitacora.Registro, "Asistencia", "AS-2001",
            "Acceso registrado para socio #104 María López", new { socioId = 104, socio = "María López", metodo = "QR" }));
        lista.Add(Add(0, 8, 25, "ana", "asistencia", OperacionBitacora.Registro, "Asistencia", "AS-2002",
            "Acceso registrado para socio #112 Carlos Ruiz", new { socioId = 112, socio = "Carlos Ruiz", metodo = "Huella" }));
        lista.Add(Add(0, 9, 5, "luis", "pagos", OperacionBitacora.Registro, "Pago", "PAG-1045",
            "Pago registrado de $850.00 para socio #104 María López, plan Mensual", new { socioId = 104, monto = 850m, moneda = "MXN", metodo = "Tarjeta", concepto = "Mensualidad" }));
        lista.Add(Add(0, 9, 40, "ana", "clases", OperacionBitacora.Inscripcion, "Reserva", "RES-510",
            "Inscripción de socio #112 Carlos Ruiz a la clase Spinning 19:00", new { socioId = 112, clase = "Spinning", horario = "19:00", instructor = "Laura" }));
        lista.Add(Add(0, 10, 15, "carla", "nutricion", OperacionBitacora.Asignacion, "Dieta", "DIE-204",
            "Dieta hipocalórica de 1500 kcal asignada a socio #104 María López", new { socioId = 104, dieta = "1500 kcal", plan = "Descenso de peso" }));
        lista.Add(Add(0, 11, 0, "luis", "socios", OperacionBitacora.Alta, "Socio", "SOC-131",
            "Alta de socio #131 Diego Hernández con plan Básico", new { socioId = 131, nombre = "Diego Hernández", plan = "Básico" }));

        lista.Add(Add(1, 9, 0, "ana", "socios", OperacionBitacora.Actualizacion, "Socio", "SOC-104",
            "Actualización de contacto del socio #104 María López", new { socioId = 104, telefono = "477-555-0104" }));
        lista.Add(Add(1, 10, 30, "luis", "membresias", OperacionBitacora.Actualizacion, "Membresia", "MEM-104",
            "Renovación de membresía Mensual del socio #104 María López", new { socioId = 104, plan = "Mensual", vigencia = "30 días" }));
        lista.Add(Add(1, 12, 0, "carla", "entrenadores", OperacionBitacora.Registro, "Evaluacion", "EVA-104",
            "Evaluación física registrada para socio #104 María López con entrenador Bruno", new { socioId = 104, entrenador = "Bruno", pesoKg = 68.4, grasaPct = 24.1 }));
        lista.Add(Add(1, 17, 15, "ana", "inventario", OperacionBitacora.Registro, "IncidenciaEquipo", "EQ-12",
            "Falla reportada en caminadora #12: banda desgastada", new { equipoId = "EQ-12", equipo = "Caminadora", severidad = "Media" }));
        lista.Add(Add(1, 18, 0, "luis", "rutinas", OperacionBitacora.Asignacion, "Rutina", "RUT-301",
            "Rutina de fuerza 3 días asignada a socio #112 Carlos Ruiz", new { socioId = 112, rutina = "Fuerza 3 días", nivel = "Intermedio" }));
        lista.Add(Add(1, 18, 45, "ana", "clases", OperacionBitacora.Alta, "Clase", "CLA-22",
            "Clase de Yoga programada para mañana 07:00 con instructora Sofía", new { clase = "Yoga", horario = "07:00", cupo = 15 }));

        lista.Add(Add(2, 8, 30, "ana", "asistencia", OperacionBitacora.Registro, "Asistencia", "AS-1990",
            "Acceso registrado para socio #104 María López", new { socioId = 104, socio = "María López" }));
        lista.Add(Add(2, 9, 10, "luis", "pagos", OperacionBitacora.Registro, "Pago", "PAG-1044",
            "Pago registrado de $850.00 para socio #112 Carlos Ruiz, plan Mensual", new { socioId = 112, monto = 850m, moneda = "MXN", metodo = "Efectivo" }));
        lista.Add(Add(2, 10, 0, "carla", "nutricion", OperacionBitacora.Registro, "Antropometria", "ANT-112",
            "Medición antropométrica registrada para socio #112 Carlos Ruiz: 82.5 kg, 18.2% grasa", new { socioId = 112, pesoKg = 82.5, grasaPct = 18.2 }));
        lista.Add(Add(2, 11, 20, "luis", "socios", OperacionBitacora.Alta, "Socio", "SOC-130",
            "Alta de socio #130 Sofía Ramírez con plan Premium", new { socioId = 130, nombre = "Sofía Ramírez", plan = "Premium" }));
        lista.Add(Add(2, 16, 0, "ana", "clases", OperacionBitacora.Baja, "Clase", "CLA-18",
            "Cancelación de la clase de Pilates de las 18:00 por baja asistencia", new { clase = "Pilates", horario = "18:00", motivo = "Baja asistencia" }));
        lista.Add(Add(2, 17, 30, "luis", "inventario", OperacionBitacora.Actualizacion, "MantenimientoEquipo", "EQ-12",
            "Mantenimiento registrado en caminadora #12", new { equipoId = "EQ-12", tipo = "Cambio de banda" }));

        lista.Add(Add(3, 9, 0, "carla", "nutricion", OperacionBitacora.Alta, "PlanNutricional", "PLAN-15",
            "Plan nutricional 'Menú semanal equilibrado' creado", new { calorias = 2000, objetivo = "Mantenimiento" }));
        lista.Add(Add(3, 9, 45, "carla", "nutricion", OperacionBitacora.Asignacion, "Dieta", "DIE-201",
            "Dieta de 1500 kcal asignada a socio #112 Carlos Ruiz", new { socioId = 112, dieta = "1500 kcal" }));
        lista.Add(Add(3, 11, 0, "luis", "pagos", OperacionBitacora.Registro, "Factura", "FAC-8801",
            "Factura FAC-8801 emitida para socio #130 Sofía Ramírez por $1,200.00", new { socioId = 130, folio = "FAC-8801", monto = 1200m }));
        lista.Add(Add(3, 12, 15, "ana", "socios", OperacionBitacora.Baja, "Socio", "SOC-88",
            "Baja de socio #88 Roberto Díaz solicitada por el socio", new { socioId = 88, motivo = "Cambio de ciudad" }));
        lista.Add(Add(3, 13, 0, "ana", "entrenadores", OperacionBitacora.Asignacion, "Entrenador", "ENT-03",
            "Entrenador Bruno asignado a socio #131 Diego Hernández", new { socioId = 131, entrenador = "Bruno" }));
        lista.Add(Add(3, 18, 30, "luis", "rutinas", OperacionBitacora.Alta, "Rutina", "RUT-305",
            "Rutina 'Hipertrofia intermedia 3 días' creada", new { nivel = "Intermedio", dias = 3, objetivo = "Hipertrofia" }));
        lista.Add(Add(3, 19, 0, "ana", "inicio", OperacionBitacora.Registro, "Jornada", "JOR-2026-01",
            "Cierre de jornada registrado: 134 accesos, 12 pagos, 18 clases", new { accesos = 134, pagos = 12, clases = 18 }));

        lista.Add(Add(4, 8, 15, "ana", "asistencia", OperacionBitacora.Registro, "Asistencia", "AS-1950",
            "Acceso registrado para socio #130 Sofía Ramírez", new { socioId = 130 }));
        lista.Add(Add(4, 10, 40, "luis", "pagos", OperacionBitacora.Reembolso, "Pago", "PAG-1038",
            "Reembolso de $425.00 registrado para socio #88 Roberto Díaz", new { socioId = 88, monto = 425m, motivo = "Baja de socio" }));
        lista.Add(Add(4, 12, 0, "carla", "nutricion", OperacionBitacora.Asignacion, "Dieta", "DIE-205",
            "Menú semanal equilibrado asignado a socio #130 Sofía Ramírez", new { socioId = 130, dieta = "Menú semanal 2000 kcal" }));
        lista.Add(Add(4, 16, 0, "ana", "clases", OperacionBitacora.Inscripcion, "Reserva", "RES-495",
            "Inscripción de socio #104 María López a la clase Funcional 18:00", new { socioId = 104, clase = "Funcional", horario = "18:00" }));
        lista.Add(Add(4, 17, 0, "luis", "entrenadores", OperacionBitacora.Actualizacion, "Horario", "HOR-02",
            "Cambio de horario de la entrenadora Laura a turno matutino", new { entrenador = "Laura", nuevoHorario = "06:00-14:00" }));
        lista.Add(Add(4, 18, 30, "ana", "inventario", OperacionBitacora.Alta, "Equipo", "EQ-15",
            "Alta de equipo EQ-15: bicicleta estática nueva", new { equipoId = "EQ-15", tipo = "Bicicleta estática", marca = "Spinning Pro" }));

        lista.Add(Add(5, 9, 0, "luis", "membresias", OperacionBitacora.Baja, "Membresia", "MEM-88",
            "Cancelación de membresía Trimestral del socio #88 Roberto Díaz", new { socioId = 88, plan = "Trimestral" }));
        lista.Add(Add(5, 10, 0, "ana", "socios", OperacionBitacora.Alta, "Socio", "SOC-129",
            "Alta de socio #129 Valeria Ortiz con plan Premium", new { socioId = 129, nombre = "Valeria Ortiz", plan = "Premium" }));
        lista.Add(Add(5, 12, 30, "carla", "nutricion", OperacionBitacora.Registro, "Antropometria", "ANT-129",
            "Medición antropométrica registrada para socio #129 Valeria Ortiz: 61.0 kg, 22.0% grasa", new { socioId = 129, pesoKg = 61.0, grasaPct = 22.0 }));
        lista.Add(Add(5, 17, 45, "luis", "pagos", OperacionBitacora.Registro, "Pago", "PAG-1036",
            "Pago registrado de $1,200.00 para socio #129 Valeria Ortiz, plan Premium", new { socioId = 129, monto = 1200m, moneda = "MXN" }));
        lista.Add(Add(5, 18, 15, "ana", "asistencia", OperacionBitacora.Registro, "IncidenciaAsistencia", "INA-104",
            "Falta marcada para socio #104 María López en clase de Spinning", new { socioId = 104, clase = "Spinning", motivo = "Sin aviso" }));
        lista.Add(Add(5, 19, 0, "luis", "inventario", OperacionBitacora.Registro, "IncidenciaEquipo", "EQ-08",
            "Falla reportada en elíptica #8: sensor de pulso intermitente", new { equipoId = "EQ-08", equipo = "Elíptica", severidad = "Baja" }));

        lista.Add(Add(8, 10, 0, "sandbox", "inicio", OperacionBitacora.Registro, "Jornada", "JOR-2026-00",
            "Configuración inicial del sistema verificada", new { version = "1.0" }));
        lista.Add(Add(9, 11, 30, "luis", "rutinas", OperacionBitacora.Actualizacion, "Rutina", "RUT-301",
            "Rutina 'Fuerza 3 días' actualizada con variante de sentadilla", new { rutina = "Fuerza 3 días", ejercicio = "Sentadilla con barra" }));

        return lista;
    }
}
