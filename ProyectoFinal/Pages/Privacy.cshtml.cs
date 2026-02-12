using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProyectoFinal.Models;
using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ProyectoFinal.Data;
using System.Linq;
using Microsoft.AspNetCore.Http;

namespace ProyectoFinal.Pages
{
    public class PrivacyModel : PageModel
    {
        public bool CuentaBloqueada { get; set; }
        public DateTime? TiempoDesbloqueo { get; set; }
        public string ErrorMessage { get; set; }

        public class InputModel
        {
            public string NombreUsuario { get; set; }
            public string Clave { get; set; }
        }

        [BindProperty]
        public InputModel Input { get; set; }

        private readonly BancoContext _context;

        public PrivacyModel(BancoContext context)
        {
            _context = context;
        }

        public void OnGet()
        {
        }

        
        private void AplicarInteresesSiCorresponde(Usuario usuario)
        {
            // Busca las cuentas de ahorro de este usuario.
            var cuentasAhorro = _context.CuentasAhorros
                .Where(c => c.IdentificacionUsuario == usuario.Identificacion)
                .ToList();

            bool huboCambios = false;

            foreach (var cuenta in cuentasAhorro)
            {
                DateTime ahora = DateTime.Now;
                DateTime ultima = cuenta.UltimaAplicacionIntereses;
                int mesesTranscurridos = ((ahora.Year - ultima.Year) * 12) + (ahora.Month - ultima.Month);

                if (mesesTranscurridos > 0)
                {
                    huboCambios = true;
                    for (int i = 0; i < mesesTranscurridos; i++)
                    {
                        double intereses = cuenta.CalcularIntereses();
                        cuenta.Saldo += intereses;
                        cuenta.AgregarMovimiento(_context, "Intereses ganados", intereses);
                    }
                    cuenta.UltimaAplicacionIntereses = new DateTime(ahora.Year, ahora.Month, 1);
                }
            }

            
        }
        


        public async Task<IActionResult> OnPostAsync()
        {
            if (Input == null || string.IsNullOrEmpty(Input.NombreUsuario) || string.IsNullOrEmpty(Input.Clave))
            {
                ErrorMessage = "Usuario y contraseña son requeridos";
                return Page();
            }

            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.NombreUsuario == Input.NombreUsuario);

            if (usuario == null)
            {
                ErrorMessage = "Usuario no encontrado";
                return Page();
            }

            if (usuario.Bloqueado && usuario.TiempoBloqueo.HasValue && usuario.TiempoBloqueo.Value > DateTime.Now)
            {
                CuentaBloqueada = true;
                TiempoDesbloqueo = usuario.TiempoBloqueo;
                ErrorMessage = "Su cuenta ha sido bloqueada durante 24 horas por su seguridad, intente de nuevo más tarde.";
                return Page();
            }

            if (usuario.Bloqueado && usuario.TiempoBloqueo.HasValue && usuario.TiempoBloqueo.Value <= DateTime.Now)
            {
                usuario.Bloqueado = false;
                usuario.TiempoBloqueo = null;
                usuario.IntentosFallidos = 0;
            }

            if (usuario.Clave != Input.Clave)
            {
                usuario.IntentosFallidos++;

                if (usuario.IntentosFallidos >= 3)
                {
                    usuario.Bloqueado = true;
                    usuario.TiempoBloqueo = DateTime.Now.AddHours(24);
                    CuentaBloqueada = true;
                    TiempoDesbloqueo = usuario.TiempoBloqueo;
                    ErrorMessage = "Su cuenta ha sido bloqueada durante 24 horas por su seguridad, intente de nuevo más tarde.";
                }
                else
                {
                    ErrorMessage = $"Contraseña incorrecta, le quedan {3 - usuario.IntentosFallidos} intentos";
                }

                await _context.SaveChangesAsync();
                return Page();
            }

            
            usuario.IntentosFallidos = 0;
            usuario.Bloqueado = false;
            usuario.TiempoBloqueo = null;

            // llmamada a la funcion para aplicar intereses
            AplicarInteresesSiCorresponde(usuario);

            // Guardamos TODOS los cambios (estado de bloqueo E intereses) 
            // en una sola llamada a la base de datos.
            await _context.SaveChangesAsync();
           

            // Establecer sesión
            HttpContext.Session.SetString("UsuarioLogueado", usuario.NombreUsuario);

            // Redirigir al dashboard
            return RedirectToPage("/Dashboard");
        }
    }
}