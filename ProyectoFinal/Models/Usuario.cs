using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProyectoFinal.Models
{
    public class Usuario
    {
        [Key]
        public string Identificacion { get; set; }
        public string NombreCompleto { get; set; }
        public string NombreUsuario { get; set; }
        public string Celular { get; set; }
        public string Clave { get; set; }
        public int Saldo { get; set; }
        public bool Bloqueado { get; set; }
        public DateTime? TiempoBloqueo { get; set; }
        public int IntentosFallidos { get; set; }
        public string Avatar { get; set; } = "default.png";

        // Navegación
        public List<Cuenta> Cuentas { get; set; } = new List<Cuenta>();

        public Usuario() { }

        public Usuario(string identificacion, string nombreCompleto, string nombreUsuario, string celular, string clave, int saldo)
        {
            Identificacion = identificacion;
            NombreCompleto = nombreCompleto;
            NombreUsuario = nombreUsuario;
            Celular = celular;
            Clave = clave;
            Saldo = saldo;
            Bloqueado = false;
            IntentosFallidos = 0;
            TiempoBloqueo = null;
        }
    }
}