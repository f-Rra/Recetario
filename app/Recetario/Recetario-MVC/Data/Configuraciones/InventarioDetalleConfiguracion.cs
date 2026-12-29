using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RecetarioMVC.Models;

namespace RecetarioMVC.Data.Configuraciones;

public class InventarioDetalleConfiguracion : IEntityTypeConfiguration<InventarioDetalle>
{
    public void Configure(EntityTypeBuilder<InventarioDetalle> builder)
    {
        builder.ToTable("InventariosDetalle");
        builder.HasKey(d => d.IdInventarioDetalle);
        builder.Property(d => d.Sistema).HasPrecision(10, 4);
        builder.Property(d => d.Contado).HasPrecision(10, 4);
        builder.HasIndex(d => new { d.IdInventario, d.IdIngrediente }).IsUnique();

        builder.HasOne(d => d.Inventario)
               .WithMany(i => i.Detalles)
               .HasForeignKey(d => d.IdInventario)
               .OnDelete(DeleteBehavior.Cascade);

        // Un ingrediente que solo se contó, sin movimientos ni recetas, se puede seguir borrando
        builder.HasOne(d => d.Ingrediente)
               .WithMany()
               .HasForeignKey(d => d.IdIngrediente)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(d => d.Unidad)
               .WithMany()
               .HasForeignKey(d => d.IdUnidad)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
