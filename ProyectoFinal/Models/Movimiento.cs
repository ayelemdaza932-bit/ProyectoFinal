using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProyectoFinal.Models
{
    public class Movimiento
    {
        [Key]
        public int MovimientoId { get; set; }

        public DateTime Fecha { get; set; }
        public string Descripcion { get; set; }
        public double Monto { get; set; }

        [Required]
        public string NumeroCuenta { get; set; }

        [ForeignKey("NumeroCuenta")]
        public Cuenta Cuenta { get; set; }

        public string Tipo { get; set; }

        public Movimiento() { }

        public Movimiento(DateTime fecha, string descripcion, double monto)
        {
            Fecha = fecha;
            Descripcion = descripcion;
            Monto = monto;
        }

        public virtual Compra Compra { get; set; }
    }
}