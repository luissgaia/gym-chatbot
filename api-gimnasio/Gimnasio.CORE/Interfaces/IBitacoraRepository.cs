using Gimnasio.CORE.Lib;
using Gimnasio.CORE.Models;

namespace Gimnasio.CORE.Interfaces;

public interface IBitacoraRepository
{
    Task<PaginaBitacora> ListarAsync(FiltroBitacora filtro, CancellationToken ct = default);
    Task<ResumenBitacora> ResumenAsync(FiltroBitacora filtro, CancellationToken ct = default);
    Task<RegistroBitacora?> ObtenerAsync(int idBitacora, CancellationToken ct = default);
    Task<RegistroBitacora> AgregarAsync(RegistroBitacora registro, CancellationToken ct = default);
    Task<List<string>> UsuariosAsync(CancellationToken ct = default);
    Task<bool> ArchivarAsync(int idBitacora, CancellationToken ct = default);
}
