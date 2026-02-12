using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProyectoFinal.Models;
using ProyectoFinal.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace ProyectoFinal.Pages
{
    public class RetirarModel : PageModel
    {
        private readonly BancoContext _context;

        public RetirarModel(BancoContext context)
        {
            _context = context;
        }

        [BindProperty]
        public InputModel Input { get; set; }
        public string ErrorMessage { get; set; }
        public List<Cuenta> CuentasDisponibles { get; set; }
        public ComprobanteModel Comprobante { get; set; }
        public double? PagoMensualCalculado { get; set; }
        public List<CuentaInfo> CuentasInfo { get; set; }

        public class ComprobanteModel
        {
            public string NumeroCuenta { get; set; } = string.Empty;
            public double MontoRetirado { get; set; }
            public double NuevoSaldo { get; set; }
            public DateTime FechaTransaccion { get; set; }
            public DateTime? ProximaFechaPago { get; set; }
            public double? PagoMensual { get; set; }
        }

        public class InputModel
        {
            [Required(ErrorMessage = "Debes seleccionar una cuenta.")]
            [Display(Name = "Selecciona la Cuenta")]
            public string NumeroCuenta { get; set; }

            [Required(ErrorMessage = "El monto es obligatorio.")]
            [Range(1, double.MaxValue, ErrorMessage = "El monto debe ser positivo.")]
            [Display(Name = "Monto a Retirar")]
            public double Monto { get; set; }

            [Display(Name = "Número de Cuotas")]
            [Range(1, 48, ErrorMessage = "El número de cuotas debe estar entre 1 y 48.")]
            public int? Cuotas { get; set; }
        }

        public class CuentaInfo
        {
            public string NumeroCuenta { get; set; }
            public string TipoCuenta { get; set; }
        }

        private async Task CargarCuentasDisponibles(string identificacionUsuario)
        {
            // Cargar cada tipo de cuenta por separado desde su DbSet
            var ahorros = await _context.CuentasAhorros
                .Where(c => c.IdentificacionUsuario == identificacionUsuario)
                .ToListAsync();

            var corrientes = await _context.CuentasCorriente
                .Where(c => c.IdentificacionUsuario == identificacionUsuario)
                .ToListAsync();

            var tarjetas = await _context.TarjetasCredito
                .Where(c => c.IdentificacionUsuario == identificacionUsuario)
                .ToListAsync();

            // Combinarlas en la lista
            CuentasDisponibles = ahorros.Cast<Cuenta>()
                .Concat(corrientes.Cast<Cuenta>())
                .Concat(tarjetas.Cast<Cuenta>())
                .ToList();
        }

        public async Task<IActionResult> OnGet()
        {
            var nombreUsuario = HttpContext.Session.GetString("UsuarioLogueado");
            if (string.IsNullOrEmpty(nombreUsuario)) return RedirectToPage("/Privacy");

            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.NombreUsuario == nombreUsuario);
            if (usuario == null) return RedirectToPage("/Privacy");

            // Usar el método privado para cargar las cuentas correctamente
            await CargarCuentasDisponibles(usuario.Identificacion);

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var nombreUsuario = HttpContext.Session.GetString("UsuarioLogueado");
            if (string.IsNullOrEmpty(nombreUsuario)) return RedirectToPage("/Privacy");

            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.NombreUsuario == nombreUsuario);
            if (usuario == null) return RedirectToPage("/Privacy");

         
            // Recargar las cuentas de la misma forma que en OnGet
            await CargarCuentasDisponibles(usuario.Identificacion);

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var cuentaSeleccionada = CuentasDisponibles.FirstOrDefault(c => c.NumeroCuenta == Input.NumeroCuenta);
            if (cuentaSeleccionada == null)
            {
                ErrorMessage = "La cuenta seleccionada no es válida.";
                return Page();
            }

            bool exito = false;
            double? pagoMensual = null;
            DateTime? proximaFechaPago = null;

            if (cuentaSeleccionada.TipoCuenta == "TarjetaCredito")
            {
                if (!Input.Cuotas.HasValue)
                {
                    ErrorMessage = "Por favor, selecciona el número de cuotas para el avance.";
                    return Page();
                }

                double tasaInteres = 0;
                if (Input.Cuotas.Value <= 2)
                    tasaInteres = 0;
                else if (Input.Cuotas.Value <= 6)
                    tasaInteres = 0.019;
                else
                    tasaInteres = 0.023;

                int cuotas = Input.Cuotas.Value;
                double monto = Input.Monto;

                // Fórmula de interés simple (Valor Futuro = P * (1 + i*n)) / n
                pagoMensual = (tasaInteres == 0)
                    ? monto / cuotas
                    : (monto * (1 + tasaInteres * cuotas)) / cuotas;

                var tarjeta = cuentaSeleccionada as TarjetaCredito;

                // Validar cupo disponible 
                if (monto > tarjeta.Saldo)
                {
                    ErrorMessage = $"No tiene cupo suficiente para este retiro. Cupo disponible: {tarjeta.Saldo.ToString("C")}";
                    return Page();
                }

                // Actualizar saldo (el cupo disponible baja)
                tarjeta.Saldo -= monto;
                proximaFechaPago = DateTime.Now.AddMonths(1);

                var compra = new Compra
                {
                    Movimiento = new Movimiento
                    {
                        Fecha = DateTime.Now,
                        Descripcion = $"Avance en {cuotas} cuotas",
                        Monto = monto,
                        NumeroCuenta = tarjeta.NumeroCuenta,
                        Tipo = "Avance"
                    },
                    CuotasTotales = cuotas,
                    TasaInteres = tasaInteres,
                    PagoMensual = pagoMensual.Value,
                    CuotasPagadas = 0
                };

                _context.Movimientos.Add(compra.Movimiento);
                _context.Compras.Add(compra);

                // se guarda al final si 'exito' es true.

                exito = true;
            }
            else
            {
                // Retiro normal (Ahorros o Corriente)
                exito = cuentaSeleccionada.Retirar(_context, Input.Monto, "Retiro");
            }

            if (exito)
            {
                // Guardar todos los cambios (sea retiro o avance) en la BD
                await _context.SaveChangesAsync();

                Comprobante = new ComprobanteModel
                {
                    NumeroCuenta = cuentaSeleccionada.NumeroCuenta,
                    MontoRetirado = Input.Monto,
                    NuevoSaldo = cuentaSeleccionada.Saldo,
                    FechaTransaccion = DateTime.Now,
                    ProximaFechaPago = proximaFechaPago,
                    PagoMensual = pagoMensual
                };
                PagoMensualCalculado = pagoMensual;
            }
            else
            {
                ErrorMessage = "No se pudo realizar la operación. Saldo o cupo insuficiente.";
            }

            return Page();
        }
    }
}