using Microsoft.EntityFrameworkCore;
using RutaFacil.Entities;

namespace RutaFacil.Data
{
    public class RutaFacilDbContext : DbContext
    {
        public RutaFacilDbContext(DbContextOptions<RutaFacilDbContext> opciones) : base(opciones)
        {
        }

        public DbSet<Cliente> Clientes { get; set; } = null!;
        public DbSet<Entrega> Entregas { get; set; } = null!;
        public DbSet<HistorialEstado> HistorialEstados { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Cliente>(entidad =>
            {
                entidad.ToTable("Clientes");
                entidad.Property(c => c.Nombre).IsRequired().HasMaxLength(100);
                entidad.Property(c => c.Telefono).IsRequired().HasMaxLength(20);
                entidad.HasIndex(c => c.Nombre);
            });

            modelBuilder.Entity<Entrega>(entidad =>
            {
                entidad.ToTable("Entregas");
                entidad.Property(e => e.Descripcion).IsRequired().HasMaxLength(200);
                entidad.Property(e => e.DireccionEntrega).IsRequired().HasMaxLength(250);

                entidad.HasOne(e => e.Cliente)
                       .WithMany(c => c.Entregas)
                       .HasForeignKey(e => e.ClienteId)
                       .OnDelete(DeleteBehavior.Restrict);

                entidad.HasIndex(e => e.Estado);
            });

            modelBuilder.Entity<HistorialEstado>(entidad =>
            {
                entidad.ToTable("HistorialEstados");
                entidad.Property(h => h.Nota).HasMaxLength(400);

                entidad.HasOne(h => h.Entrega)
                       .WithMany(e => e.Historial)
                       .HasForeignKey(h => h.EntregaId)
                       .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
