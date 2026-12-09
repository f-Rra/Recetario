using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RecetarioMVC.Models;

namespace RecetarioMVC.Data.Configuraciones;

public class IngresoConfiguracion : IEntityTypeConfiguration<Ingreso>
{
    public void Configure(EntityTypeBuilder<Ingreso> builder)
    {
        builder.ToTable("Ingresos", t => t.HasCheckConstraint("CK_Ingresos_Rubro", "Rubro IN (1, 2, 3, 4)"));
        builder.HasKey(i => i.IdIngreso);
        builder.HasIndex(i => i.Fecha);

        builder.HasOne(i => i.Usuario)
               .WithMany()
               .HasForeignKey(i => i.UsuarioId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
