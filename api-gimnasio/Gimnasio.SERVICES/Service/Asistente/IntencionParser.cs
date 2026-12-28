using System.Globalization;
using System.Text.RegularExpressions;
using Gimnasio.CORE.Lib;
using Gimnasio.CORE.Lib.Asistente;

namespace Gimnasio.SERVICES.Service.Asistente;

/// <summary>
/// Parser acotado del modo determinístico: reconoce saludo/ayuda, consultas de
/// bitácora (módulo, usuario, entidad, operación, periodo), consultas
/// documentales (ejercicios y dietas) y navegación a módulos.
/// </summary>
public static class IntencionParser
{
    private static readonly string[] TemasDocumentales =
    {
        "ejercicio", "ejercicios", "sentadilla", "press", "flexion", "dominada",
        "remo", "curl", "plancha", "hipertrofia", "musculo", "musculos", "rutina",
        "rutinas", "entrenamiento", "cardio", "estirar", "estiramiento", "dieta",
        "dietas", "caloria", "calorias", "kcal", "comida", "comidas", "desayuno",
        "cena", "menu", "alimento", "alimentos", "proteina", "hipocalorica",
        "adelgazar", "adelgazamiento", "nutricion", "receta", "recetas",
        "ejercicios sin gimnasio", "sin gimnasio", "enciclopedia", "kelloggs",
        "fammilia", "mieloma", "intensidad media", "d9", "peso muerto", "biserie",
        "triseie", "triserie", "circuito", "circuitos", "abdominales"
    };

    private static readonly string[] PistasNavegacion =
    {
        "donde", "donde puedo", "como puedo", "como registro", "como doy de alta",
        "como dar de alta", "como crear", "como creo", "como programo", "como asigno",
        "como cancelo", "como cobro", "como inscribo", "que modulo", "en que modulo",
        "cual es la ruta", "ruta para", "llevame a", "ir a", "pantalla para"
    };

    private static readonly string[] VerbosAccionNavegacion =
    {
        "registrar", "registro", "registra", "alta", "dar de alta", "doy de alta",
        "baja", "dar de baja", "renovar", "renovacion", "cambiar", "cambio",
        "cancelar", "cancelacion", "programar", "inscribir", "inscripcion",
        "asignar", "asignacion", "crear", "creo", "reportar", "reembolsar",
        "reembolso", "facturar", "factura", "mantenimiento", "cobrar", "pago",
        "marcar", "cerrar jornada", "cerrar el dia", "ver bitacora", "consultar bitacora"
    };

    private static readonly string[] PistasBitacora =
    {
        "bitacora", "acciones", "accion", "movimientos", "movimiento", "registros",
        "registro", "historial", "auditoria", "que paso", "que paso con", "que se hizo",
        "que hizo", "que hicieron", "quien hizo", "quien registro", "ultimos cambios",
        "ultimas acciones", "ultimos movimientos", "actividad", "se registraron",
        "se registro", "se hicieron", "se hizo", "se crearon", "se creo", "se dieron de alta",
        "se asignaron", "se cancelaron", "se reembolsaron", "se inscribieron"
    };

    private static readonly Dictionary<string, string[]> Entidades = new(StringComparer.Ordinal)
    {
        ["Socio"] = new[] { "socio", "socios" },
        ["Membresia"] = new[] { "membresia", "membresias" },
        ["Pago"] = new[] { "pago", "pagos", "cobro", "cobros" },
        ["Factura"] = new[] { "factura", "facturas" },
        ["Clase"] = new[] { "clase", "clases" },
        ["Reserva"] = new[] { "reserva", "reservas", "inscripcion", "inscripciones" },
        ["Entrenador"] = new[] { "entrenador", "entrenadores" },
        ["Horario"] = new[] { "horario", "horarios" },
        ["Evaluacion"] = new[] { "evaluacion", "evaluaciones" },
        ["Asistencia"] = new[] { "asistencia", "asistencias", "acceso", "accesos", "checkin" },
        ["IncidenciaAsistencia"] = new[] { "falta", "faltas", "incidencia de asistencia", "incidencias de asistencia" },
        ["Rutina"] = new[] { "rutina", "rutinas" },
        ["PlanNutricional"] = new[] { "plan nutricional", "planes nutricionales" },
        ["Dieta"] = new[] { "dieta", "dietas" },
        ["Antropometria"] = new[] { "medicion", "mediciones", "antropometria", "antropometrica" },
        ["Equipo"] = new[] { "equipo", "equipos", "maquina", "maquinas" },
        ["IncidenciaEquipo"] = new[] { "falla", "fallas", "incidencia de equipo", "incidencias de equipo" },
        ["MantenimientoEquipo"] = new[] { "mantenimiento", "mantenimientos" },
        ["Jornada"] = new[] { "jornada", "cierre de jornada" }
    };

    private static readonly Dictionary<string, string[]> Operaciones = new(StringComparer.Ordinal)
    {
        [OperacionBitacora.Alta] = new[] { "alta", "altas", "crear", "creo", "crearon", "se creo", "se crearon", "dieron de alta", "dio de alta" },
        [OperacionBitacora.Actualizacion] = new[] { "actualizacion", "actualizaron", "actualizo", "modificacion", "modificaron", "modifico", "cambio", "cambiaron", "renovacion", "renovaron", "renovo" },
        [OperacionBitacora.Baja] = new[] { "baja", "bajas", "cancelacion", "cancelaron", "cancelo", "eliminacion", "eliminaron", "elimino" },
        [OperacionBitacora.Registro] = new[] { "registro", "registraron", "registro de", "se registro", "se registraron", "registrados", "registradas", "registro" },
        [OperacionBitacora.Asignacion] = new[] { "asignacion", "asignaron", "asigno", "asignados", "asignadas", "asignar" },
        [OperacionBitacora.Inscripcion] = new[] { "inscripcion", "inscripciones", "inscribieron", "inscribio", "inscritos", "inscritas" },
        [OperacionBitacora.Reembolso] = new[] { "reembolso", "reembolsos", "reembolsaron", "reembolso" }
    };

    private static readonly string[] PalabrasUsuarioStop =
    {
        "hoy", "ayer", "antier", "semana", "mes", "ultimos", "ultimas", "ultima",
        "en", "del", "de", "la", "el", "los", "las", "con", "sin", "para", "por",
        "modulo", "bitacora", "acciones", "movimientos", "registros", "pago", "pagos",
        "socio", "socios", "clase", "clases", "rutina", "rutinas", "dieta", "dietas",
        "nutricion", "inventario", "asistencia", "entrenadores", "membresias", "inicio",
        "que", "cuantos", "cuantas", "total", "todos", "todas", "desde", "hasta",
        "esta", "este", "esa", "ese", "semana", "pasada", "proxima", "lunes",
        "martes", "miercoles", "jueves", "viernes", "sabado", "domingo"
    };

    private static readonly Regex FechaDmy = new(@"\b(\d{1,2})[/-](\d{1,2})[/-](\d{2,4})\b", RegexOptions.Compiled);
    private static readonly Regex FechaYmd = new(@"\b(\d{4})-(\d{2})-(\d{2})\b", RegexOptions.Compiled);
    private static readonly Regex CodigoEntidad = new(@"\b((?:SOC|PAG|MEM|CLA|RES|ENT|RUT|EQ|DIE|PLAN|EVA|ANT|FAC|AS|INA|JOR)-[A-Z0-9]+)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static IntencionConsulta Parse(string mensaje, string? usuarioSesion = null, DateTime? ahora = null)
    {
        var original = (mensaje ?? string.Empty).Trim();
        var texto = Normalizar(original);
        var intencion = new IntencionConsulta
        {
            Mensaje = original
        };
        if (texto.Length == 0)
        {
            return intencion;
        }

        var fechaBase = ahora ?? DateTime.UtcNow;
        var (desde, hasta, sinRango, rangoExplicito) = ExtraerRangoFechas(texto, fechaBase);
        intencion.Desde = desde;
        intencion.Hasta = hasta;
        intencion.SinRangoFechas = sinRango;

        // 1) Detalle por id de movimiento.
        var detalle = Regex.Match(texto,
            @"\b(?:movimiento|registro|accion)\s*(?:n(?:umero)?\.?\s*|#|id\s*)?(\d{1,7})\b");
        if (detalle.Success && int.TryParse(detalle.Groups[1].Value, out var idDetalle))
        {
            intencion.Tipo = "bitacora_detalle";
            intencion.RegistroId = idDetalle;
            intencion.PideDetalle = true;
            return intencion;
        }
        var detalle2 = Regex.Match(texto, @"\bdetalle\s+(?:del?\s+)?(?:registro|movimiento|accion)\s*(?:n(?:umero)?\.?\s*|#|id\s*)?(\d{1,7})\b");
        if (detalle2.Success && int.TryParse(detalle2.Groups[1].Value, out var idDetalle2))
        {
            intencion.Tipo = "bitacora_detalle";
            intencion.RegistroId = idDetalle2;
            intencion.PideDetalle = true;
            return intencion;
        }

        var esDocumental = EsDocumental(texto);
        var esNavegacion = EsNavegacion(texto, esDocumental);
        var esBitacora = EsBitacora(texto, esDocumental);

        // 2) Navegación guiada.
        if (esNavegacion)
        {
            intencion.Tipo = "navegacion";
            return intencion;
        }

        // 3) Consulta documental (ejercicios, cómo se hacen, beneficios, dietas).
        if (esDocumental && !esBitacora)
        {
            intencion.Tipo = "documental";
            intencion.DocumentoId = DetectarDocumento(texto);
            return intencion;
        }

        // 4) Consulta de bitácora.
        if (esBitacora)
        {
            intencion.Tipo = intencion.PideDetalle ? "bitacora_detalle" : "bitacora";
            intencion.Modulo = DetectarModulo(texto);
            if (intencion.SinRangoFechas && intencion.Modulo == "inicio"
                && Regex.IsMatch(texto, @"\b(?:desde|del|al)\s+(?:el\s+)?inicio\b"))
            {
                intencion.Modulo = null;
            }
            intencion.Entidad = DetectarEntidad(texto);
            intencion.Operacion = DetectarOperacion(texto);
            intencion.Usuario = DetectarUsuario(texto, usuarioSesion);
            intencion.EntidadId = DetectarEntidadId(texto, original);
            intencion.TextoBusqueda = DetectarBusqueda(original);
            // “socio 104” identifica entidad y no es texto libre.
            if (intencion.EntidadId is not null && intencion.TextoBusqueda is null
                && intencion.Entidad is null && intencion.Usuario is null)
            {
                intencion.Entidad = DetectarEntidad(texto);
            }
            var pideConteo = Regex.IsMatch(texto, @"\b(?:cuantos?|cuantas?|cuanto|cuanta|conteo|total|numero de)\b");
            intencion.PideConteo = pideConteo;
            intencion.PideResumen = Regex.IsMatch(texto, @"\b(?:resumen|resume|panorama|balance|en general|como va)\b")
                || (texto.Contains("que paso", StringComparison.Ordinal)
                    && intencion.Modulo is null && intencion.Usuario is null
                    && intencion.Entidad is null && intencion.TextoBusqueda is null);
            intencion.PideLista = Regex.IsMatch(texto, @"\b(?:lista|listado|muestrame|dame|ultimos?|ultimas?|recientes|ver|ensename)\b")
                || intencion.Modulo is not null || intencion.Usuario is not null
                || intencion.Entidad is not null || intencion.TextoBusqueda is not null;

            // Un usuario concreto implica lista de sus acciones, no resumen global.
            if (intencion.Operacion is null && intencion.Entidad is null
                && intencion.Modulo is null && intencion.Usuario is null
                && intencion.TextoBusqueda is null && intencion.EntidadId is null
                && !rangoExplicito)
            {
                intencion.PideResumen = true;
            }
            if (intencion.PideConteo && intencion.PideResumen && intencion.Modulo is null
                && intencion.Usuario is null && intencion.Entidad is null)
            {
                // “cuántas acciones hay” -> resumen con desglose.
                intencion.PideResumen = true;
            }
            // “mis acciones / mi actividad”.
            if (intencion.Usuario is null && Regex.IsMatch(texto, @"\b(?:mis acciones|mi actividad|mis movimientos|mis registros|lo que hice|que hice)\b"))
            {
                intencion.Usuario = usuarioSesion;
            }
            return intencion;
        }

        // 5) Saludo / ayuda.
        if (Regex.IsMatch(texto, @"\b(?:hola|buenos dias|buenas tardes|buenas noches|hey|saludos)\b")
            || Regex.IsMatch(texto, @"\b(?:ayuda|que puedes hacer|que sabes hacer|capacidades|opciones|comandos|como funcionas|en que me puedes ayudar)\b"))
        {
            intencion.Tipo = "saludo";
            return intencion;
        }

        intencion.Tipo = "desconocida";
        return intencion;
    }

    public static void CompletarConContexto(
        IntencionConsulta intencion,
        ContextoConversacion? contexto,
        string? usuarioSesion)
    {
        if (intencion.Tipo != "bitacora" || contexto is null)
        {
            return;
        }
        var esSeguimiento = Regex.IsMatch(Normalizar(intencion.Mensaje),
            @"^(?:y|e|tambien|ahora|luego|de esos|de esas|del mismo|de la misma|y los|y las)\b");
        if (string.Equals(contexto.Tipo, "bitacora", StringComparison.OrdinalIgnoreCase))
        {
            if (intencion.Modulo is null && (esSeguimiento || intencion.Usuario is null && intencion.Entidad is null && intencion.Operacion is null))
            {
                intencion.Modulo = contexto.Modulo;
            }
            if (esSeguimiento)
            {
                intencion.Usuario ??= contexto.Usuario;
                intencion.Entidad ??= contexto.Entidad;
                intencion.Operacion ??= contexto.Operacion;
            }
        }
        if (intencion.Usuario is null && Regex.IsMatch(Normalizar(intencion.Mensaje), @"\b(?:mis acciones|mi actividad|mis movimientos|lo que hice|que hice)\b"))
        {
            intencion.Usuario = usuarioSesion;
        }
    }

    private static bool EsDocumental(string texto)
    {
        if (TemasDocumentales.Any(t => ContienePalabra(texto, t)))
        {
            return true;
        }
        return Regex.IsMatch(texto, @"\b(?:como se hace|para que sirve|que beneficios|cuantas calorias|que contiene|que es la|que es el)\b.*\b(?:dieta|ejercicio|rutina|comida|alimento|entrenamiento)\b");
    }

    private static bool EsNavegacion(string texto, bool esDocumental)
    {
        if (texto.Contains("bitacora", StringComparison.Ordinal) || texto.Contains("auditoria", StringComparison.Ordinal))
        {
            if (Regex.IsMatch(texto, @"\b(?:donde|como|ver|consultar|revisar|entrar|ir|llevame|pantalla|ruta|modulo)\b"))
            {
                return true;
            }
        }
        var tienePista = PistasNavegacion.Any(p => texto.Contains(p, StringComparison.Ordinal))
            || Regex.IsMatch(texto, @"\b(?:donde|como)\s+(?:puedo\s+|debo\s+|se\s+)?(?:registrar|registro|doy de alta|dar de alta|crear|creo|programar|cancelar|asignar|inscribir|cobrar|reportar|reembolsar|facturar|marcar|cerrar)\b");
        if (!tienePista)
        {
            return false;
        }
        var tieneVerbo = VerbosAccionNavegacion.Any(v => texto.Contains(v, StringComparison.Ordinal));
        if (!tieneVerbo)
        {
            return false;
        }
        // “cómo se hace una sentadilla” o “dónde dice la dieta…” no son navegación.
        if (esDocumental && Regex.IsMatch(texto, @"\b(?:como se hace|como hacer|para que sirve|beneficios|calorias|que contiene|que dice|segun)\b"))
        {
            return false;
        }
        return true;
    }

    private static bool EsBitacora(string texto, bool esDocumental)
    {
        var tienePista = PistasBitacora.Any(p => texto.Contains(p, StringComparison.Ordinal));
        if (pideNavegacionODocSolo(texto, esDocumental))
        {
            // Si pide explícitamente ayuda documental sin pistas de bitácora, gana documental.
        }
        if (tienePista)
        {
            // “cuántas calorías tiene la dieta” contiene “cuantas” pero no pista de bitácora.
            return true;
        }
        var tieneModulo = DetectarModulo(texto) is not null;
        var tieneEntidad = DetectarEntidad(texto) is not null;
        var tieneUsuario = DetectarUsuario(texto, null) is not null;
        var pidioDatos = Regex.IsMatch(texto, @"\b(?:cuantos?|cuantas?|quien|cuando|ultimos?|ultimas?|lista|listado|dame|muestrame|total|hay|hubo|existen)\b");
        if (esDocumental && !tienePista)
        {
            return false;
        }
        var esSeguimientoCorto = Regex.IsMatch(texto, @"^(?:y|e|tambien|ahora|luego)\b")
            && (tieneModulo || tieneEntidad || DetectarOperacion(texto) is not null);
        return (tieneModulo || tieneEntidad || tieneUsuario)
            && (pidioDatos || esSeguimientoCorto || Regex.IsMatch(texto, @"\b(?:que paso|paso en|movimientos|registros|acciones)\b"));
    }

    private static bool pideNavegacionODocSolo(string texto, bool esDocumental)
    {
        return esDocumental && !texto.Contains("bitacora", StringComparison.Ordinal);
    }

    private static string? DetectarModulo(string texto)
    {
        string? mejor = null;
        var largo = 0;
        foreach (var modulo in CatalogoModulos.Modulos)
        {
            foreach (var alias in modulo.Aliases.Append(modulo.Id).Append(modulo.Nombre))
            {
                var normalizado = Normalizar(alias);
                if (normalizado.Length <= largo)
                {
                    continue;
                }
                if (ContienePalabra(texto, normalizado))
                {
                    mejor = modulo.Id;
                    largo = normalizado.Length;
                }
            }
        }
        return mejor;
    }

    private static string? DetectarEntidad(string texto)
    {
        string? mejor = null;
        var largo = 0;
        foreach (var par in Entidades)
        {
            foreach (var alias in par.Value)
            {
                if (alias.Length > largo && ContienePalabra(texto, alias))
                {
                    mejor = par.Key;
                    largo = alias.Length;
                }
            }
        }
        return mejor;
    }

    private static string? DetectarOperacion(string texto)
    {
        string? mejor = null;
        var largo = 0;
        foreach (var par in Operaciones)
        {
            foreach (var alias in par.Value)
            {
                if (alias.Length > largo && ContienePalabra(texto, alias))
                {
                    // “registrar pago” es navegación y ya se resolvió; “pago registrado” es REGISTRO.
                    if (par.Key == OperacionBitacora.Registro && alias == "registro" && texto.Contains("se registro", StringComparison.Ordinal))
                    {
                        mejor = par.Key;
                        largo = 100;
                        continue;
                    }
                    mejor = par.Key;
                    largo = alias.Length;
                }
            }
        }
        // “pagos registrados” / “socios dados de alta”.
        if (mejor is null && Regex.IsMatch(texto, @"\b(?:registrados?|registradas?)\b"))
        {
            return OperacionBitacora.Registro;
        }
        if (mejor is null && Regex.IsMatch(texto, @"\b(?:dados? de alta|dadas? de alta)\b"))
        {
            return OperacionBitacora.Alta;
        }
        // “alta de socio” es ALTA.
        if (mejor is null && Regex.IsMatch(texto, @"\b(?:altas?|bajas?)\b"))
        {
            return texto.Contains("baja", StringComparison.Ordinal) ? OperacionBitacora.Baja : OperacionBitacora.Alta;
        }
        // Evitar que la palabra “asignar” de una pregunta de navegación o “asignación” de módulo contamine;
        // aquí ya estamos en bitácora.
        return mejor;
    }

    private static string? DetectarUsuario(string texto, string? usuarioSesion)
    {
        var m = Regex.Match(texto, @"\b(?:que|que)\s+(?:hizo|hicieron|realizo|realizaron|ha hecho|han hecho)\s+([a-z0-9._-]+)(?:\s+([a-z0-9._-]+))?");
        if (!m.Success)
        {
            m = Regex.Match(texto, @"\b(?:acciones|movimientos|registros|actividad|historial)\s+(?:de|del|por|hechas por|realizadas por|realizados por)\s+([a-z0-9._-]+)(?:\s+([a-z0-9._-]+))?");
        }
        if (!m.Success)
        {
            m = Regex.Match(texto, @"\b(?:usuario|user)\s+([a-z0-9._-]+)");
        }
        if (!m.Success)
        {
            m = Regex.Match(texto, @"\b(?:hecho|realizado|registrado)\s+por\s+([a-z0-9._-]+)");
        }
        if (!m.Success)
        {
            return null;
        }
        var primero = m.Groups[1].Value.Trim();
        if (string.IsNullOrWhiteSpace(primero) || PalabrasUsuarioStop.Contains(primero)
            || DetectarModulo(primero) is not null && primero != "inicio")
        {
            return null;
        }
        var nombre = primero;
        if (m.Groups[2].Success)
        {
            var segundo = m.Groups[2].Value.Trim();
            if (!string.IsNullOrWhiteSpace(segundo) && !PalabrasUsuarioStop.Contains(segundo)
                && DetectarModulo(segundo) is null && !Regex.IsMatch(segundo, @"^\d+$"))
            {
                nombre = $"{primero} {segundo}";
            }
        }
        return usuarioSesion is not null && Normalizar(nombre) == "mi" ? usuarioSesion : nombre;
    }

    private static string? DetectarEntidadId(string texto, string original)
    {
        var codigo = CodigoEntidad.Match(original);
        if (codigo.Success)
        {
            return codigo.Groups[1].Value.ToUpperInvariant();
        }
        var m = Regex.Match(texto,
            @"\b(?:socio|socios|pago|pagos|clase|clases|rutina|rutinas|equipo|equipos|membresia|membresias|reserva|reservas|factura|facturas|dieta|dietas|plan|planes|evaluacion|medicion|registro|movimiento)\s*(?:#|n(?:umero)?\.?\s*|id\s*)?(\d{1,6})\b");
        return m.Success ? m.Groups[1].Value : null;
    }

    private static string? DetectarBusqueda(string original)
    {
        var m = Regex.Match(original, @"\b(?:buscar|busca|buscando|que contenga|con texto)\s+[«""']?(.+?)[»""']?$", RegexOptions.IgnoreCase);
        if (!m.Success)
        {
            return null;
        }
        var valor = m.Groups[1].Value.Trim().TrimEnd('.', '?', '!');
        return valor.Length >= 2 && valor.Length <= 80 ? valor : null;
    }

    private static string? DetectarDocumento(string texto)
    {
        foreach (var id in DocumentosPorAlias())
        {
            if (texto.Contains(id.Alias, StringComparison.Ordinal))
            {
                return id.Id;
            }
        }
        if (Regex.IsMatch(texto, @"\b1500\b") && Regex.IsMatch(texto, @"\b(?:dieta|calorias?|kcal|menu)\b"))
        {
            return "dieta-1500-kcal";
        }
        if (Regex.IsMatch(texto, @"\b1000\b") && Regex.IsMatch(texto, @"\b(?:dieta|calorias?|kcal)\b"))
        {
            return "dietas-hipocaloricas";
        }
        if (texto.Contains("menu semanal", StringComparison.Ordinal))
        {
            return "menu-semanal";
        }
        return null;
    }

    private static IEnumerable<(string Id, string Alias)> DocumentosPorAlias()
    {
        var mapa = new (string Id, string[] Alias)[]
        {
            ("dieta-1500-kcal", new[] { "dieta 1500", "1500 calorias", "1500 kcal", "menu base 1500", "dieta de 1500" }),
            ("dietas-hipocaloricas", new[] { "dietas hipocaloricas", "dieta hipocalorica", "dieta abierta", "dieta 1000", "1000 calorias" }),
            ("dietas-adelgazamiento", new[] { "dietas de adelgazamiento", "adelgazamiento", "carbajal", "perder peso", "bajar de peso" }),
            ("manual-nutricion-kelloggs", new[] { "manual de nutricion kelloggs", "kelloggs", "anexo i nutricion", "nutricion kelloggs" }),
            ("menu-semanal", new[] { "menu semanal", "menu planner", "menu de la semana", "menu dia a dia", "menu semanal facil" }),
            ("rutina-hombre-intermedio", new[] { "programa para hombres", "hombre intermedio", "rutina 5 dias", "rutina hombre" }),
            ("enciclopedia-ejercicios", new[] { "enciclopedia de ejercicios", "enciclopedia" }),
            ("ejercicios-sin-gimnasio", new[] { "109 ejercicios", "ejercicios sin gimnasio", "sin material", "entrenamiento en casa", "sport life", "ejercicios en casa" }),
            ("rutina-hipertrofia-intermedia", new[] { "rutina de hipertrofia", "hipertrofia intermedia", "entrenamiento de hipertrofia", "hipertrofia" }),
            ("ejercicios-intensidad-media", new[] { "intensidad media", "intensidad intermedia", "fammilia", "mieloma", "ejercicios para pacientes", "libro de ejercicios" })
        };
        return mapa.SelectMany(m => m.Alias.Select(a => (m.Id, Normalizar(a))))
            .OrderByDescending(x => x.Item2.Length);
    }

    private static (DateTime? Desde, DateTime? Hasta, bool SinRango, bool Explicito) ExtraerRangoFechas(
        string texto, DateTime ahora)
    {
        var hoy = ahora.Date;
        if (Regex.IsMatch(texto, @"\b(?:todos|todas|historico|historial completo|desde el inicio|en total|siempre|sin fecha)\b"))
        {
            return (null, null, true, true);
        }
        if (Regex.IsMatch(texto, @"\bhoy\b"))
        {
            return (hoy, hoy, false, true);
        }
        if (Regex.IsMatch(texto, @"\bayer\b"))
        {
            var ayer = hoy.AddDays(-1);
            return (ayer, ayer, false, true);
        }
        if (Regex.IsMatch(texto, @"\b(?:antier|anteayer)\b"))
        {
            var antier = hoy.AddDays(-2);
            return (antier, antier, false, true);
        }
        var ultimos = Regex.Match(texto, @"\bultim[oa]s?\s+(\d{1,3})\s+(?:dias?|dias|horas?)\b");
        if (ultimos.Success && int.TryParse(ultimos.Groups[1].Value, out var n) && n > 0)
        {
            return n <= 24
                ? (hoy.AddDays(-n + 1), hoy, false, true)
                : (hoy.AddDays(-n + 1), hoy, false, true);
        }
        if (Regex.IsMatch(texto, @"\b(?:ultima semana|ultimos 7 dias|semana reciente)\b"))
        {
            return (hoy.AddDays(-6), hoy, false, true);
        }
        if (Regex.IsMatch(texto, @"\bsemana pasada\b"))
        {
            return (hoy.AddDays(-7), hoy.AddDays(-1), false, true);
        }
        if (Regex.IsMatch(texto, @"\besta semana\b"))
        {
            var diff = ((int)hoy.DayOfWeek + 6) % 7;
            return (hoy.AddDays(-diff), hoy, false, true);
        }
        if (Regex.IsMatch(texto, @"\beste mes\b"))
        {
            return (new DateTime(hoy.Year, hoy.Month, 1), hoy, false, true);
        }
        if (Regex.IsMatch(texto, @"\bmes pasado\b"))
        {
            var primero = new DateTime(hoy.Year, hoy.Month, 1).AddMonths(-1);
            return (primero, primero.AddMonths(1).AddDays(-1), false, true);
        }

        var fechas = new List<DateTime>();
        foreach (Match m in FechaYmd.Matches(texto))
        {
            if (DateTime.TryParseExact(m.Value, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var f))
            {
                fechas.Add(f);
            }
        }
        foreach (Match m in FechaDmy.Matches(texto))
        {
            var formato = m.Groups[3].Value.Length == 2 ? "dd/MM/yy" : "dd/MM/yyyy";
            var valor = m.Value.Replace('-', '/');
            if (DateTime.TryParseExact(valor, formato, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var f))
            {
                fechas.Add(f);
            }
        }
        if (fechas.Count > 0)
        {
            var desde = fechas.Min();
            var hasta = fechas.Max();
            return (desde, hasta, false, true);
        }
        return (null, null, false, false);
    }

    private static bool ContienePalabra(string texto, string palabra)
    {
        if (string.IsNullOrWhiteSpace(palabra))
        {
            return false;
        }
        if (palabra.Contains(' '))
        {
            return texto.Contains(palabra, StringComparison.Ordinal);
        }
        return Regex.IsMatch(texto, $@"\b{Regex.Escape(palabra)}\b");
    }

    internal static string Normalizar(string? texto)
    {
        var descompuesto = (texto ?? string.Empty).Normalize(System.Text.NormalizationForm.FormD);
        var sb = new System.Text.StringBuilder(descompuesto.Length);
        foreach (var c in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(char.ToLowerInvariant(c));
            }
        }
        return Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
    }
}
