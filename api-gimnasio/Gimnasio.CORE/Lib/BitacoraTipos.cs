namespace Gimnasio.CORE.Lib;

public sealed class FiltroBitacora
{
    public string? Usuario { get; set; }
    public string? Modulo { get; set; }
    public string? Operacion { get; set; }
    public string? Entidad { get; set; }
    public string? EntidadId { get; set; }
    public string? Busqueda { get; set; }
    public DateTime? DesdeUtc { get; set; }
    public DateTime? HastaUtc { get; set; }
    public bool IncluirArchivados { get; set; }
    public int Pagina { get; set; } = 1;
    public int TamanoPagina { get; set; } = 25;
    public int Limite { get; set; } = 200;
}

public sealed class PaginaBitacora
{
    public int Total { get; set; }
    public int Pagina { get; set; }
    public int TamanoPagina { get; set; }
    public List<Models.RegistroBitacora> Registros { get; set; } = new();
}

public sealed class ResumenBitacora
{
    public int Total { get; set; }
    public Dictionary<string, int> PorModulo { get; set; } = new();
    public Dictionary<string, int> PorOperacion { get; set; } = new();
    public Dictionary<string, int> PorUsuario { get; set; } = new();
}
