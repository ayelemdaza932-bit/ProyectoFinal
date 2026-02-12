using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProyectoFinal.Data; 
using ProyectoFinal.Models; 
using Microsoft.EntityFrameworkCore; 

namespace ProyectoFinal.Pages
{
    public class IndexModel : PageModel
    {
        private readonly ILogger<IndexModel> _logger;
        private readonly BancoContext _context; 
        public string AvatarUsuario { get; set; } 

        public IndexModel(ILogger<IndexModel> logger, BancoContext context)
        {
            _logger = logger;
            _context = context; 
        }

        public void OnGet()
        {
            var nombreUsuario = HttpContext.Session.GetString("UsuarioLogueado");
            if (!string.IsNullOrEmpty(nombreUsuario))
            {
                var usuario = _context.Usuarios
                    .FirstOrDefault(u => u.NombreUsuario == nombreUsuario);

                if (usuario != null)
                {
                    AvatarUsuario = usuario.Avatar;
                    ViewData["AvatarUsuario"] = usuario.Avatar;
                }
            }
        }
    }
}
