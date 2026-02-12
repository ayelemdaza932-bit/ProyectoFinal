# Documentación del Diagrama UML - Sistema Bancario "MiPlata"

## 1. Resumen del Sistema

Este diagrama documenta un sistema bancario transaccional (MiPlata) construido en C# y ASP.NET. La arquitectura separa las responsabilidades en Modelos de Dominio (las clases de `Cuenta`, `Usuario`, etc.) y una Clase de Servicio (`Sistema`) que orquesta la lógica de negocio.

El núcleo del diseño es la clase `Usuario`, que posee múltiples `Cuentas`. La herencia y el polimorfismo se utilizan para gestionar diferentes tipos de cuentas (`Ahorros`, `Corriente`, `TarjetaCredito`) con reglas de negocio únicas.

---

## 2. Descripción de Clases

A continuación, se detalla la responsabilidad de cada clase principal.

### Clases de Modelo de Dominio (Datos)

* **`Usuario`**
    * **Propósito:** Representa al cliente del banco. Almacena credenciales de autenticación (`NombreUsuario`, `Clave`), información personal (`NombreCompleto`, `Avatar`) y estado de seguridad (`Bloqueado`, `IntentosFallidos`).
    * **Atributos Clave:** `Identificacion` (PK), `NombreCompleto`, `Clave`.

* **`Cuenta` (abstracta)**
    * **Propósito:** Es la plantilla base para todas las cuentas bancarias. Define las propiedades y métodos comunes que todas las cuentas deben tener.
    * **Atributos Clave:** `NumeroCuenta` (PK), `Saldo`, `IdentificacionUsuario` (FK).
    * **Métodos Clave:** `Depositar()`, `virtual Retirar()`.

* **`CuentaAhorros` (hereda de `Cuenta`)**
    * **Propósito:** Una cuenta bancaria básica que genera intereses.
    * **Atributos Clave:** `TasaIntereses`, `UltimaAplicacionIntereses`.
    * **Lógica:** Utiliza el método `Retirar()` base (estricto).

* **`CuentaCorriente` (hereda de `Cuenta`)**
    * **Propósito:** Una cuenta transaccional que permite un "sobregiro" (overdraft).
    * **Atributos Clave:** `SobregiroPermitido` (almacena 0.20 por defecto).
    * **Lógica:** Sobrescribe (`override`) el método `Retirar()` para implementar su propia lógica de negocio.

* **`TarjetaCredito` (hereda de `Cuenta`)**
    * **Propósito:** Una línea de crédito que permite avances y pagos.
    * **Atributos Clave:** `CupoMaximo`.
    * **Lógica:** Utiliza el método `Retirar()` base (estricto).

* **`Movimiento`**
    * **Propósito:** Representa una sola línea en un extracto bancario. Registra todas las transacciones (retiros, depósitos, intereses, etc.).
    * **Atributos Clave:** `MovimientoId` (PK), `Fecha`, `Descripcion`, `Monto`.

* **`Compra`**
    * **Propósito:** Es una *extensión* de un `Movimiento` que añade detalles específicos de una compra o avance con tarjeta de crédito.
    * **Atributos Clave:** `MovimientoId` (PK, FK), `CuotasTotales`, `PagoMensual`.

### Clases de Servicio (Lógica)

* **`Sistema`**
    * **Propósito:** Actúa como el "motor" de la aplicación. No almacena datos (excepto el `UsuarioActivo`), sino que *utiliza* las clases de modelo para ejecutar la lógica de negocio.
    * **Métodos Clave:** `IniciarSesion()`, `RegistrarUsuario()`, `CrearCuentaParaUsuario()`, `AplicarInteresesSiCorresponde()`.

---

## 3. Explicación de Relaciones (Las Flechas)

### 3.1. Generalización (Herencia)
* **Flecha:** Triángulo hueco (`<|--`), va de la hija al padre.
* **`CuentaAhorros`**, **`CuentaCorriente`** y **`TarjetaCredito`** generalizan en **`Cuenta`**.
* **Decisión de Diseño:** Se usa herencia para reutilizar código. `Cuenta` define la funcionalidad común, y las clases hijas añaden propiedades únicas.

### 3.2. Composición (Pertenencia Fuerte)
* **Flecha:** Rombo relleno (`*--`), el rombo va en el "dueño".
* **`Usuario` (1) --- `Cuenta` (\*)**
    * **Relación:** Un `Usuario` **se compone de** `Cuentas`.
    * **Lógica:** Una `Cuenta` no puede existir sin un `Usuario` (definido por la FK `IdentificacionUsuario`). Si se elimina un `Usuario`, todas sus `Cuentas` asociadas deben eliminarse.
* **`Cuenta` (1) --- `Movimiento` (\*)**
    * **Relación:** Una `Cuenta` **se compone de** `Movimientos`.
    * **Lógica:** Un `Movimiento` no tiene sentido lógico ni funcional sin una `Cuenta`.
* **`Movimiento` (1) --- `Compra` (1)**
    * **Relación:** Un `Movimiento` **se compone de** un detalle de `Compra`.
    * **Lógica:** Es una relación de composición **uno-a-uno**. La `Compra` *extiende* al `Movimiento` y comparte la misma Clave Primaria (`MovimientoId`) para forzarlo.

### 3.3. Dependencia (Uso)
* **Flecha:** Línea punteada (`..>`).
* **`Sistema` ..> `Usuario` y `Cuenta`**
    * **Relación:** La clase `Sistema` **depende de** `Usuario` y `Cuenta`.
    * **Lógica:** Los métodos de `Sistema` (como `IniciarSesion` o `CrearCuentaParaUsuario`) reciben, procesan y devuelven estos objetos.
* **`Cuenta` (y sus hijas) ..> `BancoContext`**
    * **Relación:** Las clases de `Cuenta` **dependen de** `BancoContext`.
    * **Lógica:** Los métodos `Retirar`, `Depositar` y `AgregarMovimiento` requieren que el `BancoContext` sea pasado como parámetro para registrar las transacciones.

---

## 4. Lógica de Negocio Clave

### 4.1. Polimorfismo en `Retirar()`
El polimorfismo es el pilar de la lógica de retiro:
1.  La clase base **`Cuenta`** define un método `virtual bool Retirar()` que implementa la **regla estricta**: `monto` no puede ser mayor que `Saldo`.
2.  `CuentaAhorros` y `TarjetaCredito` **usan** esta implementación base (heredada).
3.  **`CuentaCorriente`** **sobrescribe (`override`)** este método con su propia lógica, permitiendo un retiro si el `monto` es menor o igual al `Saldo + (Saldo * 0.20)`.
4.  El `RetirarModel` (PageModel) simplemente llama a `cuentaSeleccionada.Retirar()` sin saber qué tipo de cuenta es, y el sistema ejecuta automáticamente la versión correcta.

### 4.2. El Doble Significado de "Saldo"
El atributo `Saldo` en la clase base `Cuenta` tiene un significado diferente según la clase hija (esto es una decisión de diseño clave):
* En **`CuentaAhorros`** y **`CuentaCorriente`**, `Saldo` representa el **dinero disponible**.
* En **`TarjetaCredito`**, `Saldo` representa el **cupo disponible** (es decir, `CupoMaximo - Deuda`). Esto permite que el método `Retirar()` base (que valida `monto <= Saldo`) funcione para los "Avances" sin necesidad de modificarlo.

### 4.3. Lógica de Intereses
* La lógica de negocio para aplicar intereses (`AplicarInteresesSiCorresponde`) no es un *trigger* de la base de datos.
* Está implementada en la clase `Sistema` y se invoca activamente cada vez que un usuario realiza un **`IniciarSesion`** exitoso.
* El método calcula los meses transcurridos desde `UltimaAplicacionIntereses` y aplica el `TasaIntereses` (`0.015`) por cada mes pendiente.