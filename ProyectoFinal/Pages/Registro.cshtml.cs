using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Threading.Tasks;
using ProyectoFinal.Data;
using ProyectoFinal.Models;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ProyectoFinal.Pages
{
    public class RegistroModel : PageModel
    {
        private readonly BancoContext _context;

        public RegistroModel(BancoContext context)
        {
            _context = context;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "La identificación es requerida")]
            public string Identificacion { get; set; }

            [Required(ErrorMessage = "El número de celular es requerido")]
            [StringLength(10, MinimumLength = 10, ErrorMessage = "El número de celular debe tener exactamente 10 dígitos")]
            [RegularExpression(@"^\d+$", ErrorMessage = "Solo se permiten números")]
            public string Celular { get; set; }

            [Required(ErrorMessage = "El nombre completo es requerido")]
            [StringLength(50, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 50 caracteres")]
            public string NombreCompleto { get; set; }

            [Required(ErrorMessage = "El nombre de usuario es requerido")]
            public string NombreUsuario { get; set; }

            [Required(ErrorMessage = "La clave es requerida")]
            [MinLength(4, ErrorMessage = "La clave debe tener al menos 4 caracteres")]
            public string Clave { get; set; }
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPost()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            try
            {
                // Verificar si el usuario ya existe
                var usuarioExistente = await _context.Usuarios
                    .AnyAsync(u => u.Identificacion == Input.Identificacion || u.NombreUsuario == Input.NombreUsuario);

                if (usuarioExistente)
                {
                    ModelState.AddModelError(string.Empty, "Ya existe un usuario con esta identificación o nombre de usuario");
                    return Page();
                }

                // Crear nuevo usuario
                var nuevoUsuario = new Usuario
                {
                    Identificacion = Input.Identificacion,
                    NombreCompleto = Input.NombreCompleto,
                    NombreUsuario = Input.NombreUsuario,
                    Clave = Input.Clave,
                    Celular = Input.Celular,
                    Saldo = 0, // Saldo inicial
                    Bloqueado = false,
                    IntentosFallidos = 0
                };

                // Guardar en la base de datos
                _context.Usuarios.Add(nuevoUsuario);
                await _context.SaveChangesAsync();

                TempData["RegistroExitoso"] = "Registro realizado con éxito, ahora puedes iniciar sesión";
                return RedirectToPage("/Privacy");
            }
            catch (System.Exception ex)
            {
                ModelState.AddModelError(string.Empty, $"Error al registrar usuario: {ex.Message}");
                return Page();
            }
        }
    }
}