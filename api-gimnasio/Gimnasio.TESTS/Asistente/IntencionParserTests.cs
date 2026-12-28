using Gimnasio.CORE.Lib;
using Gimnasio.CORE.Lib.Asistente;
using Gimnasio.SERVICES.Service.Asistente;

namespace Gimnasio.TESTS.Asistente;

public class IntencionParserTests
{
    private static readonly DateTime Ahora = new(2026, 12, 28, 15, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Pregunta_por_usuario_ayer_es_bitacora_con_usuario_y_fecha()
    {
        var intencion = IntencionParser.Parse("¿Qué hizo ana ayer?", "luis", Ahora);
        Assert.Equal("bitacora", intencion.Tipo);
        Assert.Equal("ana", intencion.Usuario);
        Assert.Equal(new DateTime(2026, 12, 27), intencion.Desde);
        Assert.Equal(new DateTime(2026, 12, 27), intencion.Hasta);
    }

    [Fact]
    public void Conteo_de_pagos_registrados_esta_semana_filtra_modulo_entidad_y_operacion()
    {
        var intencion = IntencionParser.Parse("¿Cuántos pagos se registraron esta semana?", "ana", Ahora);
        Assert.Equal("bitacora", intencion.Tipo);
        Assert.True(intencion.PideConteo);
        Assert.Equal("pagos", intencion.Modulo);
        Assert.Equal("Pago", intencion.Entidad);
        Assert.Equal(OperacionBitacora.Registro, intencion.Operacion);
        Assert.Equal(new DateTime(2026, 12, 28), intencion.Desde);
    }

    [Fact]
    public void Pregunta_de_como_se_hace_un_ejercicio_es_documental()
    {
        var intencion = IntencionParser.Parse("¿Cómo se hace una sentadilla?", "ana", Ahora);
        Assert.Equal("documental", intencion.Tipo);
    }

    [Fact]
    public void Dieta_1500_calorias_es_documental_con_documento_objetivo()
    {
        var intencion = IntencionParser.Parse("Dame una dieta de 1500 calorías", "ana", Ahora);
        Assert.Equal("documental", intencion.Tipo);
        Assert.Equal("dieta-1500-kcal", intencion.DocumentoId);
    }

    [Fact]
    public void Pregunta_de_donde_registrar_pago_es_navegacion()
    {
        var intencion = IntencionParser.Parse("¿Dónde registro un pago?", "ana", Ahora);
        Assert.Equal("navegacion", intencion.Tipo);
    }

    [Fact]
    public void Que_paso_con_el_socio_104_extrae_entidad_e_id()
    {
        var intencion = IntencionParser.Parse("¿Qué pasó con el socio 104?", "ana", Ahora);
        Assert.Equal("bitacora", intencion.Tipo);
        Assert.Equal("Socio", intencion.Entidad);
        Assert.Equal("104", intencion.EntidadId);
    }

    [Fact]
    public void Detalle_de_movimiento_extrae_id()
    {
        var intencion = IntencionParser.Parse("Detalle del movimiento 12", "ana", Ahora);
        Assert.Equal("bitacora_detalle", intencion.Tipo);
        Assert.Equal(12, intencion.RegistroId);
    }

    [Fact]
    public void Mis_acciones_usa_usuario_de_sesion()
    {
        var intencion = IntencionParser.Parse("Muéstrame mis acciones de hoy", "luis", Ahora);
        Assert.Equal("bitacora", intencion.Tipo);
        Assert.Equal("luis", intencion.Usuario);
    }

    [Fact]
    public void Seguimiento_corto_y_en_clases_es_bitacora()
    {
        var intencion = IntencionParser.Parse("y en clases?", "ana", Ahora);
        Assert.Equal("bitacora", intencion.Tipo);
        Assert.Equal("clases", intencion.Modulo);
        var contexto = new ContextoConversacion { Tipo = "bitacora", Usuario = "ana", Modulo = "pagos" };
        IntencionParser.CompletarConContexto(intencion, contexto, "ana");
        Assert.Equal("ana", intencion.Usuario);
        Assert.Equal("clases", intencion.Modulo);
    }

    [Fact]
    public void Todos_los_historicos_no_filtra_por_modulo_inicio()
    {
        var intencion = IntencionParser.Parse("Dame todas las acciones desde el inicio", "ana", Ahora);
        Assert.Equal("bitacora", intencion.Tipo);
        Assert.True(intencion.SinRangoFechas);
        Assert.Null(intencion.Modulo);
    }
}
