using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RecetarioMVC.Models;

namespace RecetarioMVC.Data.Configuraciones;

public class SubrubroConfiguracion : IEntityTypeConfiguration<Subrubro>
{
    public void Configure(EntityTypeBuilder<Subrubro> builder)
    {
        builder.ToTable("Subrubros");
        builder.HasKey(s => s.IdSubrubro);
        builder.Property(s => s.Nombre).HasMaxLength(60).IsRequired();
        // El mismo nombre puede repetirse en otro rubro (Descartables y Limpieza tienen utensilios)
        builder.HasIndex(s => new { s.IdRubro, s.Nombre }).IsUnique();

        builder.HasOne(s => s.Rubro)
               .WithMany(r => r.Subrubros)
               .HasForeignKey(s => s.IdRubro)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
