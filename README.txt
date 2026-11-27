================================================================================
SISTEMA DISTRIBUIDO DE AUTENTICACIÓN, SEGURIDAD Y GESTIÓN DE USUARIOS (AA01)
================================================================================
Institución: Instituto Superior Tecnológico Cordillera (ITSCO)
Carrera: Desarrollo de Software - 3ro "B" (Matutina)
Asignatura: Aplicaciones Distribuidas
Actividad: AA01 - Sistema distribuido de autenticación y seguridad
Autor: David Santiago Simba Miniguano
Repositorio GitHub: DIST-3BM-B1-AA01-SeguridadDistribuida-SimbaDavid

--------------------------------------------------------------------------------
1. FINALIDAD Y CUMPLIMIENTO DE LA ACTIVIDAD (RÚBRICA AA01)
--------------------------------------------------------------------------------
- Tres APIs independientes en ASP.NET Core Web API (.NET 10):
  * Auth.Api (Puerto 7001) -> Base de datos AuthDB
  * Usuarios.Api (Puerto 7002) -> Base de datos UsuariosDB
  * Notificaciones.Api (Puerto 7003) -> Base de datos NotificacionesDB
- Persistencia aislada en SQL Server con Entity Framework Core sin claves
  foráneas cruzadas entre bases de datos (enlazadas únicamente por UsuarioId).
- Comunicación síncrona HTTP/JSON mediante IHttpClientFactory con BaseAddress y
  Timeout explícitos.
- Compensación distribuida: Si Usuarios.Api falla o excede el timeout durante el
  registro, Auth.Api revierte el usuario en AuthDB (HTTP 503 / 408).
- Seguridad: ASP.NET Core Identity con PBKDF2, políticas de contraseña fuerte,
  bloqueo por fuerza bruta tras 5 intentos fallidos (HTTP 423 Locked), JWT Bearer
  firmado y llave interna X-Api-Key en Notificaciones.Api.
- Autenticación externa real con Google OAuth 2.0 / OpenID Connect desde navegador
  (localhost:5500), validando firma e identidad (sub) y asignando rol Cliente.
- Notificaciones reales por correo electrónico mediante SMTP de Gmail (App Password)
  y auditoría de envíos en NotificacionesDB.

--------------------------------------------------------------------------------
2. ARCHIVO README.md (PARA LA RAÍZ DEL REPOSITORIO)
--------------------------------------------------------------------------------
# Sistema Distribuido de Autenticación, Seguridad y Gestión de Usuarios (AA01)

**Institución:** Instituto Superior Tecnológico Cordillera (ITSCO)  
**Carrera:** Desarrollo de Software — 3ro "B" (Matutina)  
**Asignatura:** Aplicaciones Distribuidas  
**Actividad:** AA01 - Sistema distribuido de autenticación y seguridad  
**Autor:** David Santiago Simba Miniguano  
**Repositorio:** `DIST-3BM-B1-AA01-SeguridadDistribuida-SimbaDavid`

## 1. Descripción General y Caso de Estudio
Módulo distribuido de identidad, autenticación y control de acceso basado en roles (**RBAC**), diseñado como soporte de seguridad para el ecosistema comercial de microservicios (`Catalogo.Api`, `Inventario.Api` y `Pedidos.Api`).

La solución está compuesta por **tres microservicios independientes en ASP.NET Core Web API (.NET 10)** con **tres bases de datos aisladas en SQL Server** mediante Entity Framework Core, comunicándose vía **HTTP/JSON** con `IHttpClientFactory` y sin claves foráneas cruzadas entre bases de datos.

## 2. Arquitectura del Sistema
| Microservicio | Puerto HTTPS | Base de Datos | Responsabilidad Principal |
| :--- | :---: | :---: | :--- |
| **`Auth.Api`** | `7001` | `AuthDB` | Registro local, hash PBKDF2 (Identity), login local, Google OAuth 2.0 / OpenID Connect, emisión de JWT, roles (`Cliente` / `Administrador`), bloqueo por fuerza bruta (`423`) y tokens de recuperación. |
| **`Usuarios.Api`** | `7002` | `UsuariosDB` | Creación, consulta y actualización de perfiles (`PerfilesUsuario`). Validación estricta de JWT y propiedad del recurso (`UsuarioId`). |
| **`Notificaciones.Api`** | `7003` | `NotificacionesDB` | Envío de correos reales mediante SMTP (Gmail) y auditoría (`NotificacionesLog`). Protegido con `X-Api-Key`. |
| **`GoogleLoginWeb`** | `5500` | N/A | Cliente web HTML/JS para flujo real con Google Identity Services y obtención de `idToken`. |

## 3. Estructura del Repositorio
DIST-3BM-B1-AA01-SeguridadDistribuida-SimbaDavid/
├── Auth.Api/                   # Microservicio de Identidad, JWT, Roles y Google OAuth
├── Usuarios.Api/               # Microservicio de Perfiles de Usuario
├── Notificaciones.Api/         # Microservicio de Correos SMTP y Auditoría
├── GoogleLoginWeb/             # Cliente HTML/JS para flujo OpenID Connect con Google
├── ScriptsSQL/                 # Scripts DDL limpios de creación de bases de datos
│   ├── 01_AuthDB.sql
│   ├── 02_UsuariosDB.sql
│   └── 03_NotificacionesDB.sql
├── Postman/                    # Colección exportada v2.1 con pruebas automatizadas
├── Diagramas/                  # Diagrama de arquitectura del sistema distribuido
├── .gitignore
└── README.md

## 4. Configuración Segura (User Secrets)
Ningún secreto se almacena en `appsettings.json`. Configure las credenciales locales con `dotnet user-secrets`:

- En `Auth.Api`:
  dotnet user-secrets init
  dotnet user-secrets set "Jwt:Key" "TU_CLAVE_SECRETA_JWT_DE_AL_MENOS_32_CARACTERES"
  dotnet user-secrets set "GoogleAuth:ClientId" "TU_CLIENT_ID.apps.googleusercontent.com"
  dotnet user-secrets set "InternalSecurity:ApiKey" "ClaveInternaSuperSecretaMicroservicios2026*"

- En `Usuarios.Api`:
  dotnet user-secrets init
  dotnet user-secrets set "Jwt:Key" "TU_CLAVE_SECRETA_JWT_DE_AL_MENOS_32_CARACTERES"

- En `Notificaciones.Api`:
  dotnet user-secrets init
  dotnet user-secrets set "Jwt:Key" "TU_CLAVE_SECRETA_JWT_DE_AL_MENOS_32_CARACTERES"
  dotnet user-secrets set "InternalSecurity:ApiKey" "ClaveInternaSuperSecretaMicroservicios2026*"
  dotnet user-secrets set "Smtp:Email" "tu_correo@gmail.com"
  dotnet user-secrets set "Smtp:Password" "TU_CLAVE_DE_APLICACION_GMAIL_16_LETRAS"

## 5. Inicialización y Ejecución
1. Ejecutar los scripts `01_AuthDB.sql`, `02_UsuariosDB.sql` y `03_NotificacionesDB.sql` en SQL Server (o aplicar `dotnet ef database update`).
2. Configurar proyectos de inicio múltiples en Visual Studio: `Auth.Api` (7001), `Usuarios.Api` (7002) y `Notificaciones.Api` (7003).
3. Servir `GoogleLoginWeb` en `http://localhost:5500`.
4. Importar la colección de Postman y ejecutar las pruebas. Cuenta administrativa inicial (Seeding): `admin@sistema.com` / `Admin123*`.

--------------------------------------------------------------------------------
3. ARCHIVO .gitignore (PARA LA RAÍZ DEL REPOSITORIO)
--------------------------------------------------------------------------------
## .NET / Visual Studio
bin/
obj/
*.user
*.suo
*.userosscache
*.sln.docstates
.vs/
.vscode/
*.nupkg
*.snupkg
project.lock.json
project.fragment.lock.json
artifacts/

## Secretos y Configuración Local Sensible
appsettings.Development.json
appsettings.Local.json
secrets.json
*.pfx
*.key
*.pem
.env
.env.*

## Logs y Archivos Temporales
*.log
*.tmp
*.temp
TestResults/

## Sistemas Operativos
.DS_Store
Thumbs.db
desktop.ini

--------------------------------------------------------------------------------
4. SCRIPTS SQL LIMPIOS (CARPETA ScriptsSQL/)
--------------------------------------------------------------------------------
--- Archivo: 01_AuthDB.sql ---
CREATE DATABASE [AuthDB];
GO
USE [AuthDB];
GO

CREATE TABLE [dbo].[__EFMigrationsHistory](
	[MigrationId] [nvarchar](150) NOT NULL,
	[ProductVersion] [nvarchar](32) NOT NULL,
	CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY CLUSTERED ([MigrationId] ASC)
);
GO

CREATE TABLE [dbo].[AspNetRoles](
	[Id] [nvarchar](450) NOT NULL,
	[Name] [nvarchar](256) NULL,
	[NormalizedName] [nvarchar](256) NULL,
	[ConcurrencyStamp] [nvarchar](max) NULL,
	CONSTRAINT [PK_AspNetRoles] PRIMARY KEY CLUSTERED ([Id] ASC)
);
GO

CREATE TABLE [dbo].[AspNetUsers](
	[Id] [nvarchar](450) NOT NULL,
	[UserName] [nvarchar](256) NULL,
	[NormalizedUserName] [nvarchar](256) NULL,
	[Email] [nvarchar](256) NULL,
	[NormalizedEmail] [nvarchar](256) NULL,
	[EmailConfirmed] [bit] NOT NULL,
	[PasswordHash] [nvarchar](max) NULL,
	[SecurityStamp] [nvarchar](max) NULL,
	[ConcurrencyStamp] [nvarchar](max) NULL,
	[PhoneNumber] [nvarchar](max) NULL,
	[PhoneNumberConfirmed] [bit] NOT NULL,
	[TwoFactorEnabled] [bit] NOT NULL,
	[LockoutEnd] [datetimeoffset](7) NULL,
	[LockoutEnabled] [bit] NOT NULL,
	[AccessFailedCount] [int] NOT NULL,
	CONSTRAINT [PK_AspNetUsers] PRIMARY KEY CLUSTERED ([Id] ASC)
);
GO

CREATE TABLE [dbo].[AspNetRoleClaims](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[RoleId] [nvarchar](450) NOT NULL,
	[ClaimType] [nvarchar](max) NULL,
	[ClaimValue] [nvarchar](max) NULL,
	CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY CLUSTERED ([Id] ASC),
	CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY([RoleId]) REFERENCES [dbo].[AspNetRoles] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [dbo].[AspNetUserClaims](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[UserId] [nvarchar](450) NOT NULL,
	[ClaimType] [nvarchar](max) NULL,
	[ClaimValue] [nvarchar](max) NULL,
	CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY CLUSTERED ([Id] ASC),
	CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [dbo].[AspNetUserLogins](
	[LoginProvider] [nvarchar](450) NOT NULL,
	[ProviderKey] [nvarchar](450) NOT NULL,
	[ProviderDisplayName] [nvarchar](max) NULL,
	[UserId] [nvarchar](450) NOT NULL,
	CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY CLUSTERED ([LoginProvider] ASC, [ProviderKey] ASC),
	CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [dbo].[AspNetUserRoles](
	[UserId] [nvarchar](450) NOT NULL,
	[RoleId] [nvarchar](450) NOT NULL,
	CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY CLUSTERED ([UserId] ASC, [RoleId] ASC),
	CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY([RoleId]) REFERENCES [dbo].[AspNetRoles] ([Id]) ON DELETE CASCADE,
	CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [dbo].[AspNetUserTokens](
	[UserId] [nvarchar](450) NOT NULL,
	[LoginProvider] [nvarchar](450) NOT NULL,
	[Name] [nvarchar](450) NOT NULL,
	[Value] [nvarchar](max) NULL,
	CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY CLUSTERED ([UserId] ASC, [LoginProvider] ASC, [Name] ASC),
	CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE UNIQUE NONCLUSTERED INDEX [RoleNameIndex] ON [dbo].[AspNetRoles]([NormalizedName] ASC) WHERE ([NormalizedName] IS NOT NULL);
CREATE NONCLUSTERED INDEX [EmailIndex] ON [dbo].[AspNetUsers]([NormalizedEmail] ASC);
CREATE UNIQUE NONCLUSTERED INDEX [UserNameIndex] ON [dbo].[AspNetUsers]([NormalizedUserName] ASC) WHERE ([NormalizedUserName] IS NOT NULL);
CREATE NONCLUSTERED INDEX [IX_AspNetRoleClaims_RoleId] ON [dbo].[AspNetRoleClaims]([RoleId] ASC);
CREATE NONCLUSTERED INDEX [IX_AspNetUserClaims_UserId] ON [dbo].[AspNetUserClaims]([UserId] ASC);
CREATE NONCLUSTERED INDEX [IX_AspNetUserLogins_UserId] ON [dbo].[AspNetUserLogins]([UserId] ASC);
CREATE NONCLUSTERED INDEX [IX_AspNetUserRoles_RoleId] ON [dbo].[AspNetUserRoles]([RoleId] ASC);
GO

--- Archivo: 02_UsuariosDB.sql ---
CREATE DATABASE [UsuariosDB];
GO
USE [UsuariosDB];
GO

CREATE TABLE [dbo].[__EFMigrationsHistory](
	[MigrationId] [nvarchar](150) NOT NULL,
	[ProductVersion] [nvarchar](32) NOT NULL,
	CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY CLUSTERED ([MigrationId] ASC)
);
GO

CREATE TABLE [dbo].[PerfilesUsuario](
	[IdPerfil] [int] IDENTITY(1,1) NOT NULL,
	[UsuarioId] [nvarchar](450) NOT NULL,
	[Email] [nvarchar](150) NOT NULL,
	[Nombres] [nvarchar](100) NOT NULL,
	[Apellidos] [nvarchar](100) NOT NULL,
	[Telefono] [nvarchar](20) NOT NULL,
	[Direccion] [nvarchar](250) NOT NULL,
	[Activo] [bit] NOT NULL,
	[FechaRegistro] [datetime2](7) NOT NULL,
	CONSTRAINT [PK_PerfilesUsuario] PRIMARY KEY CLUSTERED ([IdPerfil] ASC)
);
GO

CREATE UNIQUE NONCLUSTERED INDEX [IX_PerfilesUsuario_UsuarioId] ON [dbo].[PerfilesUsuario]([UsuarioId] ASC);
GO

--- Archivo: 03_NotificacionesDB.sql ---
CREATE DATABASE [NotificacionesDB];
GO
USE [NotificacionesDB];
GO

CREATE TABLE [dbo].[__EFMigrationsHistory](
	[MigrationId] [nvarchar](150) NOT NULL,
	[ProductVersion] [nvarchar](32) NOT NULL,
	CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY CLUSTERED ([MigrationId] ASC)
);
GO

CREATE TABLE [dbo].[NotificacionesLog](
	[IdNotificacion] [int] IDENTITY(1,1) NOT NULL,
	[Destinatario] [nvarchar](150) NOT NULL,
	[Asunto] [nvarchar](200) NOT NULL,
	[Tipo] [nvarchar](50) NOT NULL,
	[Contenido] [nvarchar](max) NOT NULL,
	[EstadoEnvio] [nvarchar](30) NOT NULL,
	[DetalleError] [nvarchar](500) NULL,
	[FechaEnvio] [datetime2](7) NOT NULL,
	CONSTRAINT [PK_NotificacionesLog] PRIMARY KEY CLUSTERED ([IdNotificacion] ASC)
);
GO

--------------------------------------------------------------------------------
5. COMANDOS GIT PARA SUBIR EL REPOSITORIO LIMPIO
--------------------------------------------------------------------------------
git init
git add .
git status
git commit -m "Implementacion completa sistema distribuido de autenticacion y seguridad AA01"
git branch -M main
git remote add origin https://github.com/santisimba14-sketch/DIST-3BM-B1-AA01-SeguridadDistribuida-SimbaDavid.git
git push -u origin main

--------------------------------------------------------------------------------
6. CHECKLIST FINAL DE ENTREGA (FORMULARIO INSTITUCIONAL)
--------------------------------------------------------------------------------
[ ] Colección Postman exportada sin tokens activos en carpeta Postman/.
[ ] Repositorio nuevo creado: DIST-3BM-B1-AA01-SeguridadDistribuida-SimbaDavid.
[ ] Archivos appsettings.json limpios sin contraseñas ni claves privadas.
[ ] Diagrama de arquitectura incluido en Diagramas/.
[ ] Documento PDF con evidencias de pruebas y bitácora detallada de uso de IA.