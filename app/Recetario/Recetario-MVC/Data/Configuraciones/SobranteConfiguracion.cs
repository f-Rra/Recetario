using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RecetarioMVC.Models;

namespace RecetarioMVC.Data.Configuraciones;

public class SobranteConfiguracion : IEntityTypeConfiguration<Sobrante>
{
    public void Configure(EntityTypeBuilder<Sobrante> builder)
    {
        builder.ToTable("Sobrantes", t =>
        {
            t.HasCheckConstraint("CK_Sobrantes_Cantidad", "Cantidad > 0");
            t.HasCheckConstraint("CK_Sobrantes_Lugar", "Lugar IN (1, 2)");
            t.HasCheckConstraint("CK_Sobrantes_Cierre", "Cierre IN (1, 2)");
        });
        builder.HasKey(s => s.IdSobrante);
        builder.Property(s => s.Cantidad).HasPrecision(10, 4);

        // Lo que se busca siempre son los que siguen en la cocina
        builder.HasIndex(s => s.FechaCierre);
        builder.Property(s => s.FechaCierre).IsConcurrencyToken();

        builder.HasOne(s => s.CerradoPor).WithMany().HasForeignKey(s => s.CerradoPorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.Ingrediente).WithMany().HasForeignKey(s => s.IdIngrediente).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.Unidad).WithMany().HasForeignKey(s => s.IdUnidad).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.Comanda).WithMany().HasForeignKey(s => s.IdComanda).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.Usuario).WithMany().HasForeignKey(s => s.UsuarioId).OnDelete(DeleteBehavior.Restrict);
    }
}
