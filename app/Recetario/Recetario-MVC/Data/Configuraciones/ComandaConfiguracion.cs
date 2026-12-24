using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RecetarioMVC.Models;

namespace RecetarioMVC.Data.Configuraciones;

public class ComandaConfiguracion : IEntityTypeConfiguration<Comanda>
{
    public void Configure(EntityTypeBuilder<Comanda> builder)
    {
        builder.ToTable("Comandas", t =>
        {
            t.HasCheckConstraint("CK_Comandas_Porciones", "Porciones > 0");
            t.HasCheckConstraint("CK_Comandas_Estado", "Estado IN (2, 3)");
            t.HasCheckConstraint("CK_Comandas_PorcionesSobrantes",
                "PorcionesSobrantes IS NULL OR (PorcionesSobrantes >= 0 AND PorcionesSobrantes <= Porciones)");
        });
        builder.HasKey(c => c.IdComanda);

        // Las que se sacaron del día no existen para el resto del sistema
        builder.HasQueryFilter(c => !c.Quitada);

        // El listado de comandas y el tablero filtran por rango de fechas y ordenan de la
        // más nueva a la más vieja: sin este índice, cada consulta recorre la tabla entera
        builder.HasIndex(c => c.Fecha);

        // El bodeguero y el tablero buscan por estado (las pendientes de entrega)
        builder.HasIndex(c => new { c.Estado, c.Fecha });

        // Entregar y anular la misma comanda a la vez: el que llega segundo no la encuentra como
        // la leyó y se frena. Sin esto se podía borrar una comanda cuyo stock ya había bajado
        builder.Property(c => c.Estado).IsConcurrencyToken();

        builder.HasOne(c => c.Receta)
               .WithMany()
               .HasForeignKey(c => c.IdReceta)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Usuario)
               .WithMany()
               .HasForeignKey(c => c.UsuarioId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Persona)
               .WithMany()
               .HasForeignKey(c => c.IdPersona)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
