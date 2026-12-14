using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RecetarioMVC.Models;

namespace RecetarioMVC.Data.Configuraciones;

public class MenuCambioConfiguracion : IEntityTypeConfiguration<MenuCambio>
{
    public void Configure(EntityTypeBuilder<MenuCambio> builder)
    {
        builder.ToTable("MenuCambios", t => t.HasCheckConstraint("CK_MenuCambios_Fila", "Fila IN (1, 2, 3, 4, 5, 6, 7, 8, 9)"));
        builder.HasKey(c => c.IdMenuCambio);
        builder.Property(c => c.Motivo).HasMaxLength(200);

        // La lista de la semana se busca por día
        builder.HasIndex(c => c.Fecha);

        // Si una receta se da de baja, el cambio sigue contando qué se reemplazó
        builder.HasOne(c => c.RecetaAnterior).WithMany().HasForeignKey(c => c.IdRecetaAnterior).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(c => c.RecetaNueva).WithMany().HasForeignKey(c => c.IdRecetaNueva).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(c => c.Usuario).WithMany().HasForeignKey(c => c.UsuarioId).OnDelete(DeleteBehavior.Restrict);
    }
}
