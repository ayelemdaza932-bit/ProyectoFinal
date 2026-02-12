using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProyectoFinal.Models
{
    [Table("Compra")]
    public class Compra
    {
        [Key]
        public int MovimientoId { get; set; }

        [Required]
        public int CuotasTotales { get; set; }
        [Required]
        public double TasaInteres { get; set; }
        [Required]
        public double PagoMensual { get; set; }
        [Required]
        public int CuotasPagadas { get; set; }

        [ForeignKey("MovimientoId")]
        public Movimiento Movimiento { get; set; }

        [NotMapped]
        public DateTime FechaVencimientoProximaCuota => Movimiento.Fecha.AddMonths(CuotasPagadas + 1);

        public Compra() { }

        public Compra(Movimiento movimiento, int cuotasTotales, double tasaInteres, double pagoMensual)
        {
            Movimiento = movimiento;
            MovimientoId = movimiento.MovimientoId;
            CuotasTotales = cuotasTotales;
            TasaInteres = tasaInteres;
            PagoMensual = pagoMensual;
            CuotasPagadas = 0;
        }
    }
}