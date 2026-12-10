using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RecetarioMVC.Models;

namespace RecetarioMVC.Data.Configuraciones;

public class IngresoDetalleConfiguracion : IEntityTypeConfiguration<IngresoDetalle>
{
    public void Configure(EntityTypeBuilder<IngresoDetalle> builder)
    {
        builder.ToTable("IngresosDetalle", t =>
        {
            t.HasCheckConstraint("CK_IngresosDetalle_Cantidad", "CantidadEsperada > 0");
            t.HasCheckConstraint("CK_IngresosDetalle_Recibida", "CantidadRecibida >= 0");
        });
        builder.HasKey(d => d.IdIngresoDetalle);
        builder.Property(d => d.CantidadEsperada).HasPrecision(10, 4);
        builder.Property(d => d.CantidadRecibida).HasPrecision(10, 4);
        // Un ingrediente va una sola vez por ingreso: los renglones repetidos se suman al cargar
        builder.HasIndex(d => new { d.IdIngreso, d.IdIngrediente }).IsUnique();

        builder.HasOne(d => d.Ingreso)
               .WithMany(i => i.Detalles)
               .HasForeignKey(d => d.IdIngreso)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(d => d.Ingrediente)
               .WithMany()
               .HasForeignKey(d => d.IdIngrediente)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.Unidad)
               .WithMany()
               .HasForeignKey(d => d.IdUnidad)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
