IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
CREATE TABLE [Usuarios] (
    [Identificacion] nvarchar(450) NOT NULL,
    [NombreCompleto] nvarchar(max) NOT NULL,
    [NombreUsuario] nvarchar(max) NOT NULL,
    [Celular] nvarchar(max) NOT NULL,
    [Clave] nvarchar(max) NOT NULL,
    [Saldo] int NOT NULL,
    [Bloqueado] bit NOT NULL,
    [TiempoBloqueo] datetime2 NULL,
    [IntentosFallidos] int NOT NULL,
    CONSTRAINT [PK_Usuarios] PRIMARY KEY ([Identificacion])
);

CREATE TABLE [Cuenta] (
    [NumeroCuenta] nvarchar(450) NOT NULL,
    [Saldo] float NOT NULL,
    [IdentificacionUsuario] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_Cuenta] PRIMARY KEY ([NumeroCuenta]),
    CONSTRAINT [FK_Cuenta_Usuarios_IdentificacionUsuario] FOREIGN KEY ([IdentificacionUsuario]) REFERENCES [Usuarios] ([Identificacion]) ON DELETE CASCADE
);

CREATE TABLE [CuentaAhorros] (
    [NumeroCuenta] nvarchar(450) NOT NULL,
    [TasaIntereses] float NOT NULL,
    [UltimaAplicacionIntereses] datetime2 NOT NULL,
    CONSTRAINT [PK_CuentaAhorros] PRIMARY KEY ([NumeroCuenta]),
    CONSTRAINT [FK_CuentaAhorros_Cuenta_NumeroCuenta] FOREIGN KEY ([NumeroCuenta]) REFERENCES [Cuenta] ([NumeroCuenta]) ON DELETE CASCADE
);

CREATE TABLE [CuentaCorriente] (
    [NumeroCuenta] nvarchar(450) NOT NULL,
    [SobregiroPermitido] float NOT NULL,
    CONSTRAINT [PK_CuentaCorriente] PRIMARY KEY ([NumeroCuenta]),
    CONSTRAINT [FK_CuentaCorriente_Cuenta_NumeroCuenta] FOREIGN KEY ([NumeroCuenta]) REFERENCES [Cuenta] ([NumeroCuenta]) ON DELETE CASCADE
);

CREATE TABLE [Movimientos] (
    [MovimientoId] int NOT NULL IDENTITY,
    [Fecha] datetime2 NOT NULL,
    [Descripcion] nvarchar(max) NOT NULL,
    [Monto] float NOT NULL,
    [NumeroCuenta] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_Movimientos] PRIMARY KEY ([MovimientoId]),
    CONSTRAINT [FK_Movimientos_Cuenta_NumeroCuenta] FOREIGN KEY ([NumeroCuenta]) REFERENCES [Cuenta] ([NumeroCuenta]) ON DELETE CASCADE
);

CREATE TABLE [TarjetaCredito] (
    [NumeroCuenta] nvarchar(450) NOT NULL,
    [CupoMaximo] float NOT NULL,
    [DiaDePago] int NULL,
    CONSTRAINT [PK_TarjetaCredito] PRIMARY KEY ([NumeroCuenta]),
    CONSTRAINT [FK_TarjetaCredito_Cuenta_NumeroCuenta] FOREIGN KEY ([NumeroCuenta]) REFERENCES [Cuenta] ([NumeroCuenta]) ON DELETE CASCADE
);

CREATE TABLE [Compra] (
    [MovimientoId] int NOT NULL,
    [CuotasTotales] int NOT NULL,
    [TasaInteres] float NOT NULL,
    [PagoMensual] float NOT NULL,
    [CuotasPagadas] int NOT NULL,
    CONSTRAINT [PK_Compra] PRIMARY KEY ([MovimientoId]),
    CONSTRAINT [FK_Compra_Movimientos_MovimientoId] FOREIGN KEY ([MovimientoId]) REFERENCES [Movimientos] ([MovimientoId]) ON DELETE CASCADE
);

CREATE INDEX [IX_Cuenta_IdentificacionUsuario] ON [Cuenta] ([IdentificacionUsuario]);

CREATE INDEX [IX_Movimientos_NumeroCuenta] ON [Movimientos] ([NumeroCuenta]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20251111172820_InitialCreate', N'9.0.11');

ALTER TABLE [Movimientos] ADD [Tipo] nvarchar(max) NOT NULL DEFAULT N'';

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20251111230321_AddLoginSecurityFields', N'9.0.11');

ALTER TABLE [Cuenta] ADD [TipoCuenta] nvarchar(max) NOT NULL DEFAULT N'';

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20251112000942_AddIdentificacion', N'9.0.11');

ALTER TABLE [Usuarios] ADD [BloqueadoHasta] datetime2 NULL;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20251112190416_BloqueoDeUsuarios', N'9.0.11');

DECLARE @var sysname;
SELECT @var = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Usuarios]') AND [c].[name] = N'BloqueadoHasta');
IF @var IS NOT NULL EXEC(N'ALTER TABLE [Usuarios] DROP CONSTRAINT [' + @var + '];');
ALTER TABLE [Usuarios] DROP COLUMN [BloqueadoHasta];

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20251112192841_BloqueodeUsuario2', N'9.0.11');

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20251113000523_Historial', N'9.0.11');

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20251113181013_CambioContraseña', N'9.0.11');

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20251113182830_ReinicioPrograma', N'9.0.11');

ALTER TABLE [Usuarios] ADD [Avatar] nvarchar(max) NOT NULL DEFAULT N'';

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20251113185927_Avatares', N'9.0.11');

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20251115151746_Avatar', N'9.0.11');

COMMIT;
GO

