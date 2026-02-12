using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ProyectoFinal.Data;
using ProyectoFinal.Models;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace ProyectoFinal.Pages
{
    public class ConsignarModel : PageModel
    {
        private readonly BancoContext _context;

        public ConsignarModel(BancoContext context)
        {
            _context = context;
        }

        [BindProperty]
        public InputModel Input { get; set; }
        public string ErrorMessage { get; set; }
        public ComprobanteModel Comprobante { get; set; }
        public List<Cuenta> CuentasDisponibles { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Debes seleccionar una cuenta.")]
            [Display(Name = "Consignar en la cuenta")]
            public string NumeroCuenta { get; set; }

            [Required(ErrorMessage = "El monto es obligatorio.")]
            [Range(1, double.MaxValue, ErrorMessage = "El monto debe ser positivo.")]
            [Display(Name = "Monto a consignar")]
            public double Monto { get; set; }
        }

        public class ComprobanteModel
        {
            public string NumeroCuentaDestino { get; set; }
            public double MontoConsignado { get; set; }
            public double NuevoSaldo { get; set; }
            public System.DateTime Fecha { get; set; }
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var nombreUsuario = HttpContext.Session.GetString("UsuarioLogueado");
            if (string.IsNullOrEmpty(nombreUsuario)) return RedirectToPage("/Privacy");

            
            var usuario = await _context.Usuarios
                .Include(u => u.Cuentas)
                .FirstOrDefaultAsync(u => u.NombreUsuario == nombreUsuario);

            if (usuario == null) return RedirectToPage("/Privacy");

            // Filtrar las cuentas para excluir las Tarjetas de Crédito
            CuentasDisponibles = usuario.Cuentas
                .Where(c => c.TipoCuenta != "TarjetaCredito") // Excluir cuentas del tipo "TarjetaCredito"
                .ToList();

            if (!CuentasDisponibles.Any())
            {
                ErrorMessage = "No tienes cuentas disponibles para realizar una consignación.";
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var nombreUsuario = HttpContext.Session.GetString("UsuarioLogueado");
            if (string.IsNullOrEmpty(nombreUsuario)) return RedirectToPage("/Privacy");

            var usuario = await _context.Usuarios
                .Include(u => u.Cuentas)
                .FirstOrDefaultAsync(u => u.NombreUsuario == nombreUsuario);

            if (usuario == null) return RedirectToPage("/Privacy");

            
            CuentasDisponibles = usuario.Cuentas
                .Where(c => c.TipoCuenta != "TarjetaCredito") // Excluir cuentas del tipo "TarjetaCredito"
                .ToList();

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var cuentaSeleccionada = usuario.Cuentas.FirstOrDefault(c => c.NumeroCuenta == Input.NumeroCuenta);
            if (cuentaSeleccionada == null)
            {
                ErrorMessage = "La cuenta seleccionada no es válida para una consignación.";
                return Page();
            }

            if (cuentaSeleccionada.TipoCuenta == "TarjetaCredito")
            {
                ErrorMessage = "No se permiten consignaciones a tarjetas de crédito.";
                return Page();
            }

            //Crear el movimiento antes de actualizar el saldo
            var movimiento = new Movimiento
            {
                Fecha = System.DateTime.Now,
                Descripcion = "Consignación",
                Monto = Input.Monto,
                NumeroCuenta = cuentaSeleccionada.NumeroCuenta,
                Tipo = "Consignación"
            };

            // Agregar el movimiento al contexto
            _context.Movimientos.Add(movimiento);

            // Realizar la consignación
            cuentaSeleccionada.Saldo += Input.Monto;
            _context.Update(cuentaSeleccionada);

            // Guardar ambos cambios (movimiento y saldo)
            await _context.SaveChangesAsync();

            Comprobante = new ComprobanteModel
            {
                NumeroCuentaDestino = cuentaSeleccionada.NumeroCuenta,
                MontoConsignado = Input.Monto,
                NuevoSaldo = cuentaSeleccionada.Saldo,
                Fecha = System.DateTime.Now
            };

            return Page();
        }
    }
}