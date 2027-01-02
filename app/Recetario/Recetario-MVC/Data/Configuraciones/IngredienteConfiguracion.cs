using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RecetarioMVC.Models;

namespace RecetarioMVC.Data.Configuraciones;

public class IngredienteConfiguracion : IEntityTypeConfiguration<Ingrediente>
{
    public void Configure(EntityTypeBuilder<Ingrediente> builder)
    {
        builder.ToTable("Ingredientes", t =>
        {
            t.HasCheckConstraint("CK_Ingredientes_StockMinimo", "StockMinimo >= 0");
            t.HasCheckConstraint("CK_Ingredientes_TamanoEnvase", "TamanoEnvase IS NULL OR TamanoEnvase > 0");
            t.HasCheckConstraint("CK_Ingredientes_Proveedor", "Proveedor IS NULL OR Proveedor IN (1, 2, 3, 4)");
        });
        builder.HasKey(i => i.IdIngrediente);
        builder.Property(i => i.Codigo).HasMaxLength(20).IsRequired();
        builder.Property(i => i.Descripcion).HasMaxLength(100).IsRequired();
        // Los ingredientes que ya existían quedan en bodega; los refrigerados
        // se reasignan por script. El centinela es 0 —valor que el
        // enum no usa— así el default solo actúa si nadie indicó el depósito.
        builder.Property(i => i.Deposito)
               .HasDefaultValue(Deposito.Bodega)
               .HasSentinel((Deposito)0);
        // Token de concurrencia: el UPDATE del stock lleva "WHERE StockActual = <lo que se leyó>".
        // Si otra persona lo cambió entre la lectura y el guardado, no actualiza ninguna fila y EF
        // lanza DbUpdateConcurrencyException en lugar de pisar el cambio de la otra.
        // No agrega ninguna columna: se compara contra el propio valor del stock.
        builder.Property(i => i.StockActual).HasPrecision(10, 4).IsConcurrencyToken();
        builder.Property(i => i.StockMinimo).HasPrecision(10, 4);
        builder.Property(i => i.TamanoEnvase).HasPrecision(10, 4);
        builder.HasIndex(i => i.Codigo).IsUnique();

        builder.HasOne(i => i.Subrubro)
               .WithMany()
               .HasForeignKey(i => i.IdSubrubro)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.Unidad)
               .WithMany()
               .HasForeignKey(i => i.IdUnidad)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
