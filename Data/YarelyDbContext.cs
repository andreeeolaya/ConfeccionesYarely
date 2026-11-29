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

        public DbSet<Cliente> Clientes { get; set; }
        public DbSet<CategoriaPrenda> CategoriasPrenda { get; set; }
        public DbSet<Prenda> Prendas { get; set; }
        public DbSet<Diseño> Diseños { get; set; }
        public DbSet<Talla> Tallas { get; set; }
        public DbSet<Color> Colores { get; set; }
        public DbSet<Pago> Pagos => Set<Pago>();

        public DbSet<Pedido> Pedidos { get; set; }
        public DbSet<DetallePedido> DetallesPedido { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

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

            modelBuilder.Entity<Cliente>(entity =>
            {
                entity.HasKey(c => c.Id);

                entity.Property(c => c.Tipo)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(c => c.Nombre)
                    .HasMaxLength(120)
                    .IsRequired();

                entity.Property(c => c.Documento)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(c => c.Contacto)
                    .HasMaxLength(100);

                entity.HasIndex(c => c.Documento);

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint(
                        "CK_Cliente_Nombre",
                        "LEN(LTRIM(RTRIM([Nombre]))) > 0");
                });
            });

            modelBuilder.Entity<CategoriaPrenda>(entity =>
            {
                entity.HasKey(cp => cp.Id);

                entity.Property(cp => cp.Nombre)
                    .HasMaxLength(80)
                    .IsRequired();

                entity.Property(cp => cp.Descripcion)
                    .HasMaxLength(200);

                entity.HasIndex(cp => cp.Nombre)
                    .IsUnique();

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint(
                        "CK_CategoriaPrenda_Nombre",
                        "LEN(LTRIM(RTRIM([Nombre]))) > 0");
                });
            });

            modelBuilder.Entity<Prenda>(entity =>
            {
                entity.HasKey(p => p.Id);

                entity.Property(p => p.Nombre)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(p => p.Descripcion)
                    .HasMaxLength(200);

                entity.Property(p => p.PrecioBase)
                    .HasColumnType("decimal(10,2)");

                entity.HasOne(p => p.CategoriaPrenda)
                    .WithMany()
                    .HasForeignKey(p => p.CategoriaPrendaId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint(
                        "CK_Prenda_Nombre",
                        "LEN(LTRIM(RTRIM([Nombre]))) > 0");

                    t.HasCheckConstraint(
                        "CK_Prenda_PrecioBase",
                        "[PrecioBase] > 0");
                });
            });

            modelBuilder.Entity<Diseño>(entity =>
            {
                entity.HasKey(d => d.Id);

                entity.Property(d => d.Nombre)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(d => d.Descripcion)
                    .HasMaxLength(250);

                entity.Property(d => d.Referencia)
                    .HasMaxLength(255);

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint(
                        "CK_Diseño_Nombre",
                        "LEN(LTRIM(RTRIM([Nombre]))) > 0");
                });
            });

            modelBuilder.Entity<Talla>(entity =>
            {
                entity.HasKey(t => t.Id);

                entity.Property(t => t.Codigo)
                    .HasMaxLength(15)
                    .IsRequired();

                entity.Property(t => t.Descripcion)
                    .HasMaxLength(100);

                entity.HasIndex(t => t.Codigo)
                    .IsUnique();

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint(
                        "CK_Talla_Codigo",
                        "LEN(LTRIM(RTRIM([Codigo]))) > 0");
                });
            });

            modelBuilder.Entity<Color>(entity =>
            {
                entity.HasKey(co => co.Id);

                entity.Property(co => co.Nombre)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(co => co.CodigoHex)
                    .HasMaxLength(15);

                entity.HasIndex(co => co.Nombre)
                    .IsUnique();

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint(
                        "CK_Color_Nombre",
                        "LEN(LTRIM(RTRIM([Nombre]))) > 0");
                });
            });

            modelBuilder.Entity<Pago>(entity =>
            {
                entity.Property(p => p.Monto).HasColumnType("decimal(18,2)");
                entity.HasOne(p => p.Pedido)
                      .WithMany()
                      .HasForeignKey(p => p.PedidoId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
