using Gimnasio.CORE.Models;
using Microsoft.EntityFrameworkCore;

namespace Gimnasio.INFRASTRUCTURE.Context;

public class GimnasioContext : DbContext
{
    public GimnasioContext(DbContextOptions<GimnasioContext> options) : base(options)
    {
    }

    public DbSet<RegistroBitacora> Bitacora => Set<RegistroBitacora>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RegistroBitacora>(entidad =>
        {
            entidad.ToTable("Bitacora");
            entidad.HasKey(x => x.IdBitacora);
            entidad.Property(x => x.IdBitacora).HasColumnName("id_bitacora").ValueGeneratedOnAdd();
            entidad.Property(x => x.Usuario).HasColumnName("usuario").HasMaxLength(120).IsRequired();
            entidad.Property(x => x.Modulo).HasColumnName("modulo").HasMaxLength(60).IsRequired();
            entidad.Property(x => x.Operacion).HasColumnName("operacion").HasMaxLength(40).IsRequired();
            entidad.Property(x => x.Entidad).HasColumnName("entidad").HasMaxLength(80).IsRequired();
            entidad.Property(x => x.EntidadId).HasColumnName("entidad_id").HasMaxLength(80);
            entidad.Property(x => x.Descripcion).HasColumnName("descripcion").HasMaxLength(500).IsRequired();
            entidad.Property(x => x.Detalle).HasColumnName("detalle");
            entidad.Property(x => x.FechaUtc).HasColumnName("fecha_utc");
            entidad.Property(x => x.Ruta).HasColumnName("ruta").HasMaxLength(200);
            entidad.Property(x => x.Archivado).HasColumnName("archivado").HasDefaultValue(false);

            entidad.HasIndex(x => x.FechaUtc).HasDatabaseName("IX_Bitacora_FechaUtc");
            entidad.HasIndex(x => x.Usuario).HasDatabaseName("IX_Bitacora_Usuario");
            entidad.HasIndex(x => x.Modulo).HasDatabaseName("IX_Bitacora_Modulo");
            entidad.HasIndex(x => new { x.Entidad, x.EntidadId }).HasDatabaseName("IX_Bitacora_Entidad");
        });
    }
}
