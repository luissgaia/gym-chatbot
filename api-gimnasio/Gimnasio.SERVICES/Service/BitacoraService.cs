using System.Text.Json;
using Gimnasio.CORE.Interfaces;
using Gimnasio.CORE.Lib;
using Gimnasio.CORE.Models;

namespace Gimnasio.SERVICES.Service;

public sealed class BitacoraService
{
    private readonly IBitacoraRepository _repositorio;

    public BitacoraService(IBitacoraRepository repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<RegistroBitacora> RegistrarAccionAsync(
        string moduloId,
        AccionModuloRequest solicitud,
        string? usuarioHeader,
        CancellationToken ct = default)
    {
        var modulo = CatalogoModulos.Buscar(moduloId)
            ?? throw new ArgumentException($"El módulo '{moduloId}' no existe.");
        var accionId = string.IsNullOrWhiteSpace(solicitud.Accion)
            ? modulo.Acciones.FirstOrDefault()?.Id
            : solicitud.Accion;
        var accion = modulo.Acciones.FirstOrDefault(a =>
                string.Equals(a.Id, accionId, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException($"La acción '{solicitud.Accion}' no existe en el módulo '{modulo.Id}'.");

        var usuario = (solicitud.Usuario ?? usuarioHeader ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(usuario))
        {
            usuario = "anonimo";
        }

        var descripcion = string.IsNullOrWhiteSpace(solicitud.Descripcion)
            ? $"{accion.DescripcionBase}{(string.IsNullOrWhiteSpace(solicitud.EntidadId) ? string.Empty : $" #{solicitud.EntidadId}")}"
            : solicitud.Descripcion.Trim();
        if (descripcion.Length > 500)
        {
            descripcion = descripcion[..497] + "...";
        }

        var registro = new RegistroBitacora
        {
            Usuario = usuario,
            Modulo = modulo.Id,
            Operacion = accion.Operacion,
            Entidad = accion.Entidad,
            EntidadId = string.IsNullOrWhiteSpace(solicitud.EntidadId) ? null : solicitud.EntidadId.Trim(),
            Descripcion = descripcion,
            Detalle = solicitud.Detalle is null ? null : JsonSerializer.Serialize(solicitud.Detalle),
            FechaUtc = DateTime.UtcNow,
            Ruta = $"/{modulo.Ruta}"
        };

        return await _repositorio.AgregarAsync(registro, ct);
    }

    public Task<PaginaBitacora> ListarAsync(FiltroBitacora filtro, CancellationToken ct = default) =>
        _repositorio.ListarAsync(filtro, ct);

    public Task<RegistroBitacora?> ObtenerAsync(int id, CancellationToken ct = default) =>
        _repositorio.ObtenerAsync(id, ct);

    public Task<ResumenBitacora> ResumenAsync(FiltroBitacora filtro, CancellationToken ct = default) =>
        _repositorio.ResumenAsync(filtro, ct);

    public Task<bool> ArchivarAsync(int id, CancellationToken ct = default) =>
        _repositorio.ArchivarAsync(id, ct);
}
