using Gimnasio.CORE.Interfaces;
using Gimnasio.CORE.Lib.Asistente;
using Gimnasio.INFRASTRUCTURE.Context;
using Gimnasio.INFRASTRUCTURE.Repository;
using Gimnasio.SERVICES.Service.Asistente;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Gimnasio.TESTS.Asistente;

public class AsistenteServiceTests
{
    private sealed class ConfigFake : IConfiguracionAsistente
    {
        public Task<ConfiguracionAsistente> ObtenerAsync(CancellationToken ct = default) =>
            Task.FromResult(new ConfiguracionAsistente { Version = 1, Modo = "deterministico" });
    }

    private static (AsistenteService Servicio, GimnasioContext Contexto) Crear()
    {
        var options = new DbContextOptionsBuilder<GimnasioContext>()
            .UseInMemoryDatabase($"gimnasio-test-{Guid.NewGuid()}")
            .Options;
        var contexto = new GimnasioContext(options);
        contexto.Bitacora.AddRange(BitacoraSeed.Crear(DateTime.UtcNow));
        contexto.SaveChanges();

        var repo = new BitacoraRepository(contexto);
        var servicio = new AsistenteService(
            new ConfigFake(),
            new BitacoraTool(repo),
            new DocumentacionTool(NullLogger<DocumentacionTool>.Instance, null),
            new NavegacionTool(),
            new SugerenciasAsistenteService(),
            new NarradorDeterministico());
        return (servicio, contexto);
    }

    [Fact]
    public async Task Resumen_de_hoy_responde_con_relato_deterministico_y_registros()
    {
        var (servicio, contexto) = Crear();
        using var _ = contexto;
        var reply = await servicio.ConsultarAsync(new SolicitudAsistente
        {
            Mensaje = "¿Qué pasó hoy en el gimnasio?",
            Usuario = "ana"
        });
        var data = Assert.IsType<RespuestaBitacora>(reply.data);
        Assert.Equal(1, reply.result);
        Assert.Contains("Se registraron", data.Mensaje);
        Assert.True(data.Total > 0);
        Assert.NotEmpty(data.Registros);
        Assert.Equal("deterministico", data.Meta.Modo);
        Assert.Equal(data.Mensaje, reply.mensaje);
        Assert.NotNull(data.PorModulo);
    }

    [Fact]
    public async Task Consulta_que_hizo_ana_ayer_filtra_por_usuario_y_fecha()
    {
        var (servicio, contexto) = Crear();
        using var _ = contexto;
        var reply = await servicio.ConsultarAsync(new SolicitudAsistente
        {
            Mensaje = "¿Qué hizo ana ayer?",
            Usuario = "luis"
        });
        var data = Assert.IsType<RespuestaBitacora>(reply.data);
        Assert.True(data.Total > 0);
        Assert.Contains("ana", data.Mensaje, StringComparison.OrdinalIgnoreCase);
        Assert.All(data.Registros, r => Assert.Equal("ana", r.Usuario));
        Assert.Equal("ana", data.Filtros["usuario"]);
        Assert.NotNull(data.Filtros["desde"]);
        Assert.NotNull(data.Filtros["hasta"]);
    }

    [Fact]
    public async Task Conteo_de_pagos_filtra_entidad_operacion_y_modulo()
    {
        var (servicio, contexto) = Crear();
        using var _ = contexto;
        var reply = await servicio.ConsultarAsync(new SolicitudAsistente
        {
            Mensaje = "¿Cuántos pagos se registraron?",
            Usuario = "ana"
        });
        var data = Assert.IsType<RespuestaBitacora>(reply.data);
        Assert.True(data.Total > 0);
        Assert.Contains("Hay ", data.Mensaje);
        Assert.All(data.Registros, r =>
        {
            Assert.Equal("pagos", r.Modulo);
            Assert.Equal("Pago", r.Entidad);
            Assert.Equal("REGISTRO", r.Operacion);
        });
        Assert.Equal("Pago", data.Filtros["entidad"]);
        Assert.Equal("REGISTRO", data.Filtros["operacion"]);
    }

    [Fact]
    public async Task Historicomodifica_rango_y_trae_todos_los_registros()
    {
        var (servicio, contexto) = Crear();
        using var _ = contexto;
        var reply = await servicio.ConsultarAsync(new SolicitudAsistente
        {
            Mensaje = "Dame todas las acciones desde el inicio",
            Usuario = "ana"
        });
        var data = Assert.IsType<RespuestaBitacora>(reply.data);
        Assert.True(data.Total >= 36);
        Assert.Null(data.Filtros["desde"]);
        Assert.Contains("histórico", data.Mensaje);
    }

    [Fact]
    public async Task Navegacion_a_registrar_pago_devuelve_modulo_ruta_y_accion()
    {
        var (servicio, contexto) = Crear();
        using var _ = contexto;
        var reply = await servicio.ConsultarAsync(new SolicitudAsistente
        {
            Mensaje = "¿Dónde registro un pago?",
            Usuario = "ana"
        });
        var data = Assert.IsType<RespuestaNavegacion>(reply.data);
        Assert.Equal("navegacion", data.Tipo);
        Assert.Equal("pagos", data.Modulo);
        Assert.Equal("registrar_pago", data.AccionId);
        Assert.Equal("/inicio/ana/pagos", data.Ruta);
        Assert.Contains("Pagos", data.Mensaje);
    }

    [Fact]
    public async Task Documental_responde_sobre_ejercicios()
    {
        var (servicio, contexto) = Crear();
        using var _ = contexto;
        var reply = await servicio.ConsultarAsync(new SolicitudAsistente
        {
            Mensaje = "¿Cómo se hace una sentadilla?",
            Usuario = "ana"
        });
        var data = Assert.IsType<RespuestaDocumental>(reply.data);
        Assert.True(data.Disponible);
        Assert.NotEmpty(data.Citas);
        Assert.Equal("documental", data.Tipo);
        Assert.Equal("deterministico", data.Meta.Modo);
    }

    [Fact]
    public async Task Detalle_de_movimiento_devuelve_el_registro()
    {
        var (servicio, contexto) = Crear();
        using var _ = contexto;
        var reply = await servicio.ConsultarAsync(new SolicitudAsistente
        {
            Mensaje = "Detalle del movimiento 1",
            Usuario = "ana"
        });
        var data = Assert.IsType<RespuestaBitacora>(reply.data);
        Assert.Equal(1, data.Total);
        Assert.Single(data.Registros);
        Assert.Equal(1, data.Registros[0].IdBitacora);
        Assert.Contains("#1", data.Mensaje);
    }

    [Fact]
    public async Task Seguimiento_con_contexto_conserva_usuario_y_cambia_modulo()
    {
        var (servicio, contexto) = Crear();
        using var _ = contexto;
        var reply = await servicio.ConsultarAsync(new SolicitudAsistente
        {
            Mensaje = "y en clases?",
            Usuario = "luis",
            Contexto = new ContextoConversacion
            {
                Tipo = "bitacora",
                Usuario = "ana",
                Modulo = "pagos"
            }
        });
        var data = Assert.IsType<RespuestaBitacora>(reply.data);
        Assert.Equal("ana", data.Filtros["usuario"]);
        Assert.Equal("clases", data.Filtros["modulo"]);
        Assert.True(data.Total > 0);
    }

    [Fact]
    public async Task Mensaje_vacio_o_ofensivo_responde_400()
    {
        var (servicio, contexto) = Crear();
        using var _ = contexto;
        var vacio = await Assert.ThrowsAsync<AsistenteException>(() =>
            servicio.ConsultarAsync(new SolicitudAsistente { Mensaje = "   " }));
        Assert.Equal(400, vacio.StatusCode);

        var ofensivo = await Assert.ThrowsAsync<AsistenteException>(() =>
            servicio.ConsultarAsync(new SolicitudAsistente { Mensaje = "eres un pendejo" }));
        Assert.Equal(400, ofensivo.StatusCode);
    }

    [Fact]
    public async Task Consulta_que_hizo_ana_esta_semana_no_confunde_el_usuario()
    {
        var (servicio, contexto) = Crear();
        using var _ = contexto;
        var reply = await servicio.ConsultarAsync(new SolicitudAsistente
        {
            Mensaje = "¿Qué hizo ana esta semana?",
            Usuario = "luis"
        });
        var data = Assert.IsType<RespuestaBitacora>(reply.data);
        Assert.Equal("ana", data.Filtros["usuario"]);
        Assert.True(data.Total > 0);
    }

    [Fact]
    public async Task Consulta_desconocida_responde_ayuda_con_sugerencias()
    {
        var (servicio, contexto) = Crear();
        using var _ = contexto;
        var reply = await servicio.ConsultarAsync(new SolicitudAsistente
        {
            Mensaje = "xyzabc",
            Usuario = "ana"
        });
        Assert.Equal(1, reply.result);
        Assert.Contains("Puedo ayudarte", reply.mensaje);
    }
}
