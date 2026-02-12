using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ProyectoFinal.Data;
using ProyectoFinal.Models;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;

namespace ProyectoFinal.Pages
{
    public class PerfilModel : PageModel
    {
        private readonly BancoContext _context;

        public PerfilModel(BancoContext context)
        {
            _context = context;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new InputModel();

        public Usuario UsuarioActual { get; set; }
        public string Mensaje { get; set; }
        public string TipoMensaje { get; set; }

        public List<string> AvataresDisponibles { get; set; } = new List<string>
        {
            "avatar1.png",
            "avatar2.png",
            "avatar3.png",
            "avatar4.png",
            "avatar5.png"
        };

        public class InputModel
        {
            [Required]
            public string Identificacion { get; set; }

            [Required]
            public string NombreCompleto { get; set; }

            [Required]
            public string NombreUsuario { get; set; }

            public string Celular { get; set; }

            // Permitir que el avatar sea opcional
            public string? AvatarSeleccionado { get; set; }

            [Display(Name = "Contraseña actual")]
            [MinLength(4, ErrorMessage = "La contraseña debe tener al menos 4 caracteres")]
            public string ClaveActual { get; set; }

            [Display(Name = "Nueva contraseña")]
            [MinLength(4, ErrorMessage = "La nueva contraseña debe tener al menos 4 caracteres")]
            public string NuevaClave { get; set; }
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var nombreUsuario = HttpContext.Session.GetString("UsuarioLogueado");
            if (string.IsNullOrEmpty(nombreUsuario))
                return RedirectToPage("/Privacy");

            UsuarioActual = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.NombreUsuario == nombreUsuario);

            if (UsuarioActual == null)
                return RedirectToPage("/Privacy");

            Input.Identificacion = UsuarioActual.Identificacion;
            Input.NombreCompleto = UsuarioActual.NombreCompleto;
            Input.NombreUsuario = UsuarioActual.NombreUsuario;
            Input.Celular = UsuarioActual.Celular;
            Input.AvatarSeleccionado = UsuarioActual.Avatar;

            ViewData["AvatarUsuario"] = UsuarioActual.Avatar;

            
            if (TempData.ContainsKey("Mensaje"))
            {
                Mensaje = TempData["Mensaje"].ToString();
                TipoMensaje = TempData["TipoMensaje"]?.ToString() ?? "success";
            }
            

            return Page();
        }

        // Handler para datos personales
        public async Task<IActionResult> OnPostDatosAsync()
        {
            var nombreUsuario = HttpContext.Session.GetString("UsuarioLogueado");
            if (string.IsNullOrEmpty(nombreUsuario))
                return RedirectToPage("/Privacy");

            UsuarioActual = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.NombreUsuario == nombreUsuario);

            if (UsuarioActual == null)
                return RedirectToPage("/Privacy");

            ModelState.Remove("Input.ClaveActual");
            ModelState.Remove("Input.NuevaClave");

            if (!ModelState.IsValid)
            {
                Mensaje = "Por favor, corrige los errores en el formulario.";
                TipoMensaje = "error";
                return Page();
            }

            UsuarioActual.NombreCompleto = Input.NombreCompleto;
            UsuarioActual.NombreUsuario = Input.NombreUsuario;
            UsuarioActual.Celular = Input.Celular;

            //  Solo actualizar avatar si se seleccionó uno
            if (!string.IsNullOrEmpty(Input.AvatarSeleccionado))
            {
                UsuarioActual.Avatar = Input.AvatarSeleccionado;
            }

            await _context.SaveChangesAsync();

            if (nombreUsuario != Input.NombreUsuario)
            {
                HttpContext.Session.SetString("UsuarioLogueado", Input.NombreUsuario);
            }

            ViewData["AvatarUsuario"] = UsuarioActual.Avatar;

            // Usar TempData para que el mensaje de éxito sobreviva al redirect
            TempData["Mensaje"] = "Datos personales actualizados correctamente.";
            TempData["TipoMensaje"] = "success";
            return RedirectToPage();
        }

        // Handler para cambio de contraseña
        public async Task<IActionResult> OnPostPasswordAsync()
        {
            var nombreUsuario = HttpContext.Session.GetString("UsuarioLogueado");
            if (string.IsNullOrEmpty(nombreUsuario))
                return RedirectToPage("/Privacy");

            UsuarioActual = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.NombreUsuario == nombreUsuario);

            if (UsuarioActual == null)
                return RedirectToPage("/Privacy");

            ModelState.Remove("Input.Identificacion");
            ModelState.Remove("Input.NombreCompleto");
            ModelState.Remove("Input.NombreUsuario");
            ModelState.Remove("Input.Celular");
            ModelState.Remove("Input.AvatarSeleccionado");

            if (string.IsNullOrWhiteSpace(Input.ClaveActual) || string.IsNullOrWhiteSpace(Input.NuevaClave))
            {
                Mensaje = "Debes ingresar la contraseña actual y la nueva contraseña.";
                TipoMensaje = "error";
                return Page();
            }

            if (UsuarioActual.Clave != Input.ClaveActual)
            {
                Mensaje = "La contraseña actual es incorrecta.";
                TipoMensaje = "error";
                return Page();
            }

            if (Input.NuevaClave.Length < 4)
            {
                Mensaje = "La nueva contraseña debe tener al menos 4 caracteres.";
                TipoMensaje = "error";
                return Page();
            }
            

            UsuarioActual.Clave = Input.NuevaClave;
            await _context.SaveChangesAsync();

            ViewData["AvatarUsuario"] = UsuarioActual.Avatar;

            
            TempData["Mensaje"] = "Contraseña actualizada correctamente.";
            TempData["TipoMensaje"] = "success";
            return RedirectToPage();
            
        }
    }
}