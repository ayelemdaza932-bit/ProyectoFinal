using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProyectoFinal.Data;
using ProyectoFinal.Models;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ProyectoFinal.Pages
{
    public class CrearCuentaModel : PageModel
    {
        private readonly BancoContext _context;
        private readonly Sistema _sistema;

        public CrearCuentaModel(BancoContext context)
        {
            _context = context;
            _sistema = new Sistema(context);
        }

        [BindProperty]
        public InputModel Input { get; set; }
        public Usuario UsuarioLogueado { get; set; }
        public string ErrorMessage { get; set; }
        public Cuenta CuentaCreadaExitosamente { get; private set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Debes seleccionar un tipo de cuenta.")]
            [Display(Name = "Tipo de Cuenta")]
            public string TipoCuenta { get; set; }

            [Display(Name = "Cupo Máximo (para Tarjeta de Crédito)")]
            [Range(1000, 10000000, ErrorMessage = "El cupo máximo debe estar entre 1,000 y 10,000,000")]
            public double? CupoMaximo { get; set; }
        }

        private IActionResult CargarDatos()
        {
            var nombreUsuario = HttpContext.Session.GetString("UsuarioLogueado");
            if (string.IsNullOrEmpty(nombreUsuario))
            {
                return RedirectToPage("/Privacy");
            }

            UsuarioLogueado = _context.Usuarios
                .Include(u => u.Cuentas)
                .AsNoTracking()
                .FirstOrDefault(u => u.NombreUsuario == nombreUsuario);

            if (UsuarioLogueado == null)
            {
                HttpContext.Session.Clear();
                return RedirectToPage("/Privacy");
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

            try
            {
                // USAR DIRECTAMENTE EL SISTEMA PARA CREAR LA CUENTA
                // El sistema ya tiene la lógica de generación de números y validación de duplicados
                Cuenta nuevaCuenta = null;

                if (Input.TipoCuenta.ToLower() == "tarjeta")
                {
                    if (Input.CupoMaximo == null || Input.CupoMaximo <= 0)
                    {
                        ModelState.AddModelError("Input.CupoMaximo", "Debes especificar un cupo máximo positivo para la tarjeta de crédito.");
                        return Page();
                    }
                    nuevaCuenta = _sistema.CrearCuentaParaUsuario(UsuarioLogueado.Identificacion, Input.TipoCuenta, Input.CupoMaximo.Value);
                }
                else
                {
                    nuevaCuenta = _sistema.CrearCuentaParaUsuario(UsuarioLogueado.Identificacion, Input.TipoCuenta);
                }

                if (nuevaCuenta == null)
                {
                    ErrorMessage = $"No se pudo crear la cuenta. Es posible que ya tengas una cuenta de {Input.TipoCuenta.ToLower()}.";
                    return Page();
                }

                CuentaCreadaExitosamente = nuevaCuenta;
                ErrorMessage = null;

                return Page();
            }
            catch (Exception ex)
            {
                ErrorMessage = "Ocurrió un error inesperado al crear la cuenta.";
                Console.WriteLine($"Error: {ex.Message}");
                return Page();
            }
        }

        public List<Cuenta> ObtenerCuentasUsuario()
        {
            if (UsuarioLogueado == null) return new List<Cuenta>();

            var cuentasAhorros = _context.CuentasAhorros
                .AsNoTracking()
                .Where(c => c.IdentificacionUsuario == UsuarioLogueado.Identificacion)
                .Cast<Cuenta>();

            var cuentasCorriente = _context.CuentasCorriente
                .AsNoTracking()
                .Where(c => c.IdentificacionUsuario == UsuarioLogueado.Identificacion)
                .Cast<Cuenta>();

            var tarjetasCredito = _context.TarjetasCredito
                .AsNoTracking()
                .Where(c => c.IdentificacionUsuario == UsuarioLogueado.Identificacion)
                .Cast<Cuenta>();

            return cuentasAhorros
                .Concat(cuentasCorriente)
                .Concat(tarjetasCredito)
                .ToList();
        }

        public bool TieneCuentaTipo(string tipoCuenta)
        {
            if (UsuarioLogueado == null) return false;

            string tipoEnBD = tipoCuenta.ToLower() switch
            {
                "ahorros" => "Ahorros",
                "corriente" => "Corriente",
                "tarjeta" => "TarjetaCredito",
                _ => tipoCuenta
            };

            switch (tipoEnBD)
            {
                case "Ahorros":
                    return _context.CuentasAhorros
                        .AsNoTracking()
                        .Any(c => c.IdentificacionUsuario == UsuarioLogueado.Identificacion);
                case "Corriente":
                    return _context.CuentasCorriente
                        .AsNoTracking()
                        .Any(c => c.IdentificacionUsuario == UsuarioLogueado.Identificacion);
                case "TarjetaCredito":
                    return _context.TarjetasCredito
                        .AsNoTracking()
                        .Any(c => c.IdentificacionUsuario == UsuarioLogueado.Identificacion);
                default:
                    return false;
            }
        }
    }
}