using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProyectoFinal.Data;
using ProyectoFinal.Models;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Linq; 

namespace ProyectoFinal.Pages
{
    public class PagarTarjetaModel : PageModel
    {
        private readonly BancoContext _context;

        public PagarTarjetaModel(BancoContext context)
        {
            _context = context;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new InputModel();
        public string ErrorMessage { get; set; }
        public List<Cuenta> cuentasOrigen { get; set; }
        public List<Cuenta> tarjetasDestino { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Debes seleccionar una cuenta de origen.")]
            public string CuentaOrigen { get; set; }
        }

        public IActionResult OnGet()
        {
            var nombreUsuario = HttpContext.Session.GetString("UsuarioLogueado");
            if (string.IsNullOrEmpty(nombreUsuario)) return RedirectToPage("/Privacy");

            var usuario = _context.Usuarios
                .FirstOrDefault(u => u.NombreUsuario == nombreUsuario);

            if (usuario == null) return RedirectToPage("/Privacy");

            // 1. Obtener Cuentas de Ahorros
            var ahorros = _context.CuentasAhorros
                .Where(c => c.IdentificacionUsuario == usuario.Identificacion)
                .ToList();
            // 2. Obtener Cuentas Corrientes
            var corrientes = _context.CuentasCorriente
                .Where(c => c.IdentificacionUsuario == usuario.Identificacion)
                .ToList();
            // 3. Combinarlas en la lista de origen
            cuentasOrigen = ahorros.Cast<Cuenta>().Concat(corrientes.Cast<Cuenta>()).ToList();

            // 4. Obtener Tarjetas de Crédito consultando su DbSet específico
            tarjetasDestino = _context.TarjetasCredito
                .Include(t => t.Movimientos)
                    .ThenInclude(m => m.Compra)
                .Where(t => t.IdentificacionUsuario == usuario.Identificacion)
                .ToList<Cuenta>(); // Convertir a List<Cuenta>

            return Page();
        }

        public IActionResult OnPost(string accion, string compraId, string tarjetaNumero)
        {
            var nombreUsuario = HttpContext.Session.GetString("UsuarioLogueado");
            if (string.IsNullOrEmpty(nombreUsuario)) return RedirectToPage("/Privacy");

            var usuario = _context.Usuarios
                .FirstOrDefault(u => u.NombreUsuario == nombreUsuario);

            if (usuario == null) return RedirectToPage("/Privacy");

            // recargar los datos de la misma manera que en OnGet
            var ahorros = _context.CuentasAhorros
                .Where(c => c.IdentificacionUsuario == usuario.Identificacion)
                .ToList();
            var corrientes = _context.CuentasCorriente
                .Where(c => c.IdentificacionUsuario == usuario.Identificacion)
                .ToList();
            cuentasOrigen = ahorros.Cast<Cuenta>().Concat(corrientes.Cast<Cuenta>()).ToList();

            tarjetasDestino = _context.TarjetasCredito
                .Include(t => t.Movimientos)
                    .ThenInclude(m => m.Compra)
                .Where(t => t.IdentificacionUsuario == usuario.Identificacion)
                .ToList<Cuenta>();

            if (!ModelState.IsValid) return Page();

            
            var cuentaOrigen = cuentasOrigen.FirstOrDefault(c => c.NumeroCuenta == Input.CuentaOrigen);
            var tarjetaDestino = tarjetasDestino
                .OfType<TarjetaCredito>()
                .FirstOrDefault(t => t.NumeroCuenta == tarjetaNumero);

            if (cuentaOrigen == null || tarjetaDestino == null)
            {
                ErrorMessage = "Por favor, selecciona una cuenta de origen y una tarjeta válidas.";
                return Page();
            }

            double montoAPagar = 0;
            Compra compraAPagar = null;

            if (accion == "pagarCuota" && !string.IsNullOrEmpty(compraId))
            {
                var movimientoDeCompra = tarjetaDestino.Movimientos
                    .FirstOrDefault(m => m.Compra != null && m.Compra.MovimientoId.ToString() == compraId);

                if (movimientoDeCompra != null)
                {
                    compraAPagar = movimientoDeCompra.Compra;
                    montoAPagar = compraAPagar.PagoMensual;
                }
            }
            else if (accion == "pagarTotal")
            {
                montoAPagar = tarjetaDestino.CupoMaximo - tarjetaDestino.Saldo;
            }

            if (montoAPagar <= 0)
            {
                ErrorMessage = "No hay deuda para pagar o la compra seleccionada no es válida.";
                return Page();
            }

            if (cuentaOrigen.Saldo < montoAPagar)
            {
                ErrorMessage = "No se pudo realizar el pago. Saldo insuficiente en la cuenta de origen.";
                return Page();
            }

            // EF Core rastrea los cambios en Saldo
            cuentaOrigen.Saldo -= montoAPagar;
            tarjetaDestino.Saldo += montoAPagar;

            var movimientoOrigen = new Movimiento
            {
                Fecha = DateTime.Now,
                Descripcion = $"Pago tarjeta {tarjetaDestino.NumeroCuenta}",
                Monto = -montoAPagar,
                NumeroCuenta = cuentaOrigen.NumeroCuenta,
                Tipo = "PagoTarjeta"
            };
            var movimientoDestino = new Movimiento
            {
                Fecha = DateTime.Now,
                Descripcion = $"Pago recibido desde {cuentaOrigen.NumeroCuenta}",
                Monto = montoAPagar,
                NumeroCuenta = tarjetaDestino.NumeroCuenta,
                Tipo = "PagoTarjeta"
            };

            // Agregar los nuevos movimientos
            _context.Movimientos.Add(movimientoOrigen);
            _context.Movimientos.Add(movimientoDestino);

            if (compraAPagar != null)
            {
                
                compraAPagar.CuotasPagadas++;
            }

            // Guardar todos los cambios rastreados (Saldos, CuotasPagadas) 
            // y los nuevos (Movimientos)
            _context.SaveChanges();

            TempData["SuccessMessage"] = "¡Pago realizado con éxito!";
            return RedirectToPage();
        }
    }
}