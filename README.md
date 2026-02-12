# 🏦 Proyecto Final - Sistema Bancario "MiPlata"

Este es un proyecto de un sistema bancario transaccional desarrollado como proyecto final. La aplicación está construida con **ASP.NET Core Razor Pages** y **Entity Framework Core**, simulando las operaciones bancarias básicas que un cliente puede realizar.

---

## ✨ Características Principales

* **Autenticación de Usuarios:** Sistema completo de Registro e Inicio de Sesión.
* **Seguridad:** Bloqueo automático de cuentas después de 3 intentos fallidos de inicio de sesión.
* **Dashboard de Cliente:** Vista principal con acceso a todas las operaciones y un resumen del estado de la cuenta.
* **Gestión de Cuentas:**
    * Creación de múltiples tipos de cuenta (Ahorros, Corriente, Tarjeta de Crédito).
    * Consulta de saldos y movimientos.
* **Operaciones Bancarias:**
    * **Consignar:** Depositar dinero.
    * **Retirar:** Retirar dinero, con lógica de **sobregiro del 20%** para Cuentas Corrientes.
    * **Transferir:** Mover dinero entre cuentas (funcionalidad base).
* **Gestión de Tarjeta de Crédito:**
    * Realizar **avances** (retiros) desde la tarjeta, con cálculo de interés simple.
    * **Pagar** el saldo de la tarjeta desde una cuenta de ahorros/corriente.
* **Lógica de Negocio Automática:**
    * Cálculo y aplicación automática de **intereses mensuales (1.5%)** para Cuentas de Ahorros cada vez que el usuario inicia sesión.

---

## 💻 Tecnologías Utilizadas

* **.NET 8** (o .NET 6+)
* **ASP.NET Core Razor Pages** (Modelo PageModel)
* **Entity Framework Core** (Code-First)
* **SQL Server**
* **C#** (con Polimorfismo y principios OOP)
* **Bootstrap 5** (para el Front-End)

---

## 🚀 Instrucciones de Instalación y Ejecución

Sigue estos pasos para ejecutar el proyecto en tu máquina local.

### 1. Prerrequisitos

Asegúrate de tener instalado:
* [Visual Studio 2022](https://visualstudio.microsoft.com/) (con la carga de trabajo "ASP.NET y desarrollo web").
* [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).
* [SQL Server Express](https://www.microsoft.com/sql-server/sql-server-downloads) (o un servidor SQL local).

### 2. Clonar el Repositorio

```bash
# Reemplaza la URL con la de tu repositorio
git clone [https://github.com/tu-usuario/tu-proyecto.git](https://github.com/tu-usuario/tu-proyecto.git)
cd tu-proyecto