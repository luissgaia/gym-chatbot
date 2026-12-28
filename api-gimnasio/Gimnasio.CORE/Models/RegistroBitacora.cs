using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Gimnasio.CORE.Models;

/// <summary>Registro de auditoría de una acción realizada en un módulo del gimnasio.</summary>
[Table("Bitacora")]
public class RegistroBitacora
{
    [Key]
    [Column("id_bitacora")]
    public int IdBitacora { get; set; }

    [Required, StringLength(120)]
    [Column("usuario")]
    public string Usuario { get; set; } = string.Empty;

    [Required, StringLength(60)]
    [Column("modulo")]
    public string Modulo { get; set; } = string.Empty;

    [Required, StringLength(40)]
    [Column("operacion")]
    public string Operacion { get; set; } = string.Empty;

    [Required, StringLength(80)]
    [Column("entidad")]
    public string Entidad { get; set; } = string.Empty;

    [StringLength(80)]
    [Column("entidad_id")]
    public string? EntidadId { get; set; }

    [Required, StringLength(500)]
    [Column("descripcion")]
    public string Descripcion { get; set; } = string.Empty;

    /// <summary>JSON libre con los datos capturados en la acción.</summary>
    [Column("detalle")]
    public string? Detalle { get; set; }

    [Column("fecha_utc")]
    public DateTime FechaUtc { get; set; } = DateTime.UtcNow;

    [StringLength(200)]
    [Column("ruta")]
    public string? Ruta { get; set; }

    [Column("archivado")]
    public bool Archivado { get; set; }
}
