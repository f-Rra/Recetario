using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RecetarioMVC.Models;

namespace RecetarioMVC.Data.Configuraciones;

public class InventarioRealizadoConfiguracion : IEntityTypeConfiguration<InventarioRealizado>
{
    public void Configure(EntityTypeBuilder<InventarioRealizado> builder)
    {
        builder.ToTable("Inventarios");
        builder.HasKey(i => i.IdInventario);

        // Se pide el último de cada depósito para saber desde cuándo contar lo que se movió
        builder.HasIndex(i => new { i.Deposito, i.Fecha });

        builder.HasOne(i => i.Usuario)
               .WithMany()
               .HasForeignKey(i => i.UsuarioId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
