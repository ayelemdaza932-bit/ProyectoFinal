using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using ProyectoFinal.Data;

namespace ProyectoFinal.Models
{
    public class Sistema
    {
        private readonly BancoContext _context;
        public Usuario? UsuarioActivo { get; private set; }

        public Sistema(BancoContext context)
        {
            _context = context;
        }

        // Registro de usuario en la base de datos
        public bool RegistrarUsuario(string identificacion, string nombreCompleto, string nombreUsuario, string celular, string clave, int saldoInicial = 0)
        {
            if (_context.Usuarios.Any(u => u.Identificacion == identificacion || u.NombreUsuario == nombreUsuario))
                return false;

            var nuevoUsuario = new Usuario
            {
                Identificacion = identificacion,
                NombreCompleto = nombreCompleto,
                NombreUsuario = nombreUsuario,
                Celular = celular,
                Clave = clave,
                Saldo = saldoInicial,
                Bloqueado = false,
                TiempoBloqueo = null,
                IntentosFallidos = 0,
                Cuentas = new List<Cuenta>()
            };

            _context.Usuarios.Add(nuevoUsuario);
            _context.SaveChanges();
            return true;
        }

        // Inicio de sesión
        public Usuario? IniciarSesion(string nombreUsuario, string clave)
        {
            var usuario = _context.Usuarios
                .Include(u => u.Cuentas)
                .AsNoTracking()
                .FirstOrDefault(u => u.NombreUsuario == nombreUsuario);

            if (usuario == null)
                return null;

            // Para actualizar, necesitamos attached entity
            var usuarioParaActualizar = _context.Usuarios.Find(usuario.Identificacion);
            if (usuarioParaActualizar == null)
                return null;

            if (usuarioParaActualizar.Bloqueado)
            {
                if (usuarioParaActualizar.TiempoBloqueo.HasValue && (DateTime.Now - usuarioParaActualizar.TiempoBloqueo.Value).TotalMinutes >= 1)
                {
                    usuarioParaActualizar.Bloqueado = false;
                    usuarioParaActualizar.IntentosFallidos = 0;
                    usuarioParaActualizar.TiempoBloqueo = null;
                }
                else
                {
                    return null;
                }
            }

            if (usuarioParaActualizar.Clave != clave)
            {
                usuarioParaActualizar.IntentosFallidos++;
                if (usuarioParaActualizar.IntentosFallidos >= 3)
                {
                    usuarioParaActualizar.Bloqueado = true;
                    usuarioParaActualizar.TiempoBloqueo = DateTime.Now;
                }
                _context.SaveChanges();
                return null;
            }

            // Si el login es exitoso:
            usuarioParaActualizar.IntentosFallidos = 0;
            usuarioParaActualizar.Bloqueado = false;
            usuarioParaActualizar.TiempoBloqueo = null;

            // Se llama al método de intereses ANTES de guardar.
            AplicarInteresesSiCorresponde(usuarioParaActualizar);

            // Guardamos todos los cambios (estado de bloqueo E intereses) en una sola llamada
            _context.SaveChanges();

            // Recargar usuario con cuentas para UsuarioActivo
            UsuarioActivo = _context.Usuarios
                .Include(u => u.Cuentas)
                .FirstOrDefault(u => u.Identificacion == usuarioParaActualizar.Identificacion);

            return UsuarioActivo;
        }

        // Buscar cuenta por número
        public Cuenta? BuscarCuenta(string numeroCuenta)
        {
            return _context.Set<Cuenta>()
                .Include(c => c.Propietario)
                .AsNoTracking()
                .FirstOrDefault(c => c.NumeroCuenta == numeroCuenta);
        }

        // Transferencia entre cuentas
        public bool Transferir(string numCuentaOrigen, string numCuentaDestino, double monto)
        {
            var origen = BuscarCuenta(numCuentaOrigen);
            var destino = BuscarCuenta(numCuentaDestino);

            if (origen == null || destino == null || origen == destino)
                return false;

            return true;
        }

        // Crear cuenta para usuario - VERSIÓN CORREGIDA SIN NUEVO CONTEXT
        public Cuenta? CrearCuentaParaUsuario(string identificacionUsuario, string tipoCuenta, double cupoMaximo = 0)
        {
            try
            {
                // Limpiar tracking primero para evitar conflictos
                LimpiarTracking();

                var usuario = _context.Usuarios
                    .Include(u => u.Cuentas)
                    .FirstOrDefault(u => u.Identificacion == identificacionUsuario);

                if (usuario == null)
                    return null;

                // VERIFICAR SI YA TIENE UNA CUENTA DE ESTE TIPO
                if (!PuedeCrearCuenta(identificacionUsuario, tipoCuenta))
                    return null;

                // GENERAR NÚMERO DE CUENTA CON FORMATO CORRECTO
                string numeroCuenta = GenerarNumeroCuentaConFormato(usuario.Identificacion, tipoCuenta);

                // Verificar si la cuenta ya existe
                if (_context.Set<Cuenta>().Any(c => c.NumeroCuenta == numeroCuenta))
                    return null;

                Cuenta nueva = tipoCuenta.ToLower() switch
                {
                    "ahorros" => new CuentaAhorros
                    {
                        NumeroCuenta = numeroCuenta,  // Ejemplo: 12345678-a
                        Saldo = 0,
                        Propietario = usuario,
                        IdentificacionUsuario = usuario.Identificacion,
                        TipoCuenta = "Ahorros",
                        UltimaAplicacionIntereses = DateTime.Now
                    },
                    "corriente" => new CuentaCorriente
                    {
                        NumeroCuenta = numeroCuenta,  // Ejemplo: 12345678-c
                        Saldo = 0,
                        Propietario = usuario,
                        IdentificacionUsuario = usuario.Identificacion,
                        TipoCuenta = "Corriente"
                    },
                    "tarjeta" => new TarjetaCredito
                    {
                        NumeroCuenta = numeroCuenta,  // Ejemplo: 12345678-t
                        Propietario = usuario,
                        IdentificacionUsuario = usuario.Identificacion,
                        CupoMaximo = cupoMaximo,
                        Saldo = cupoMaximo,
                        TipoCuenta = "TarjetaCredito"
                    },
                    _ => throw new ArgumentException("Tipo de cuenta no manejado")
                };

                _context.Add(nueva);
                _context.SaveChanges();

                // Actualizar el usuario activo si es el mismo
                if (UsuarioActivo?.Identificacion == identificacionUsuario)
                {
                    UsuarioActivo = _context.Usuarios
                        .Include(u => u.Cuentas)
                        .FirstOrDefault(u => u.Identificacion == identificacionUsuario);
                }

                return nueva;
            }
            catch (DbUpdateException dbEx)
            {
                Console.WriteLine($"Error de base de datos creando cuenta: {dbEx.Message}");
                LimpiarTracking();
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creando cuenta: {ex.Message}");
                LimpiarTracking();
                return null;
            }
        }

        // MÉTODO AUXILIAR PARA GENERAR NÚMERO DE CUENTA CON FORMATO CORRECTO
        private string GenerarNumeroCuentaConFormato(string identificacion, string tipoCuenta)
        {
            // Tomar primeros 8 dígitos de la identificación
            string idBase = identificacion.Length >= 8 ?
                identificacion.Substring(0, 8) :
                identificacion.PadLeft(8, '0');

            // Aplicar formato según el tipo de cuenta
            return tipoCuenta.ToLower() switch
            {
                "ahorros" => $"{idBase}-a",    // Formato: [primeros-8-digitos]-a
                "corriente" => $"{idBase}-c",  // Formato: [primeros-8-digitos]-c
                "tarjeta" => $"{idBase}-t",    // Formato: [primeros-8-digitos]-t
                _ => $"{idBase}-x"
            };
        }

        public bool PuedeCrearCuenta(string identificacionUsuario, string tipoCuenta)
        {
            string tipoEnBD = tipoCuenta.ToLower() switch
            {
                "ahorros" => "Ahorros",
                "corriente" => "Corriente",
                "tarjeta" => "TarjetaCredito",
                _ => tipoCuenta
            };

            return !_context.Set<Cuenta>()
                .AsNoTracking()
                .Any(c => c.IdentificacionUsuario == identificacionUsuario && c.TipoCuenta == tipoEnBD);
        }

        // Aplicar intereses a cuentas de ahorro
        public void AplicarInteresesSiCorresponde(Usuario usuario)
        {
            try
            {
                var cuentasAhorro = _context.Set<CuentaAhorros>()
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

                            if (cuenta is CuentaAhorros cuentaAhorro)
                            {
                                cuentaAhorro.AgregarMovimiento(_context, "Intereses ganados", intereses);
                            }
                        }
                        cuenta.UltimaAplicacionIntereses = new DateTime(ahora.Year, ahora.Month, 1);
                    }
                }

                if (huboCambios)
                {
                    _context.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error aplicando intereses: {ex.Message}");
            }
        }

        // Método mejorado para limpiar el tracking
        public void LimpiarTracking()
        {
            try
            {
                var entries = _context.ChangeTracker.Entries()
                    .Where(e => e.State == EntityState.Added ||
                               e.State == EntityState.Modified ||
                               e.State == EntityState.Deleted ||
                               e.State == EntityState.Unchanged)
                    .ToList();

                foreach (var entry in entries)
                {
                    entry.State = EntityState.Detached;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error limpiando tracking: {ex.Message}");
            }
        }

        public void CerrarSesion()
        {
            UsuarioActivo = null;
            LimpiarTracking();
        }

        // Método adicional para obtener las cuentas de un usuario por tipo
        public List<Cuenta> ObtenerCuentasPorTipo(string identificacionUsuario, string tipoCuenta)
        {
            string tipoEnBD = tipoCuenta.ToLower() switch
            {
                "ahorros" => "Ahorros",
                "corriente" => "Corriente",
                "tarjeta" => "TarjetaCredito",
                _ => tipoCuenta
            };

            return _context.Set<Cuenta>()
                .AsNoTracking()
                .Where(c => c.IdentificacionUsuario == identificacionUsuario && c.TipoCuenta == tipoEnBD)
                .ToList();
        }

        // Método alternativo para crear cuenta que evita completamente el tracking
        public Cuenta? CrearCuentaSinTracking(string identificacionUsuario, string tipoCuenta, double cupoMaximo = 0)
        {
            try
            {
                // Verificar si ya existe una cuenta del mismo tipo usando AsNoTracking
                string tipoEnBD = tipoCuenta.ToLower() switch
                {
                    "ahorros" => "Ahorros",
                    "corriente" => "Corriente",
                    "tarjeta" => "TarjetaCredito",
                    _ => tipoCuenta
                };

                bool yaExiste = _context.Set<Cuenta>()
                    .AsNoTracking()
                    .Any(c => c.IdentificacionUsuario == identificacionUsuario && c.TipoCuenta == tipoEnBD);

                if (yaExiste)
                    return null;

                // Obtener usuario sin tracking
                var usuario = _context.Usuarios
                    .AsNoTracking()
                    .FirstOrDefault(u => u.Identificacion == identificacionUsuario);

                if (usuario == null)
                    return null;

                string sufijo = tipoCuenta.ToLower() switch
                {
                    "ahorros" => "A1",
                    "corriente" => "C1",
                    "tarjeta" => "T3",
                    _ => throw new ArgumentException("Tipo de cuenta inválido")
                };

                string idBase = usuario.Identificacion.Length > 9 ?
                    usuario.Identificacion[^9..] :
                    usuario.Identificacion.PadLeft(9, '0');

                string numeroCuenta = idBase + sufijo;

                // Verificar si el número de cuenta ya existe
                if (_context.Set<Cuenta>().AsNoTracking().Any(c => c.NumeroCuenta == numeroCuenta))
                    return null;

                // Crear la nueva cuenta
                Cuenta nueva = tipoCuenta.ToLower() switch
                {
                    "ahorros" => new CuentaAhorros
                    {
                        NumeroCuenta = numeroCuenta,
                        Saldo = 0,
                        IdentificacionUsuario = usuario.Identificacion,
                        TipoCuenta = "Ahorros",
                        UltimaAplicacionIntereses = DateTime.Now
                    },
                    "corriente" => new CuentaCorriente
                    {
                        NumeroCuenta = numeroCuenta,
                        Saldo = 0,
                        IdentificacionUsuario = usuario.Identificacion,
                        TipoCuenta = "Corriente"
                    },
                    "tarjeta" => new TarjetaCredito
                    {
                        NumeroCuenta = numeroCuenta,
                        IdentificacionUsuario = usuario.Identificacion,
                        CupoMaximo = cupoMaximo,
                        Saldo = cupoMaximo,
                        TipoCuenta = "TarjetaCredito"
                    },
                    _ => throw new ArgumentException("Tipo de cuenta no manejado")
                };

                _context.Add(nueva);
                _context.SaveChanges();

                return nueva;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creando cuenta: {ex.Message}");
                LimpiarTracking();
                return null;
            }
        }
    }
}