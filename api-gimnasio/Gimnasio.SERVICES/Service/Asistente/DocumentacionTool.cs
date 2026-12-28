using System.Text.RegularExpressions;
using Gimnasio.CORE.Interfaces;
using Gimnasio.CORE.Lib.Asistente;
using Microsoft.Extensions.Logging;

namespace Gimnasio.SERVICES.Service.Asistente;

/// <summary>
/// Consultas documentales sobre ejercicios (beneficios, cómo se hacen, rutinas)
/// y dietas. Intenta pgvector (RAG semántico) y cae al corpus léxico local.
/// Las citas siempre incluyen documento, sección, página y extracto.
/// </summary>
public sealed class DocumentacionTool
{
    private const int MaxCitas = 4;
    private const int MaxExtracto = 900;
    private const string AdvertenciaSalud =
        "Esta información es educativa y no sustituye la valoración de un profesional de la salud.";

    private static readonly HashSet<string> PalabrasVacias = new(StringComparer.Ordinal)
    {
        "que", "como", "cual", "cuales", "donde", "cuando", "cuanto", "cuanta",
        "cuantos", "cuantas", "por", "para", "con", "sin", "del", "los", "las",
        "una", "uno", "unos", "unas", "este", "esta", "esto", "ese", "esa", "esos",
        "esas", "son", "fue", "hay", "muy", "mas", "sus", "nos", "me", "mi", "tu",
        "tus", "se", "su", "lo", "le", "les", "al", "el", "la", "de", "en", "y",
        "o", "u", "un", "es", "ser", "sobre", "acerca", "explica", "explicame",
        "dime", "dame", "muestrame", "muestra", "quiero", "saber", "puedo",
        "puedes", "hacer", "hace", "hizo", "favor", "hola", "gracias",
        "informacion", "info", "detalles", "detalle", "resumen", "resume",
        "indica", "menciona", "habla", "trata", "documento", "documentos",
        "biblioteca", "guia", "guias", "manual", "manuales", "libro", "pdf",
        "sirve", "sirven", "beneficio", "beneficios", "contiene", "tienes",
        "encuentro", "busca", "consultar", "consulta", "algun", "alguna",
        "algunos", "algunas", "tambien", "solo", "todo", "todos", "todas",
        "exactamente", "segun", "tema", "temas", "receta", "recetas"
    };

    private static readonly string[] TemasGenerales =
    {
        "¿Cómo se hace una sentadilla?",
        "¿Para qué sirve el press de banca?",
        "¿Qué beneficios tiene entrenar sin gimnasio?",
        "Dame una dieta de 1500 calorías",
        "¿Qué incluye el menú semanal?",
        "¿Cómo hacer una dieta hipocalórica?"
    };

    private static readonly string[] DocumentosBiblioteca = new[]
    {
        "manual-nutricion-kelloggs", "menu-semanal", "dieta-1500-kcal",
        "dietas-hipocaloricas", "dietas-adelgazamiento", "rutina-hombre-intermedio",
        "enciclopedia-ejercicios", "ejercicios-sin-gimnasio",
        "rutina-hipertrofia-intermedia", "ejercicios-intensidad-media"
    };

    private readonly ILogger<DocumentacionTool> _logger;
    private readonly IRecuperacionDocumental? _recuperacion;

    public DocumentacionTool(
        ILogger<DocumentacionTool> logger,
        IRecuperacionDocumental? recuperacion = null)
    {
        _logger = logger;
        _recuperacion = recuperacion;
    }

    public async Task<RespuestaDocumental> EjecutarAsync(
        string mensaje,
        IntencionConsulta intencion,
        string? modulo = null,
        CancellationToken ct = default)
    {
        var texto = CorpusDocumentalLoader.Normalizar(mensaje);
        var (corpus, motivo) = CorpusDocumentalLoader.Obtener();
        if (corpus is null)
        {
            _logger.LogWarning("Corpus documental no disponible: {Motivo}", motivo);
            return new RespuestaDocumental
            {
                Disponible = false,
                Mensaje = "La biblioteca de ejercicios y dietas no está disponible en este entorno.",
                Motivo = motivo,
                Meta = new MetaAsistente { Recuperacion = "no_disponible" }
            };
        }

        var target = intencion.DocumentoId is not null ? corpus.Documento(intencion.DocumentoId) : null;
        target ??= DetectarDocumentoObjetivo(texto, corpus);
        var tokens = Tokenizar(texto);
        var pideCatalogo = Regex.IsMatch(texto, @"\b(?:documentos|biblioteca|fuentes|que libros|que guias|material)\b");

        if (pideCatalogo || (tokens.Count == 0 && target is null))
        {
            return ListaDocumentos(corpus, "lexica");
        }
        if (tokens.Count == 0 && target is not null)
        {
            return ResumenDocumento(target, corpus, "lexica");
        }

        var intentoSemantico = _recuperacion is not null
            && target is null
            && !CorpusDocumentalLoader.CoincideConTituloSeccion(
                texto, corpus.FragmentosVisibles(new[] { "*" }, modulo));
        if (intentoSemantico)
        {
            var resultado = await _recuperacion!.BuscarAsync(new ConsultaRecuperacionDocumental
            {
                Pregunta = mensaje,
                Roles = new List<string> { "*" },
                Modulo = modulo,
                DocumentoId = target?.Id,
                TopK = MaxCitas
            }, ct);
            if (resultado.Disponible && resultado.Citas.Count > 0)
            {
                return ConstruirRespuesta(
                    resultado.Citas,
                    tokens,
                    corpus,
                    modulo,
                    "semantica",
                    resultado.VersionIndice);
            }
            if (!resultado.Disponible)
            {
                _logger.LogDebug("Recuperación semántica no disponible: {Motivo}", resultado.Motivo);
            }
        }

        var recuperacion = intentoSemantico ? "lexica_fallback" : "lexica";
        return EjecutarLexico(texto, tokens, target, corpus, modulo, recuperacion);
    }

    public RespuestaDocumental EjecutarLexico(string mensaje, string? modulo = null)
    {
        var (corpus, _) = CorpusDocumentalLoader.Obtener();
        if (corpus is null)
        {
            return new RespuestaDocumental
            {
                Disponible = false,
                Mensaje = "La biblioteca de ejercicios y dietas no está disponible en este entorno."
            };
        }
        var texto = CorpusDocumentalLoader.Normalizar(mensaje);
        var target = DetectarDocumentoObjetivo(texto, corpus);
        var tokens = Tokenizar(texto);
        if (tokens.Count == 0 && target is null)
        {
            return ListaDocumentos(corpus, "lexica");
        }
        if (tokens.Count == 0 && target is not null)
        {
            return ResumenDocumento(target, corpus, "lexica");
        }
        return EjecutarLexico(texto, tokens, target, corpus, modulo, "lexica");
    }

    private RespuestaDocumental EjecutarLexico(
        string texto,
        List<string> tokens,
        DocumentoMetadata? target,
        CorpusDocumental corpus,
        string? modulo,
        string recuperacion)
    {
        var visibles = corpus.FragmentosVisibles(new[] { "*" }, modulo)
            .Where(f => target is null || string.Equals(f.DocumentoId, target.Id, StringComparison.OrdinalIgnoreCase))
            .ToList();

        List<(FragmentoCorpus Fragmento, int Puntaje)> Buscar(bool estricto) => visibles
            .Select(f => (Fragmento: f, Puntaje: Puntuar(f, tokens, texto, estricto)))
            .Where(x => x.Puntaje > 0)
            .OrderByDescending(x => x.Puntaje)
            .ThenBy(x => x.Fragmento.DocumentoId, StringComparer.Ordinal)
            .ThenByDescending(x => x.Fragmento.Pagina)
            .ToList();

        var candidatos = Buscar(estricto: true);
        if (candidatos.Count == 0 && tokens.Count > 1)
        {
            candidatos = Buscar(estricto: false);
        }

        if (target is not null && candidatos.Count == 0)
        {
            return SinEvidencia(recuperacion, corpus.Version);
        }

        var citas = new List<CitaDocumental>();
        var vistos = new HashSet<string>(StringComparer.Ordinal);
        foreach (var candidato in candidatos)
        {
            if (citas.Count >= MaxCitas)
            {
                break;
            }
            var f = candidato.Fragmento;
            var clave = $"{f.DocumentoId}|{f.Seccion}";
            if (!vistos.Add(clave))
            {
                continue;
            }
            citas.Add(new CitaDocumental
            {
                DocumentoId = f.DocumentoId,
                Documento = f.Documento,
                Version = f.Version,
                Fuente = f.Fuente,
                Seccion = f.Seccion,
                Pagina = f.Pagina,
                Extracto = Extracto(f.Texto, tokens)
            });
        }

        if (citas.Count == 0)
        {
            return SinEvidencia(recuperacion, corpus.Version);
        }
        return ConstruirRespuesta(citas, tokens, corpus, modulo, recuperacion, corpus.Version);
    }

    private RespuestaDocumental ConstruirRespuesta(
        List<CitaDocumental> citas,
        List<string> tokens,
        CorpusDocumental corpus,
        string? modulo,
        string recuperacion,
        string? versionIndice)
    {
        var requeridos = citas
            .Select(c => corpus.Documento(c.DocumentoId ?? string.Empty))
            .Where(d => d?.RequiereAdvertenciaVigencia == true)
            .ToList();
        var advertencia = requeridos.Count > 0;
        var top = citas[0];
        var resumen = RecortarOracion(top.Extracto, 420);
        var mensaje = $"Según «{top.Documento}» ({top.Seccion}{(top.Pagina.HasValue ? $", p. {top.Pagina}" : string.Empty)}): {resumen}";
        if (citas.Count > 1)
        {
            var otros = citas.Skip(1).Select(c => c.Documento).Distinct().Take(2).ToList();
            mensaje += $" También encontré referencias en {string.Join(", ", otros.Select(d => $"«{d}»"))}.";
        }
        if (advertencia)
        {
            mensaje += $" {AdvertenciaSalud}";
        }

        return new RespuestaDocumental
        {
            Disponible = true,
            Mensaje = mensaje,
            Citas = citas.Select(c => new CitaDocumental
            {
                DocumentoId = c.DocumentoId,
                Documento = c.Documento,
                Version = c.Version,
                Fuente = c.Fuente,
                Seccion = c.Seccion,
                Pagina = c.Pagina,
                Extracto = HigieneContenidoDocumental.Sanitizar(RecortarOracion(c.Extracto, 800))
            }).ToList(),
            Sugerencias = Sugerir(tokens, citas),
            RequiereAdvertenciaSalud = advertencia,
            Meta = new MetaAsistente
            {
                Recuperacion = recuperacion,
                IndiceVersion = versionIndice ?? corpus.Version
            }
        };
    }

    private static RespuestaDocumental ListaDocumentos(CorpusDocumental corpus, string recuperacion)
    {
        var docs = corpus.Documentos.Select(d => $"• {d.Documento}").ToList();
        return new RespuestaDocumental
        {
            Disponible = true,
            Mensaje = $"La biblioteca del gimnasio tiene {corpus.Documentos.Count} documentos sobre ejercicios, " +
                      "cómo se hacen, beneficios y dietas:\n" + string.Join("\n", docs) +
                      "\nPregúntame, por ejemplo: «¿cómo se hace una sentadilla?», «¿para qué sirve el press de banca?» o «dame una dieta de 1500 calorías».",
            Sugerencias = TemasGenerales.ToList(),
            Meta = new MetaAsistente
            {
                Recuperacion = recuperacion,
                IndiceVersion = corpus.Version
            }
        };
    }

    private static RespuestaDocumental ResumenDocumento(
        DocumentoMetadata documento,
        CorpusDocumental corpus,
        string recuperacion)
    {
        var fragmentos = corpus.Fragmentos
            .Where(f => string.Equals(f.DocumentoId, documento.Id, StringComparison.OrdinalIgnoreCase))
            .ToList();
        var citas = fragmentos.Take(2).Select(f => new CitaDocumental
        {
            DocumentoId = f.DocumentoId,
            Documento = f.Documento,
            Version = f.Version,
            Fuente = f.Fuente,
            Seccion = f.Seccion,
            Pagina = f.Pagina,
            Extracto = RecortarOracion(f.Texto, 800)
        }).ToList();
        var inicio = citas.FirstOrDefault()?.Extracto ?? "Documento sin texto disponible.";
        var mensaje = $"«{documento.Documento}» trata sobre: {RecortarOracion(inicio, 420)}";
        if (documento.RequiereAdvertenciaVigencia)
        {
            mensaje += $" {AdvertenciaSalud}";
        }
        return new RespuestaDocumental
        {
            Disponible = true,
            Mensaje = mensaje,
            Citas = citas,
            Sugerencias = TemasGenerales.ToList(),
            RequiereAdvertenciaSalud = documento.RequiereAdvertenciaVigencia,
            Meta = new MetaAsistente
            {
                Recuperacion = recuperacion,
                IndiceVersion = corpus.Version
            }
        };
    }

    private static RespuestaDocumental SinEvidencia(string recuperacion, string version)
    {
        return new RespuestaDocumental
        {
            Disponible = false,
            Mensaje = "No encontré evidencia suficiente en la biblioteca de ejercicios y dietas para esa consulta. " +
                      "Prueba con un ejercicio, músculo, rutina o tipo de dieta.",
            Motivo = "Sin coincidencias documentales suficientes.",
            Sugerencias = TemasGenerales.ToList(),
            Meta = new MetaAsistente
            {
                Recuperacion = recuperacion,
                IndiceVersion = version
            }
        };
    }

    private static DocumentoMetadata? DetectarDocumentoObjetivo(string texto, CorpusDocumental corpus)
    {
        var pares = corpus.Documentos
            .SelectMany(d => d.Alias.Select(a => (Documento: d, Alias: CorpusDocumentalLoader.Normalizar(a))))
            .Where(x => x.Alias.Length >= 4)
            .OrderByDescending(x => x.Alias.Length);
        foreach (var par in pares)
        {
            if (texto.Contains(par.Alias, StringComparison.Ordinal))
            {
                return par.Documento;
            }
        }
        return null;
    }

    private static int Puntuar(FragmentoCorpus fragmento, List<string> tokens, string texto, bool estricto)
    {
        var puntaje = 0;
        var coincidencias = 0;
        var pideEjecucion = Regex.IsMatch(texto, @"\b(?:como\s+se\s+hace|como\s+hacer|como\s+se\s+realiza|tecnica|ejecucion|paso\s+a\s+paso|instrucciones)\b");
        if (pideEjecucion && Regex.IsMatch(fragmento.TextoPlano,
                @"\b(?:ejecucion|realiza|haz|colocate|postura|movimiento|pasos?|instrucciones|sientate|ponte)\b"))
        {
            puntaje += 8;
        }
        var pideBeneficio = Regex.IsMatch(texto, @"\b(?:para\s+que\s+sirve|beneficio|beneficios|fortalece|ayuda|mejora)\b");
        if (pideBeneficio && Regex.IsMatch(fragmento.TextoPlano,
                @"\b(?:fortalece|mejora|ayuda|beneficio|beneficios|enfocado|fortalecer)\b"))
        {
            puntaje += 8;
        }
        foreach (var token in tokens)
        {
            var patron = $@"\b{Regex.Escape(token)}\w*";
            var coincidencia = Regex.Match(fragmento.TextoPlano, patron);
            if (coincidencia.Success)
            {
                coincidencias++;
                if (coincidencia.Index <= 60)
                {
                    puntaje += 6;
                }
                else if (coincidencia.Index <= 220)
                {
                    puntaje += 3;
                }
            }
            puntaje += Math.Min(6, Regex.Matches(fragmento.TextoPlano, patron).Count);
            if (Regex.IsMatch(fragmento.SeccionPlano, patron))
            {
                puntaje += 4;
            }
        }
        if (coincidencias == 0)
        {
            return 0;
        }
        if (estricto && tokens.Count > 1 && coincidencias < tokens.Count)
        {
            return 0;
        }
        var frase = string.Join(" ", tokens);
        if (frase.Length > 3 && fragmento.TextoPlano.Contains(frase, StringComparison.Ordinal))
        {
            puntaje += 10;
        }
        if (fragmento.SeccionPlano.Length > 3 && texto.Contains(fragmento.SeccionPlano, StringComparison.Ordinal))
        {
            puntaje += 1000;
        }
        return puntaje;
    }

    private static string Extracto(string texto, List<string> tokens)
    {
        if (texto.Length <= MaxExtracto)
        {
            return texto;
        }
        var plano = CorpusDocumentalLoader.Normalizar(texto);
        var posicion = -1;
        foreach (var token in tokens)
        {
            var indice = plano.IndexOf(token, StringComparison.Ordinal);
            if (indice >= 0 && (posicion < 0 || indice < posicion))
            {
                posicion = indice;
            }
        }
        var inicio = posicion > MaxExtracto / 2 ? Math.Max(0, posicion - 200) : 0;
        if (inicio > 0)
        {
            var desde = Math.Max(0, inicio - 250);
            var ventana = texto[desde..inicio];
            var corte = ventana.LastIndexOfAny(new[] { '\n', '.', ' ' });
            if (corte >= 0)
            {
                inicio = desde + corte + 1;
            }
        }
        if (inicio > texto.Length)
        {
            inicio = 0;
        }
        var recorte = texto.Substring(inicio, Math.Min(MaxExtracto, texto.Length - inicio)).Trim();
        if (inicio > 0)
        {
            recorte = "…" + recorte;
        }
        if (inicio + MaxExtracto < texto.Length)
        {
            recorte += "…";
        }
        return recorte;
    }

    private static string RecortarOracion(string texto, int maximo)
    {
        var limpio = Regex.Replace(texto ?? string.Empty, @"\s+", " ").Trim();
        if (limpio.Length <= maximo)
        {
            return limpio;
        }
        var recorte = limpio[..maximo];
        var corte = recorte.LastIndexOfAny(new[] { '.', ';', '?' });
        if (corte > maximo / 2)
        {
            return recorte[..(corte + 1)].Trim();
        }
        var espacio = recorte.LastIndexOf(' ');
        if (espacio > maximo / 2)
        {
            recorte = recorte[..espacio];
        }
        return recorte.TrimEnd(',', ';', ':') + "…";
    }

    private static List<string> Sugerir(List<string> tokens, List<CitaDocumental> citas)
    {
        var pool = new List<string>();
        var docs = citas.Select(c => c.DocumentoId ?? string.Empty).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (docs.Overlaps(new[] { "dieta-1500-kcal", "dietas-hipocaloricas", "dietas-adelgazamiento", "menu-semanal", "manual-nutricion-kelloggs" }))
        {
            pool.Add("¿Qué incluye el menú semanal?");
            pool.Add("¿Cómo preparar una dieta hipocalórica?");
            pool.Add("¿Cuántas calorías tiene la dieta de 1500 kcal?");
        }
        if (docs.Overlaps(new[] { "enciclopedia-ejercicios", "ejercicios-sin-gimnasio", "rutina-hombre-intermedio", "rutina-hipertrofia-intermedia", "ejercicios-intensidad-media" }))
        {
            pool.Add("¿Cómo se hace una sentadilla?");
            pool.Add("¿Para qué sirve el press de banca?");
            pool.Add("¿Qué beneficios tiene entrenar sin gimnasio?");
            pool.Add("¿Qué incluye la rutina de hipertrofia intermedia?");
        }
        if (pool.Count == 0)
        {
            pool.AddRange(TemasGenerales);
        }
        return pool.Take(4).ToList();
    }

    private static List<string> Tokenizar(string textoNormalizado)
    {
        return Regex.Split(textoNormalizado, @"[^a-z0-9.]+")
            .Select(t => t.Trim('.'))
            .Where(t => t.Length >= 2 && !PalabrasVacias.Contains(t) && !Regex.IsMatch(t, @"^\d{1,2}$"))
            .Select(Stem)
            .Where(t => t.Length >= 2)
            .Distinct()
            .ToList();
    }

    private static string Stem(string token)
    {
        if (token.Length > 6 && token.EndsWith("es", StringComparison.Ordinal))
        {
            return token[..^2];
        }
        if (token.Length > 5 && token.EndsWith("s", StringComparison.Ordinal))
        {
            return token[..^1];
        }
        return token;
    }
}
