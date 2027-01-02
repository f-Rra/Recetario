using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RecetarioMVC.Models;

namespace RecetarioMVC.Data.Configuraciones;

public class ArticuloConfiguracion : IEntityTypeConfiguration<Articulo>
{
    public void Configure(EntityTypeBuilder<Articulo> builder)
    {
        builder.ToTable("Articulos", t =>
        {
            t.HasCheckConstraint("CK_Articulos_SueltasPorEnvase", "SueltasPorEnvase IS NULL OR SueltasPorEnvase > 0");
            t.HasCheckConstraint("CK_Articulos_Contenido", "Contenido IS NULL OR Contenido > 0");
        });
        builder.HasKey(a => a.IdArticulo);
        builder.Property(a => a.Descripcion).HasMaxLength(120).IsRequired();
        builder.Property(a => a.Marca).HasMaxLength(60);
        builder.Property(a => a.Envase).HasMaxLength(20);
        builder.Property(a => a.Contenido).HasPrecision(10, 4);

        // Los artículos son parte del ingrediente: si se puede borrar (no tiene recetas ni
        // historial), se van con él
        builder.HasOne(a => a.Ingrediente)
               .WithMany(i => i.Articulos)
               .HasForeignKey(a => a.IdIngrediente)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.Subrubro)
               .WithMany()
               .HasForeignKey(a => a.IdSubrubro)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
