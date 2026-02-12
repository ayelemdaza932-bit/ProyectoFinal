using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ProyectoFinal.Data;
using Microsoft.EntityFrameworkCore;
using System;

namespace ProyectoFinal.Models
{
    public abstract class Cuenta
    {
        [Key]
        public string NumeroCuenta { get; set; }
        public string TipoCuenta { get; set; }
        public double Saldo { get; set; }
        [Required]
        public string IdentificacionUsuario { get; set; }
        [ForeignKey("IdentificacionUsuario")]
        public Usuario Propietario { get; set; }
        public List<Movimiento> Movimientos { get; set; } = new List<Movimiento>();

        public void AgregarMovimiento(BancoContext context, string descripcion, double monto)
        {
            var movimiento = new Movimiento
            {
                Fecha = DateTime.Now,
                Descripcion = descripcion,
                Monto = monto,
                NumeroCuenta = this.NumeroCuenta,
                Tipo = "Transacción"
            };
            context.Movimientos.Add(movimiento);
            Movimientos.Add(movimiento);
        }

        // LÓGICA BASE (PARA AHORROS Y TARJETA) 
        public virtual bool Retirar(BancoContext context, double monto, string descripcion = "Retiro")
        {
            if (monto <= 0 || monto > this.Saldo)
            {
                return false;
            }
            this.Saldo -= monto;
            AgregarMovimiento(context, descripcion, -monto);
            return true;
        }

        public void Depositar(BancoContext context, double monto, string descripcion = "Depósito")
        {
            Saldo += monto;
            AgregarMovimiento(context, descripcion, monto);
        }

        public static string GenerarNumeroCuenta(string identificacionUsuario, string tipoCuenta)
        {
            string baseId = identificacionUsuario.Length >= 8
                ? identificacionUsuario.Substring(0, 8)
                : identificacionUsuario.PadLeft(8, '0');

            char sufijo = tipoCuenta.ToLower() switch
            {
                "corriente" => 'c',
                "ahorros" => 'a',
                "tarjetacredito" => 't',
                _ => 'x'
            };

            return $"{baseId}-{sufijo}";
        }
    }

    [Table("CuentaAhorros")]
    public class CuentaAhorros : Cuenta
    {
        public double TasaIntereses { get; set; } = 0.015;
        public DateTime UltimaAplicacionIntereses { get; set; } = DateTime.Now;
        public double CalcularIntereses() => Saldo * TasaIntereses;
        // Usa la lógica base (estricta)
    }

    [Table("CuentaCorriente")]
    public class CuentaCorriente : Cuenta
    {
        
        public double SobregiroPermitido { get; set; } = 0.20;

        // --- Evitar que se retire más del porcentaje de sobregiro ---
        public override bool Retirar(BancoContext context, double monto, string descripcion = "Retiro")
        {
            if (monto <= 0) return false;

            
            double cupoExtra = (Saldo > 0 ? Saldo : 0) * 0.20;

            double saldoDisponible = Saldo + cupoExtra;

            
            if (monto > saldoDisponible)
            {
                return false;
            }

            Saldo -= monto;
            AgregarMovimiento(context, descripcion, -monto);
            return true;
        }
        // --- FIN  ---
    }

    [Table("TarjetaCredito")]
    public class TarjetaCredito : Cuenta
    {
        public double CupoMaximo { get; set; }
        public int? DiaDePago { get; set; } = null;
        // Usa la lógica base
    }
}