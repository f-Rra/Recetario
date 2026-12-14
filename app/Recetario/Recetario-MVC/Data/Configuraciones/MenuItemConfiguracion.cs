using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RecetarioMVC.Models;

namespace RecetarioMVC.Data.Configuraciones;

public class MenuItemConfiguracion : IEntityTypeConfiguration<MenuItem>
{
    public void Configure(EntityTypeBuilder<MenuItem> builder)
    {
        builder.ToTable("MenuItems", t => t.HasCheckConstraint("CK_MenuItems_Fila", "Fila IN (1, 2, 3, 4, 5, 6, 7, 8, 9)"));
        builder.HasKey(m => m.IdMenuItem);

        // Una receta va una sola vez por día; además es lo que busca la semana
        builder.HasIndex(m => new { m.Fecha, m.IdReceta }).IsUnique();

        builder.HasOne(m => m.Receta)
               .WithMany()
               .HasForeignKey(m => m.IdReceta)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
