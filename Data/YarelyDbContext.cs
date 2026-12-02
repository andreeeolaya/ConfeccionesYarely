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
        public DbSet<Entrega> Entregas { get; set; }
        public DbSet<Pedido> Pedidos { get; set; }
        public DbSet<DetallePedido> DetallesPedido { get; set; }
        public DbSet<OrdenProduccion> OrdenesProduccion { get; set; }
        public DbSet<EtapaProduccion> EtapasProduccion { get; set; }
        public DbSet<AvanceProduccion> AvancesProduccion { get; set; }
        public DbSet<ControlCalidad> ControlesCalidad { get; set; }
        public DbSet<Material> Materiales { get; set; }
        public DbSet<Proveedor> Proveedores { get; set; }
        public DbSet<Compra> Compras { get; set; }
        public DbSet<DetalleCompra> DetallesCompra { get; set; }
        public DbSet<MovimientoInventario> MovimientosInventario { get; set; }
        public DbSet<ConsumoMaterial> ConsumosMaterial { get; set; }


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
                entity.HasKey(p => p.Id);

                entity.Property(p => p.Monto)
                      .HasColumnType("decimal(18,2)");

                entity.Property(p => p.TipoPago)
                      .HasMaxLength(30)
                      .HasDefaultValue("Anticipo")
                      .IsRequired();

                entity.Property(p => p.NumeroReferencia)
                      .HasMaxLength(100);

                entity.HasOne(p => p.Pedido)
                      .WithMany()
                      .HasForeignKey(p => p.PedidoId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(p => p.RegistradoPor)
                      .WithMany()
                      .HasForeignKey(p => p.RegistradoPorId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint(
                        "CK_Pago_Monto",
                        "[Monto] > 0");

                    t.HasCheckConstraint(
                        "CK_Pago_TipoPago",
                        "[TipoPago] IN ('Anticipo','Abono','Pago final')");
                });
            });

            modelBuilder.Entity<Entrega>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.HasOne(e => e.Pedido)
                      .WithMany()
                      .HasForeignKey(e => e.PedidoId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.DetallePedido)
                      .WithMany()
                      .HasForeignKey(e => new
                      {
                          e.DetallePedidoId,
                          e.PedidoId
                      })
                      .HasPrincipalKey(d => new
                      {
                          d.Id,
                          d.PedidoId
                      })
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Responsable)
                      .WithMany()
                      .HasForeignKey(e => e.ResponsableId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.Property(e => e.RecibidoPor)
                      .HasMaxLength(120)
                      .IsRequired();

                entity.Property(e => e.Observaciones)
                      .HasMaxLength(500);

                entity.HasIndex(e => e.PedidoId);

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint(
                        "CK_Entrega_Cantidad",
                        "[CantidadEntregada] > 0");

                    t.HasCheckConstraint(
                        "CK_Entrega_RecibidoPor",
                        "LEN(LTRIM(RTRIM([RecibidoPor]))) > 0");
                });
            });

            modelBuilder.Entity<OrdenProduccion>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.HasIndex(x => x.PedidoId)
                      .IsUnique();

                entity.HasOne(x => x.Pedido)
                      .WithMany()
                      .HasForeignKey(x => x.PedidoId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Responsable)
                      .WithMany()
                      .HasForeignKey(x => x.ResponsableId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.Property(x => x.Estado)
                      .HasMaxLength(30)
                      .IsRequired();

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint(
                        "CK_OrdenProduccion_Estado",
                        "[Estado] IN ('Pendiente','En proceso','Pausada','Control de calidad','Finalizada','Cancelada')");
                });
            });

            modelBuilder.Entity<EtapaProduccion>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.HasIndex(x => x.Nombre)
                      .IsUnique();

                entity.HasIndex(x => x.Orden)
                      .IsUnique();

                entity.Property(x => x.Nombre)
                      .HasMaxLength(60)
                      .IsRequired();
                entity.HasData(
                    new EtapaProduccion
                    {
                        Id = 1,
                        Nombre = "Corte",
                        Orden = 1,
                        Activa = true
                    },
                    new EtapaProduccion
                    {
                        Id = 2,
                        Nombre = "Preparación",
                        Orden = 2,
                        Activa = true
                    },
                    new EtapaProduccion
                    {
                        Id = 3,
                        Nombre = "Costura",
                        Orden = 3,
                        Activa = true
                    },
                    new EtapaProduccion
                    {
                        Id = 4,
                        Nombre = "Acabado",
                        Orden = 4,
                        Activa = true
                    },
                    new EtapaProduccion
                    {
                        Id = 5,
                        Nombre = "Revisión final",
                        Orden = 5,
                        Activa = true
                    }
                );
            });

            modelBuilder.Entity<AvanceProduccion>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.HasOne(x => x.OrdenProduccion)
                      .WithMany(x => x.Avances)
                      .HasForeignKey(x => x.OrdenProduccionId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(x => x.EtapaProduccion)
                      .WithMany(x => x.Avances)
                      .HasForeignKey(x => x.EtapaProduccionId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Operario)
                      .WithMany()
                      .HasForeignKey(x => x.OperarioId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint(
                        "CK_Avance_Porcentaje",
                        "[Porcentaje] BETWEEN 0 AND 100");
                });
            });

            modelBuilder.Entity<ControlCalidad>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.HasOne(x => x.OrdenProduccion)
                      .WithMany(x => x.ControlesCalidad)
                      .HasForeignKey(x => x.OrdenProduccionId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(x => x.Inspector)
                      .WithMany()
                      .HasForeignKey(x => x.InspectorId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.Property(x => x.Resultado)
                      .HasMaxLength(20)
                      .IsRequired();
            });
            modelBuilder.Entity<Material>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.HasIndex(x => x.Codigo)
                      .IsUnique();

                entity.Property(x => x.Codigo)
                      .HasMaxLength(30)
                      .IsRequired();

                entity.Property(x => x.Nombre)
                      .HasMaxLength(100)
                      .IsRequired();

                entity.Property(x => x.StockActual)
                      .HasColumnType("decimal(18,3)");

                entity.Property(x => x.StockMinimo)
                      .HasColumnType("decimal(18,3)");

                entity.Property(x => x.CostoUnitario)
                      .HasColumnType("decimal(18,2)");

                entity.ToTable(t =>
                {
                    t.HasCheckConstraint(
                        "CK_Material_Stock",
                        "[StockActual] >= 0 AND [StockMinimo] >= 0");

                    t.HasCheckConstraint(
                        "CK_Material_Costo",
                        "[CostoUnitario] >= 0");
                });
            });

           
            modelBuilder.Entity<Proveedor>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.Property(x => x.Nombre)
                      .HasMaxLength(120)
                      .IsRequired();

                entity.HasIndex(x => x.Ruc)
                      .IsUnique()
                      .HasFilter("[Ruc] IS NOT NULL");
            });

        

            modelBuilder.Entity<Compra>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.HasOne(x => x.Proveedor)
                      .WithMany(x => x.Compras)
                      .HasForeignKey(x => x.ProveedorId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.Property(x => x.Total)
                      .HasColumnType("decimal(18,2)");
            });

         

            modelBuilder.Entity<DetalleCompra>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.HasOne(x => x.Compra)
                      .WithMany(x => x.Detalles)
                      .HasForeignKey(x => x.CompraId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(x => x.Material)
                      .WithMany(x => x.DetallesCompra)
                      .HasForeignKey(x => x.MaterialId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.Property(x => x.Cantidad)
                      .HasColumnType("decimal(18,3)");

                entity.Property(x => x.PrecioUnitario)
                      .HasColumnType("decimal(18,2)");

                entity.Property(x => x.Subtotal)
                      .HasColumnType("decimal(18,2)");
            });

            

            modelBuilder.Entity<MovimientoInventario>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.HasOne(x => x.Material)
                      .WithMany(x => x.Movimientos)
                      .HasForeignKey(x => x.MaterialId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Compra)
                      .WithMany()
                      .HasForeignKey(x => x.CompraId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.OrdenProduccion)
                      .WithMany()
                      .HasForeignKey(x => x.OrdenProduccionId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.Property(x => x.Cantidad)
                      .HasColumnType("decimal(18,3)");

                entity.Property(x => x.StockAnterior)
                      .HasColumnType("decimal(18,3)");

                entity.Property(x => x.StockNuevo)
                      .HasColumnType("decimal(18,3)");
            });

          

            modelBuilder.Entity<ConsumoMaterial>(entity =>
            {
                entity.HasKey(x => x.Id);

                entity.HasOne(x => x.OrdenProduccion)
                      .WithMany(x => x.Consumos)
                      .HasForeignKey(x => x.OrdenProduccionId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Material)
                      .WithMany(x => x.Consumos)
                      .HasForeignKey(x => x.MaterialId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.Property(x => x.Cantidad)
                      .HasColumnType("decimal(18,3)");

                entity.Property(x => x.CostoUnitario)
                      .HasColumnType("decimal(18,2)");
            });



        }
    }
}
