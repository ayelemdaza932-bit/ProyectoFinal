using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProyectoFinal.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Usuarios",
                columns: table => new
                {
                    Identificacion = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    NombreCompleto = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NombreUsuario = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Celular = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Clave = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Saldo = table.Column<int>(type: "int", nullable: false),
                    Bloqueado = table.Column<bool>(type: "bit", nullable: false),
                    TiempoBloqueo = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IntentosFallidos = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuarios", x => x.Identificacion);
                });

            migrationBuilder.CreateTable(
                name: "Cuenta",
                columns: table => new
                {
                    NumeroCuenta = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Saldo = table.Column<double>(type: "float", nullable: false),
                    IdentificacionUsuario = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cuenta", x => x.NumeroCuenta);
                    table.ForeignKey(
                        name: "FK_Cuenta_Usuarios_IdentificacionUsuario",
                        column: x => x.IdentificacionUsuario,
                        principalTable: "Usuarios",
                        principalColumn: "Identificacion",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CuentaAhorros",
                columns: table => new
                {
                    NumeroCuenta = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    TasaIntereses = table.Column<double>(type: "float", nullable: false),
                    UltimaAplicacionIntereses = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CuentaAhorros", x => x.NumeroCuenta);
                    table.ForeignKey(
                        name: "FK_CuentaAhorros_Cuenta_NumeroCuenta",
                        column: x => x.NumeroCuenta,
                        principalTable: "Cuenta",
                        principalColumn: "NumeroCuenta",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CuentaCorriente",
                columns: table => new
                {
                    NumeroCuenta = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    SobregiroPermitido = table.Column<double>(type: "float", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CuentaCorriente", x => x.NumeroCuenta);
                    table.ForeignKey(
                        name: "FK_CuentaCorriente_Cuenta_NumeroCuenta",
                        column: x => x.NumeroCuenta,
                        principalTable: "Cuenta",
                        principalColumn: "NumeroCuenta",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Movimientos",
                columns: table => new
                {
                    MovimientoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Monto = table.Column<double>(type: "float", nullable: false),
                    NumeroCuenta = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Movimientos", x => x.MovimientoId);
                    table.ForeignKey(
                        name: "FK_Movimientos_Cuenta_NumeroCuenta",
                        column: x => x.NumeroCuenta,
                        principalTable: "Cuenta",
                        principalColumn: "NumeroCuenta",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TarjetaCredito",
                columns: table => new
                {
                    NumeroCuenta = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CupoMaximo = table.Column<double>(type: "float", nullable: false),
                    DiaDePago = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TarjetaCredito", x => x.NumeroCuenta);
                    table.ForeignKey(
                        name: "FK_TarjetaCredito_Cuenta_NumeroCuenta",
                        column: x => x.NumeroCuenta,
                        principalTable: "Cuenta",
                        principalColumn: "NumeroCuenta",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Compra",
                columns: table => new
                {
                    MovimientoId = table.Column<int>(type: "int", nullable: false),
                    CuotasTotales = table.Column<int>(type: "int", nullable: false),
                    TasaInteres = table.Column<double>(type: "float", nullable: false),
                    PagoMensual = table.Column<double>(type: "float", nullable: false),
                    CuotasPagadas = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Compra", x => x.MovimientoId);
                    table.ForeignKey(
                        name: "FK_Compra_Movimientos_MovimientoId",
                        column: x => x.MovimientoId,
                        principalTable: "Movimientos",
                        principalColumn: "MovimientoId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Cuenta_IdentificacionUsuario",
                table: "Cuenta",
                column: "IdentificacionUsuario");

            migrationBuilder.CreateIndex(
                name: "IX_Movimientos_NumeroCuenta",
                table: "Movimientos",
                column: "NumeroCuenta");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Compra");

            migrationBuilder.DropTable(
                name: "CuentaAhorros");

            migrationBuilder.DropTable(
                name: "CuentaCorriente");

            migrationBuilder.DropTable(
                name: "TarjetaCredito");

            migrationBuilder.DropTable(
                name: "Movimientos");

            migrationBuilder.DropTable(
                name: "Cuenta");

            migrationBuilder.DropTable(
                name: "Usuarios");
        }
    }
}
