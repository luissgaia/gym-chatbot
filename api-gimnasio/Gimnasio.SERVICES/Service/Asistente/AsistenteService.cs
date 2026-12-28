using System.Diagnostics;
using Gimnasio.CORE.Interfaces;
using Gimnasio.CORE.Lib.Asistente;

namespace Gimnasio.SERVICES.Service.Asistente;

/// <summary>
/// Orquestación del asistente: reconoce la intención, ejecuta la herramienta
/// (bitácora, documental o navegación), fija el relato determinístico y, si está
/// habilitado, agrega una narración LLM anclada a los datos.
/// </summary>
public sealed class AsistenteService
{
    private readonly IConfiguracionAsistente _configuracion;
    private readonly BitacoraTool _bitacora;
    private readonly DocumentacionTool _documentacion;
    private readonly NavegacionTool _navegacion;
    private readonly SugerenciasAsistenteService _sugerencias;
    private readonly INarradorAsistente _narrador;

    public AsistenteService(
        IConfiguracionAsistente configuracion,
        BitacoraTool bitacora,
        DocumentacionTool documentacion,
        NavegacionTool navegacion,
        SugerenciasAsistenteService sugerencias,
        INarradorAsistente narrador)
    {
        _configuracion = configuracion;
        _bitacora = bitacora;
        _documentacion = documentacion;
        _navegacion = navegacion;
        _sugerencias = sugerencias;
        _narrador = narrador;
    }

    public async Task<Reply> ConsultarAsync(SolicitudAsistente solicitud, CancellationToken ct = default)
    {
        if (solicitud is null || string.IsNullOrWhiteSpace(solicitud.Mensaje))
        {
            throw new AsistenteException(400, "Escribe una consulta.");
        }
        if (ContenidoOfensivo.Contiene(solicitud.Mensaje))
        {
            throw new AsistenteException(400, "No puedo procesar mensajes con lenguaje ofensivo. Reformula tu consulta.");
        }

        var inicio = Stopwatch.StartNew();
        var config = await _configuracion.ObtenerAsync(ct);
        var intencion = IntencionParser.Parse(solicitud.Mensaje, solicitud.Usuario);
        IntencionParser.CompletarConContexto(intencion, solicitud.Contexto, solicitud.Usuario);
        if (solicitud.Desde.HasValue)
        {
            intencion.Desde = solicitud.Desde;
            intencion.SinRangoFechas = false;
        }
        if (solicitud.Hasta.HasValue)
        {
            intencion.Hasta = solicitud.Hasta;
            intencion.SinRangoFechas = false;
        }
        if (intencion.Tipo == "desconocida" && solicitud.Contexto is not null)
        {
            if (string.Equals(solicitud.Contexto.Tipo, "documental", StringComparison.OrdinalIgnoreCase))
            {
                intencion.Tipo = "documental";
                intencion.DocumentoId = solicitud.Contexto.DocumentoId;
            }
        }

        object data;
        string tipoRespuesta;
        switch (intencion.Tipo)
        {
            case "documental":
                tipoRespuesta = "documental";
                var documental = await _documentacion.EjecutarAsync(
                    solicitud.Mensaje, intencion, solicitud.Modulo, ct);
                documental.Meta.ConfigVersion = config.Version;
                documental.Meta.Usuario = solicitud.Usuario;
                documental.Meta.Modulo = solicitud.Modulo;
                data = documental;
                break;

            case "navegacion":
                tipoRespuesta = "navegacion";
                var navegacion = _navegacion.Ejecutar(solicitud.Mensaje, solicitud.Usuario, solicitud.Modulo);
                navegacion.Meta = NuevoMeta(config, solicitud);
                data = navegacion;
                break;

            case "bitacora":
            case "bitacora_detalle":
                tipoRespuesta = "bitacora";
                var bitacora = await _bitacora.EjecutarAsync(intencion, solicitud.Usuario, ct);
                bitacora.Tipo = "bitacora";
                bitacora.Meta = NuevoMeta(config, solicitud);
                data = bitacora;
                break;

            case "saludo":
                tipoRespuesta = "saludo";
                data = new RespuestaSimple
                {
                    Tipo = "saludo",
                    Mensaje = "Hola, soy el asistente del gimnasio. Puedo consultar la bitácora " +
                              "(qué acciones se hicieron, por quién, en qué módulo y cuándo), " +
                              "responder dudas sobre ejercicios, cómo se hacen, sus beneficios y dietas, " +
                              "y decirte en qué módulo registrar una acción.",
                    Sugerencias = _sugerencias.Obtener(solicitud.Modulo, solicitud.Usuario),
                    Meta = NuevoMeta(config, solicitud)
                };
                break;

            default:
                tipoRespuesta = "ayuda";
                data = new RespuestaSimple
                {
                    Tipo = "ayuda",
                    Mensaje = "No reconocí una consulta concreta. Puedo ayudarte con: " +
                              "resúmenes y conteos de la bitácora (por usuario, módulo, entidad o fechas), " +
                              "información de ejercicios y dietas de la biblioteca, o indicarte el módulo " +
                              "donde se registra una acción.",
                    Sugerencias = _sugerencias.Obtener(solicitud.Modulo, solicitud.Usuario),
                    Meta = NuevoMeta(config, solicitud)
                };
                break;
        }

        var meta = ObtenerMeta(data);
        NarracionAsistente? narracion = null;
        if ((tipoRespuesta is "bitacora" or "documental") && _narrador.Habilitado)
        {
            narracion = await _narrador.NarrarAsync(intencion.Tipo, data, ct);
        }
        if (meta is not null)
        {
            meta.Modo = narracion is null
                ? "deterministico"
                : string.Equals(narracion.Modelo, "mock", StringComparison.OrdinalIgnoreCase) ? "mock" : "llm";
            meta.Modelo = narracion?.Modelo;
            meta.ToolCalls = 1;
            meta.LatenciaMs = inicio.ElapsedMilliseconds;
        }

        string? mensajeDeterministico = data switch
        {
            RespuestaBitacora b => b.Mensaje,
            RespuestaDocumental d => d.Mensaje,
            RespuestaNavegacion n => n.Mensaje,
            RespuestaSimple s => s.Mensaje,
            _ => null
        };

        return new Reply
        {
            result = 1,
            mensaje = narracion?.Texto ?? mensajeDeterministico,
            data = data
        };
    }

    private static MetaAsistente NuevoMeta(ConfiguracionAsistente config, SolicitudAsistente solicitud) => new()
    {
        Modo = "deterministico",
        ConfigVersion = config.Version,
        Usuario = solicitud.Usuario,
        Modulo = solicitud.Modulo
    };

    private static MetaAsistente? ObtenerMeta(object data) => data switch
    {
        RespuestaBitacora b => b.Meta,
        RespuestaDocumental d => d.Meta,
        RespuestaNavegacion n => n.Meta,
        RespuestaSimple s => s.Meta,
        _ => null
    };
}
