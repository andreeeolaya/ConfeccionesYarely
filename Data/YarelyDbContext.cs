using ConfeccionesYarely.Constants;
using ConfeccionesYarely.Models;
using Microsoft.EntityFrameworkCore;

namespace ConfeccionesYarely.Data
{
    public class YarelyDbContext : DbContext
    {
        public YarelyDbContext(DbContextOptions<YarelyDbContext> options)
            : base(options)
        {
        }

        public DbSet<Rol> Roles { get; set; }
        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Bitacora> Bitacoras { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configuración de Rol
            modelBuilder.Entity<Rol>(entity =>
            {
                entity.HasKey(r => r.IdRol);

                entity.Property(r => r.Nombre)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(r => r.Descripcion)
                    .HasMaxLength(150);

                entity.HasIndex(r => r.Nombre)
                    .IsUnique();

                entity.HasData(
                    new Rol
                    {
                        IdRol = RolIds.Administrador,
                        Nombre = "Administrador",
                        Descripcion = "Administracion general del sistema."
                    },
                    new Rol
                    {
                        IdRol = RolIds.RecepcionVentas,
                        Nombre = "RecepcionVentas",
                        Descripcion = "Gestion de clientes, pedidos, cotizaciones, pagos y entregas."
                    },
                    new Rol
                    {
                        IdRol = RolIds.Produccion,
                        Nombre = "Produccion",
                        Descripcion = "Gestion de ordenes de produccion y control de calidad."
                    },
                    new Rol
                    {
                        IdRol = RolIds.Operario,
                        Nombre = "Operario",
                        Descripcion = "Registro de avances y tareas asignadas."
                    }
                );
            });

            // Configuración de Usuario
            modelBuilder.Entity<Usuario>(entity =>
            {
                entity.HasKey(u => u.IdUsuario);

                entity.Property(u => u.NombreCompleto)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(u => u.NombreUsuario)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(u => u.PasswordHash)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.HasIndex(u => u.NombreUsuario)
                    .IsUnique();

                entity.HasOne(u => u.Rol)
                    .WithMany()
                    .HasForeignKey(u => u.IdRol)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint(
                        "CK_Usuario_NombreUsuario",
                        "LEN(LTRIM(RTRIM([NombreUsuario]))) > 0");

                    t.HasCheckConstraint(
                        "CK_Usuario_NombreCompleto",
                        "LEN(LTRIM(RTRIM([NombreCompleto]))) > 0");
                });
            });

            // Configuración de Bitacora
            modelBuilder.Entity<Bitacora>(entity =>
            {
                entity.HasKey(b => b.IdBitacora);

                entity.Property(b => b.Accion)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(b => b.Modulo)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(b => b.Descripcion)
                    .HasMaxLength(500);

                entity.Property(b => b.DireccionIp)
                    .HasMaxLength(45);

                entity.Property(b => b.FechaRegistro)
                    .IsRequired();

                entity.HasOne(b => b.Usuario)
                    .WithMany()
                    .HasForeignKey(b => b.IdUsuario)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(b => b.IdUsuario);

                entity.HasIndex(b => b.FechaRegistro);

                entity.HasIndex(b => new
                {
                    b.Modulo,
                    b.FechaRegistro
                });

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint(
                        "CK_Bitacora_Accion",
                        "LEN(LTRIM(RTRIM([Accion]))) > 0");

                    t.HasCheckConstraint(
                        "CK_Bitacora_Modulo",
                        "LEN(LTRIM(RTRIM([Modulo]))) > 0");
                });
            });
        }
    }
}