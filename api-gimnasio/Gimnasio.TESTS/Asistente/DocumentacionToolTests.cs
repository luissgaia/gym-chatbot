using Gimnasio.CORE.Lib.Asistente;
using Gimnasio.SERVICES.Service.Asistente;
using Microsoft.Extensions.Logging.Abstractions;

namespace Gimnasio.TESTS.Asistente;

public class DocumentacionToolTests
{
    private static DocumentacionTool Crear() =>
        new(NullLogger<DocumentacionTool>.Instance, null);

    [Fact]
    public void Busca_como_se_hace_una_sentadilla_en_el_corpus()
    {
        var tool = Crear();
        var respuesta = tool.EjecutarLexico("¿Cómo se hace una sentadilla?");
        Assert.True(respuesta.Disponible);
        Assert.NotEmpty(respuesta.Citas);
        Assert.Contains(respuesta.Citas, c =>
            (c.Extracto + c.Seccion).Contains("sentadilla", StringComparison.OrdinalIgnoreCase));
        Assert.NotNull(respuesta.Meta.Recuperacion);
        Assert.Equal("lexica", respuesta.Meta.Recuperacion);
    }

    [Fact]
    public void Dieta_de_1500_calorias_cita_el_documento_correcto()
    {
        var tool = Crear();
        var respuesta = tool.EjecutarLexico("dame la dieta de 1500 calorías");
        Assert.True(respuesta.Disponible);
        var cita = Assert.Single(respuesta.Citas.Take(1));
        Assert.Equal("Dieta de 1500 Calorías — Menú Base", cita.Documento);
        Assert.Contains("1500", cita.Extracto, StringComparison.OrdinalIgnoreCase);
        Assert.True(respuesta.RequiereAdvertenciaSalud);
        Assert.Contains("profesional de la salud", respuesta.Mensaje);
    }

    [Fact]
    public void Beneficios_del_press_de_banca_devuelve_citas()
    {
        var tool = Crear();
        var respuesta = tool.EjecutarLexico("¿Para qué sirve el press de banca?");
        Assert.True(respuesta.Disponible);
        Assert.NotEmpty(respuesta.Citas);
        Assert.Contains(respuesta.Citas, c =>
            c.Extracto.Contains("press", StringComparison.OrdinalIgnoreCase)
            || c.Seccion.Contains("pecho", StringComparison.OrdinalIgnoreCase)
            || c.Documento.Contains("Enciclopedia", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Menu_semanal_cita_el_menu()
    {
        var tool = Crear();
        var respuesta = tool.EjecutarLexico("¿Qué incluye el menú semanal?");
        Assert.True(respuesta.Disponible);
        Assert.Contains(respuesta.Citas, c => c.Documento.Contains("Menú Semanal", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Consulta_sin_evidencia_responde_no_disponible()
    {
        var tool = Crear();
        var respuesta = tool.EjecutarLexico("receta de plutonio cuántico");
        Assert.False(respuesta.Disponible);
        Assert.Empty(respuesta.Citas);
    }

    [Fact]
    public void Lista_de_documentos_incluye_la_biblioteca()
    {
        var tool = Crear();
        var respuesta = tool.EjecutarLexico("¿Qué documentos tienes?");
        Assert.True(respuesta.Disponible);
        Assert.Contains("biblioteca", respuesta.Mensaje, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Enciclopedia", respuesta.Mensaje, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("1500", respuesta.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Corpus_carga_los_diez_documentos_y_genera_chunks_estables()
    {
        var (corpus, motivo) = CorpusDocumentalLoader.Obtener();
        Assert.Null(motivo);
        Assert.NotNull(corpus);
        Assert.Equal(10, corpus!.Documentos.Count);
        Assert.True(corpus.Fragmentos.Count > 100);
        Assert.Contains(corpus.Fragmentos, f => f.DocumentoId == "ejercicios-intensidad-media" && f.Pagina == 5);
        var segunda = CorpusDocumentalLoader.CargarDirectorio(corpus.RutaDocs!);
        Assert.Equal(corpus.Fragmentos.Select(f => f.ChunkId), segunda.Fragmentos.Select(f => f.ChunkId));
    }
}
