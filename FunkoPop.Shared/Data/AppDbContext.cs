using FunkoPop.Shared.Domain;
using FunkoPop.Shared.Generators;
using FunkoPop.Shared.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;

namespace FunkoPop.Shared.Data;

/// <summary>
/// Contexto de base de datos de Entity Framework Core.
/// Gestiona las entidades de Funkos, categorías, ítems de carrito y usuarios de Identity.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options) {
    /// <summary>Conjunto de funkos almacenados en la base de datos relacional.</summary>
    public DbSet<Funko> Funkos => Set<Funko>();

    /// <summary>Conjunto de categorías asociables a los funkos.</summary>
    public DbSet<Categoria> Categorias => Set<Categoria>();

    /// <summary>Conjunto de elementos añadidos a los carritos de compra de los usuarios.</summary>
    public DbSet<CarritoItem> CarritoItems => Set<CarritoItem>();

    /// <summary>
    /// Configura el modelo de datos y sus mapeos mediante Fluent API.
    /// Establece índices, restricciones, concurrencia en PostgreSQL y relaciones entre entidades.
    /// </summary>
    /// <param name="modelBuilder">El constructor de modelos utilizado para configurar las entidades de la base de datos.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder) {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Funko>(entity => {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Nombre).HasMaxLength(100).IsRequired();
            entity.HasIndex(p => p.Nombre).IsUnique();
            entity.Property(p => p.Precio).IsRequired().HasPrecision(18, 2);
            entity.Property(p => p.Stock).IsRequired();
            
            entity.Property(e => e.Version)
                .HasColumnName("xmin")
                .HasColumnType("xid")
                .ValueGeneratedOnAddOrUpdate()
                .IsConcurrencyToken();

            entity.Property(f => f.ProveedorId)
                .HasConversion(
                    id => id.ToString(),
                    valor => ObjectId.Parse(valor)
                );
            entity.HasIndex(p => p.ProveedorId);

            entity.HasOne(e => e.Categoria)
                .WithMany()
                .HasForeignKey(p => p.CategoriaId);

            entity.Property(e => e.CreatedAt);
            entity.Property(e => e.UpdatedAt);
            entity.Property(e => e.IsDeleted);
            entity.HasQueryFilter(f => !f.IsDeleted);
        });

        modelBuilder.Entity<Categoria>(entity => {
            entity.Property(p => p.Id)
                .HasValueGenerator<YouTubeIdValueGenerator>()
                .ValueGeneratedOnAdd();
            entity.HasIndex(p => p.Nombre).IsUnique();
            entity.Property(p => p.Nombre).HasMaxLength(100).IsRequired();
            entity.Property(e => e.CreatedAt);
            entity.Property(e => e.UpdatedAt);
            entity.Property(e => e.IsDeleted);
            entity.HasQueryFilter(c => !c.IsDeleted);
        });

        modelBuilder.Entity<CarritoItem>(entity => {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Precio)
                .IsRequired()
                .HasPrecision(18, 2);

            entity.Property(e => e.Cantidad)
                .IsRequired();
            
            entity.HasOne(e => e.Usuario)
                .WithMany()
                .HasForeignKey(e => e.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasOne(e => e.Funko)
                .WithMany()
                .HasForeignKey(e => e.ProductoId)
                .OnDelete(DeleteBehavior.Restrict);

            // Concurrencia optimista en PostgreSQL usando la columna del sistema xmin
            entity.Property(e => e.Version)
                .HasColumnName("xmin")
                .HasColumnType("xid")
                .ValueGeneratedOnAddOrUpdate()
                .IsConcurrencyToken();

            entity.Property(e => e.CreatedAt);
            entity.Property(e => e.UpdatedAt);
            entity.Property(e => e.IsDeleted);
        });
    }
}