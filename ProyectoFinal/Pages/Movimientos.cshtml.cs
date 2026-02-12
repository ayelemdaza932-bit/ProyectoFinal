using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProyectoFinal.Models;
using ProyectoFinal.Data;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;

namespace ProyectoFinal.Pages
{
    public class MovimientosModel : PageModel
    {
        private readonly BancoContext _context;

        public MovimientosModel(BancoContext context)
        {
            _context = context;
        }

        public Usuario UsuarioLogueado { get; set; }
        public List<Movimiento> Movimientos { get; set; } = new List<Movimiento>();

        public IActionResult OnGet()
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
                return RedirectToPage("/Privacy");
            }

            var numerosCuenta = UsuarioLogueado.Cuentas.Select(c => c.NumeroCuenta).ToList();

            Movimientos = _context.Movimientos
                .Where(m => numerosCuenta.Contains(m.NumeroCuenta))
                .OrderByDescending(m => m.Fecha)
                .ToList();

            return Page();
        }
    }
}