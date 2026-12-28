using Gimnasio.CORE.Interfaces;
using Gimnasio.CORE.Lib;
using Gimnasio.CORE.Models;
using Gimnasio.INFRASTRUCTURE.Context;
using Microsoft.EntityFrameworkCore;

namespace Gimnasio.INFRASTRUCTURE.Repository;

public sealed class BitacoraRepository : IBitacoraRepository
{
    private readonly GimnasioContext _context;

    public BitacoraRepository(GimnasioContext context)
    {
        _context = context;
    }

    private IQueryable<RegistroBitacora> Filtrar(FiltroBitacora filtro)
    {
        var query = _context.Bitacora.AsNoTracking().AsQueryable();
        if (!filtro.IncluirArchivados)
        {
            query = query.Where(r => !r.Archivado);
        }
        if (!string.IsNullOrWhiteSpace(filtro.Usuario))
        {
            var usuario = filtro.Usuario.Trim().ToLower();
            query = query.Where(r => r.Usuario.ToLower() == usuario);
        }
        if (!string.IsNullOrWhiteSpace(filtro.Modulo))
        {
            var modulo = filtro.Modulo.Trim().ToLower();
            query = query.Where(r => r.Modulo.ToLower() == modulo);
        }
        if (!string.IsNullOrWhiteSpace(filtro.Operacion))
        {
            var operacion = filtro.Operacion.Trim().ToUpper();
            query = query.Where(r => r.Operacion.ToUpper() == operacion);
        }
        if (!string.IsNullOrWhiteSpace(filtro.Entidad))
        {
            var entidad = filtro.Entidad.Trim().ToLower();
            query = query.Where(r => r.Entidad.ToLower() == entidad);
        }
        if (!string.IsNullOrWhiteSpace(filtro.EntidadId))
        {
            var id = filtro.EntidadId.Trim().ToLower();
            if (id.All(char.IsDigit))
            {
                var sufijo = "-" + id;
                query = query.Where(r => r.EntidadId != null
                    && (r.EntidadId.ToLower() == id || r.EntidadId.ToLower().EndsWith(sufijo)));
            }
            else
            {
                query = query.Where(r => r.EntidadId != null && r.EntidadId.ToLower() == id);
            }
        }
        if (filtro.DesdeUtc.HasValue)
        {
            var desde = filtro.DesdeUtc.Value;
            query = query.Where(r => r.FechaUtc >= desde);
        }
        if (filtro.HastaUtc.HasValue)
        {
            var hasta = filtro.HastaUtc.Value;
            query = query.Where(r => r.FechaUtc <= hasta);
        }
        if (!string.IsNullOrWhiteSpace(filtro.Busqueda))
        {
            var texto = filtro.Busqueda.Trim().ToLower();
            query = query.Where(r =>
                r.Descripcion.ToLower().Contains(texto)
                || r.Usuario.ToLower().Contains(texto)
                || r.Modulo.ToLower().Contains(texto)
                || r.Entidad.ToLower().Contains(texto)
                || (r.EntidadId != null && r.EntidadId.ToLower().Contains(texto))
                || (r.Detalle != null && r.Detalle.ToLower().Contains(texto)));
        }
        return query;
    }

    public async Task<PaginaBitacora> ListarAsync(FiltroBitacora filtro, CancellationToken ct = default)
    {
        var pagina = Math.Max(1, filtro.Pagina);
        var tamano = Math.Clamp(filtro.TamanoPagina, 1, 100);
        var query = Filtrar(filtro);
        var total = await query.CountAsync(ct);
        var registros = await query
            .OrderByDescending(r => r.FechaUtc)
            .ThenByDescending(r => r.IdBitacora)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .ToListAsync(ct);
        return new PaginaBitacora
        {
            Total = total,
            Pagina = pagina,
            TamanoPagina = tamano,
            Registros = registros
        };
    }

    public async Task<ResumenBitacora> ResumenAsync(FiltroBitacora filtro, CancellationToken ct = default)
    {
        var registros = await Filtrar(filtro).ToListAsync(ct);
        return new ResumenBitacora
        {
            Total = registros.Count,
            PorModulo = registros.GroupBy(r => r.Modulo)
                .OrderByDescending(g => g.Count())
                .ToDictionary(g => g.Key, g => g.Count()),
            PorOperacion = registros.GroupBy(r => r.Operacion)
                .OrderByDescending(g => g.Count())
                .ToDictionary(g => g.Key, g => g.Count()),
            PorUsuario = registros.GroupBy(r => r.Usuario)
                .OrderByDescending(g => g.Count())
                .ToDictionary(g => g.Key, g => g.Count())
        };
    }

    public async Task<RegistroBitacora?> ObtenerAsync(int idBitacora, CancellationToken ct = default) =>
        await _context.Bitacora.AsNoTracking().FirstOrDefaultAsync(r => r.IdBitacora == idBitacora, ct);

    public async Task<RegistroBitacora> AgregarAsync(RegistroBitacora registro, CancellationToken ct = default)
    {
        if (registro.FechaUtc == default)
        {
            registro.FechaUtc = DateTime.UtcNow;
        }
        _context.Bitacora.Add(registro);
        await _context.SaveChangesAsync(ct);
        return registro;
    }

    public async Task<List<string>> UsuariosAsync(CancellationToken ct = default) =>
        await _context.Bitacora.AsNoTracking()
            .Where(r => !r.Archivado)
            .Select(r => r.Usuario)
            .Distinct()
            .OrderBy(u => u)
            .ToListAsync(ct);

    public async Task<bool> ArchivarAsync(int idBitacora, CancellationToken ct = default)
    {
        var registro = await _context.Bitacora.FirstOrDefaultAsync(r => r.IdBitacora == idBitacora, ct);
        if (registro is null)
        {
            return false;
        }
        registro.Archivado = true;
        await _context.SaveChangesAsync(ct);
        return true;
    }
}
