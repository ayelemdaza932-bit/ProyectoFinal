using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProyectoFinal.Models;
using ProyectoFinal.Data;
using Microsoft.AspNetCore.Http;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System;

namespace ProyectoFinal.Pages
{
    public class DashboardModel : PageModel
    {
        private readonly BancoContext _context;
        public string AvatarUsuario { get; set; }
        public Usuario UsuarioLogueado { get; set; }

        public List<InteresStatus> StatusIntereses { get; set; }

        public class InteresStatus
        {
            public string NumeroCuenta { get; set; }
            public bool AplicadoEsteMes { get; set; }
            public double MontoAplicado { get; set; }
            public string Mensaje { get; set; }
            public string Icono { get; set; }
            public string Color { get; set; }
        }


        public DashboardModel(BancoContext context)
        {
            _context = context;
        }

        public IActionResult OnGet()
        {
            var nombreUsuario = HttpContext.Session.GetString("UsuarioLogueado");

            if (string.IsNullOrEmpty(nombreUsuario))
            {
                return RedirectToPage("/Privacy");
            }

            UsuarioLogueado = _context.Usuarios.FirstOrDefault(u => u.NombreUsuario == nombreUsuario);

            if (UsuarioLogueado == null)
            {
                return RedirectToPage("/Privacy");
            }

            AvatarUsuario = UsuarioLogueado.Avatar;
            ViewData["AvatarUsuario"] = UsuarioLogueado.Avatar;


            var cuentasDeAhorros = _context.CuentasAhorros
                .Include(c => c.Movimientos)
                .Where(c => c.IdentificacionUsuario == UsuarioLogueado.Identificacion)
                .ToList();

            StatusIntereses = new List<InteresStatus>();
            var hoy = DateTime.Now;
            var primerDiaDelMes = new DateTime(hoy.Year, hoy.Month, 1);

            foreach (var cuenta in cuentasDeAhorros)
            {
                var status = new InteresStatus
                {
                    NumeroCuenta = cuenta.NumeroCuenta.Substring(cuenta.NumeroCuenta.Length - 4)
                };

                if (cuenta.UltimaAplicacionIntereses.Date == primerDiaDelMes.Date)
                {
                    status.AplicadoEsteMes = true;

                    var ultimoInteres = cuenta.Movimientos
                        .Where(m => m.Descripcion == "Intereses ganados" &&
                                    m.Fecha.Year == hoy.Year &&
                                    m.Fecha.Month == hoy.Month)
                        .OrderByDescending(m => m.Fecha)
                        .FirstOrDefault();

                    if (ultimoInteres != null && ultimoInteres.Monto > 0)
                    {
                        status.MontoAplicado = ultimoInteres.Monto;
                        status.Mensaje = $"¡Buenas noticias! Este mes recibiste **{status.MontoAplicado:C}** de intereses.";
                        status.Icono = "fas fa-star text-warning";
                        status.Color = "alert-success";
                    }
                    else
                    {
                        status.Mensaje = "Tus intereses de este mes (**0.00**) se aplicaron. ¡Sigue ahorrando para ganar más!";
                        status.Icono = "fas fa-check text-success";
                        status.Color = "alert-light";
                    }
                }
                else
                {
                    status.AplicadoEsteMes = false;

                    if (cuenta.UltimaAplicacionIntereses.Year == hoy.Year && cuenta.UltimaAplicacionIntereses.Month == hoy.Month)
                    {
                        double tasaPorcentaje = new CuentaAhorros().TasaIntereses * 100;

                        status.Mensaje = $"¡Bienvenida tu nueva cuenta! Tu primer interés (del **{tasaPorcentaje:F1}%** sobre tu saldo) se aplicará el próximo mes.";
                        status.Icono = "fas fa-seedling text-success";
                        status.Color = "alert-info";
                    }
                    else
                    {
                        status.Mensaje = "Tus intereses de este mes se aplicarán en tu próximo inicio de sesión. ¡Sigue ahorrando!";
                        status.Icono = "fas fa-hourglass-half text-info";
                        status.Color = "alert-info";
                    }
                }
                StatusIntereses.Add(status);
            }

            return Page();
        }

        public IActionResult OnPostLogout()
        {
            HttpContext.Session.Clear();
            return RedirectToPage("/Index");
        }
    }
}