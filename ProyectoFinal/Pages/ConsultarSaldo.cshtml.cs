using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProyectoFinal.Models;
using ProyectoFinal.Data;
using Microsoft.EntityFrameworkCore;

namespace ProyectoFinal.Pages
{
    public class ConsultarSaldoModel : PageModel
    {
        private readonly BancoContext _context;

        public ConsultarSaldoModel(BancoContext context)
        {
            _context = context;
        }

        public Usuario UsuarioLogueado { get; set; }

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

            return Page();
        }
    }
}
