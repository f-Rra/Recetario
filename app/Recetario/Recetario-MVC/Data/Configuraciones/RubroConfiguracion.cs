using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RecetarioMVC.Models;

namespace RecetarioMVC.Data.Configuraciones;

public class RubroConfiguracion : IEntityTypeConfiguration<Rubro>
{
    public void Configure(EntityTypeBuilder<Rubro> builder)
    {
        builder.ToTable("Rubros");
        builder.HasKey(r => r.IdRubro);
        builder.Property(r => r.Nombre).HasMaxLength(60).IsRequired();
        builder.HasIndex(r => r.Nombre).IsUnique();
    }
}
