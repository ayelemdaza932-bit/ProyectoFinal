using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProyectoFinal.Data;
using ProyectoFinal.Models;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ProyectoFinal.Pages
{
    public class TransferirModel : PageModel
    {
        private readonly BancoContext _context;

        public TransferirModel(BancoContext context)
        {
            _context = context;
        }

        [BindProperty]
        public InputModel Input { get; set; }
        public Usuario UsuarioLogueado { get; set; }
        public string ErrorMessage { get; set; }
        public Comprobante TransaccionExitosa { get; set; }

        public class Comprobante
        {
            public string NumeroCuentaOrigen { get; set; }
            public string NumeroCuentaDestino { get; set; }
            public double MontoTransferido { get; set; }
            public double NuevoSaldoOrigen { get; set; }
            public DateTime FechaTransaccion { get; set; }
        }

        public class InputModel
        {
            [Required(ErrorMessage = "Debes seleccionar tu cuenta de origen.")]
            [Display(Name = "Desde mi Cuenta")]
            public string NumeroCuentaOrigen { get; set; }

            [Required(ErrorMessage = "Debes ingresar la cuenta de destino.")]
            [Display(Name = "Hacia la Cuenta")]
            public string NumeroCuentaDestino { get; set; }

            [Required(ErrorMessage = "El monto es obligatorio.")]
            [Range(1, double.MaxValue, ErrorMessage = "El monto debe ser positivo.")]
            [Display(Name = "Monto a Transferir")]
            public double Monto { get; set; }
        }

        public List<Cuenta> CuentasOrigenDisponibles { get; set; }
        public List<Cuenta> CuentasDestinoDisponibles { get; set; }

        private IActionResult CargarDatos()
        {
            var nombreUsuario = HttpContext.Session.GetString("UsuarioLogueado");
            if (string.IsNullOrEmpty(nombreUsuario))
            {
                return RedirectToPage("/Privacy");
            }
            UsuarioLogueado = _context.Usuarios
                .Include(u => u.Cuentas)
                .FirstOrDefault(u => u.NombreUsuario == nombreUsuario);
            if (UsuarioLogueado == null)
            {
                HttpContext.Session.Clear();
                return RedirectToPage("/Privacy");
            }

            //Filtrar explícitamente excluyendo tarjetas de crédito
            CuentasOrigenDisponibles = UsuarioLogueado.Cuentas
                .Where(c => c.TipoCuenta != "TarjetaCredito") //EXCLUIR TARJETAS DE CRÉDITO
                .Where(c => c.TipoCuenta == "Ahorros" || c.TipoCuenta == "Corriente") //SOLO INCLUIR AHORROS Y CORRIENTE
                .ToList();
            Console.WriteLine("Cuentas de origen disponibles:");
            foreach (var cuenta in CuentasOrigenDisponibles)
            {
                Console.WriteLine($"- {cuenta.NumeroCuenta} - {cuenta.TipoCuenta}");
            }

            return Page();
        }

        public IActionResult OnGet()
        {
            return CargarDatos();
        }

        public IActionResult OnPost()
        {
            var result = CargarDatos();
            if (result is RedirectToPageResult) return result;

            if (!ModelState.IsValid)
            {
                return Page();
            }

            if (Input.NumeroCuentaOrigen == Input.NumeroCuentaDestino)
            {
                ErrorMessage = "No puedes transferir dinero a la misma cuenta.";
                return Page();
            }

            // Buscar cuenta de origen (solo ahorros y corriente)
            Cuenta cuentaOrigen = _context.CuentasAhorros
                .FirstOrDefault(c => c.NumeroCuenta == Input.NumeroCuentaOrigen && c.IdentificacionUsuario == UsuarioLogueado.Identificacion);

            if (cuentaOrigen == null)
            {
                cuentaOrigen = _context.CuentasCorriente
                    .FirstOrDefault(c => c.NumeroCuenta == Input.NumeroCuentaOrigen && c.IdentificacionUsuario == UsuarioLogueado.Identificacion);
            }

            // Buscar cuenta de destino (solo ahorros y corriente)
            Cuenta cuentaDestino = _context.CuentasAhorros
                .FirstOrDefault(c => c.NumeroCuenta == Input.NumeroCuentaDestino);

            if (cuentaDestino == null)
            {
                cuentaDestino = _context.CuentasCorriente
                    .FirstOrDefault(c => c.NumeroCuenta == Input.NumeroCuentaDestino);
            }

            // Validar que ninguna cuenta sea nula o de tarjeta de crédito
            if (cuentaOrigen == null)
            {
                ErrorMessage = "La cuenta de origen no existe o no pertenece al usuario, o es una tarjeta de crédito.";
                return Page();
            }
            if (cuentaDestino == null)
            {
                ErrorMessage = "La cuenta de destino no existe, o es una tarjeta de crédito.";
                return Page();
            }

            // Validar saldo suficiente
            if (cuentaOrigen.Saldo < Input.Monto)
            {
                ErrorMessage = "No tienes saldo suficiente para realizar la transferencia.";
                return Page();
            }

            // Crear movimientos
            var movimientoOrigen = new Movimiento
            {
                Fecha = DateTime.Now,
                Descripcion = $"Transferencia a cuenta {Input.NumeroCuentaDestino}",
                Monto = -Input.Monto,
                NumeroCuenta = cuentaOrigen.NumeroCuenta,
                Tipo = "Transferencia"
            };

            var movimientoDestino = new Movimiento
            {
                Fecha = DateTime.Now,
                Descripcion = $"Transferencia de cuenta {Input.NumeroCuentaOrigen}",
                Monto = Input.Monto,
                NumeroCuenta = cuentaDestino.NumeroCuenta,
                Tipo = "Transferencia"
            };

            _context.Movimientos.Add(movimientoOrigen);
            _context.Movimientos.Add(movimientoDestino);

            cuentaOrigen.Saldo -= Input.Monto;
            cuentaDestino.Saldo += Input.Monto;

            _context.SaveChanges();

            TransaccionExitosa = new Comprobante
            {
                NumeroCuentaOrigen = Input.NumeroCuentaOrigen,
                NumeroCuentaDestino = Input.NumeroCuentaDestino,
                MontoTransferido = Input.Monto,
                NuevoSaldoOrigen = cuentaOrigen.Saldo,
                FechaTransaccion = DateTime.Now
            };

            return Page();
        }

        public IActionResult OnPostTransferir(string numeroCuentaOrigen, string numeroCuentaDestino, double monto)
        {
            
            var result = CargarDatos();
            if (result is RedirectToPageResult) return result;

            // Buscar cuenta origen (solo ahorros y corriente)
            Cuenta cuentaOrigen = _context.CuentasAhorros
                .FirstOrDefault(c => c.NumeroCuenta == numeroCuentaOrigen);

            if (cuentaOrigen == null)
            {
                cuentaOrigen = _context.CuentasCorriente
                    .FirstOrDefault(c => c.NumeroCuenta == numeroCuentaOrigen);
            }

            // Buscar cuenta destino (solo ahorros y corriente)
            Cuenta cuentaDestino = _context.CuentasAhorros
                .FirstOrDefault(c => c.NumeroCuenta == numeroCuentaDestino);

            if (cuentaDestino == null)
            {
                cuentaDestino = _context.CuentasCorriente
                    .FirstOrDefault(c => c.NumeroCuenta == numeroCuentaDestino);
            }

            // Validaciones
            if (cuentaOrigen == null)
            {
                ModelState.AddModelError("", "No existe la cuenta origen o no es válida para transferencias.");
                return Page();
            }
            if (cuentaDestino == null)
            {
                ModelState.AddModelError("", "No existe la cuenta destino o no es válida para transferencias.");
                return Page();
            }
            if (cuentaOrigen.Saldo < monto || monto <= 0)
            {
                ModelState.AddModelError("", "Saldo insuficiente o monto inválido.");
                return Page();
            }

            //Crear movimientos
            var movimientoOrigen = new Movimiento
            {
                Fecha = DateTime.Now,
                Descripcion = $"Transferencia a {numeroCuentaDestino}",
                Monto = -monto,
                NumeroCuenta = cuentaOrigen.NumeroCuenta,
                Tipo = "Transferencia"
            };

            var movimientoDestino = new Movimiento
            {
                Fecha = DateTime.Now,
                Descripcion = $"Transferencia de {numeroCuentaOrigen}",
                Monto = monto,
                NumeroCuenta = cuentaDestino.NumeroCuenta,
                Tipo = "Transferencia"
            };

            _context.Movimientos.Add(movimientoOrigen);
            _context.Movimientos.Add(movimientoDestino);

            // Realizar transferencia
            cuentaOrigen.Saldo -= monto;
            cuentaDestino.Saldo += monto;

            _context.SaveChanges();

            ViewData["Mensaje"] = "Transferencia realizada exitosamente.";
            return Page();
        }
    }
}