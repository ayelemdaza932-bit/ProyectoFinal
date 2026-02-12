using Microsoft.EntityFrameworkCore;
using ProyectoFinal.Models;

namespace ProyectoFinal.Data
{
    public class BancoContext : DbContext
    {
        public BancoContext(DbContextOptions<BancoContext> options) : base(options) { }

        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<CuentaAhorros> CuentasAhorros { get; set; }
        public DbSet<CuentaCorriente> CuentasCorriente { get; set; }
        public DbSet<TarjetaCredito> TarjetasCredito { get; set; }
        public DbSet<Movimiento> Movimientos { get; set; }
        public DbSet<Compra> Compras { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configuración de herencia TPH para Cuenta
            modelBuilder.Entity<CuentaAhorros>().HasBaseType<Cuenta>();
            modelBuilder.Entity<CuentaCorriente>().HasBaseType<Cuenta>();
            modelBuilder.Entity<TarjetaCredito>().HasBaseType<Cuenta>();
        }
    }
}
