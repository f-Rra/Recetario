using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RecetarioMVC.Models;

namespace RecetarioMVC.Data.Configuraciones;

public class IngresoConfiguracion : IEntityTypeConfiguration<Ingreso>
{
    public void Configure(EntityTypeBuilder<Ingreso> builder)
    {
        builder.ToTable("Ingresos", t => t.HasCheckConstraint("CK_Ingresos_Proveedor", "Proveedor IN (1, 2, 3, 4)"));
        builder.HasKey(i => i.IdIngreso);
        builder.HasIndex(i => i.Fecha);

        // Dos personas controlando el mismo ingreso, o una borrándolo mientras otra lo recibe:
        // la segunda no lo encuentra como lo leyó y no se carga el stock dos veces
        builder.Property(i => i.FechaControl).IsConcurrencyToken();

        builder.HasOne(i => i.ControladoPor)
               .WithMany()
               .HasForeignKey(i => i.ControladoPorId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.Usuario)
               .WithMany()
               .HasForeignKey(i => i.UsuarioId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
