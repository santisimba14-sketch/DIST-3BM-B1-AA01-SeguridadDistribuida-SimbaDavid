using System.Net.Http.Json;
using System.Text;
using Auth.Api.Data;
using Auth.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("AuthConnection")
    ?? throw new InvalidOperationException("Falta configurar ConnectionStrings:AuthConnection");

builder.Services.AddDbContext<AuthDBContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredLength = 8;

    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.AllowedForNewUsers = true;

    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<AuthDBContext>()
.AddDefaultTokenProviders();

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Falta configurar Jwt:Key");
var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("Falta configurar Jwt:Issuer");
var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("Falta configurar Jwt:Audience");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = jwtIssuer,
        ValidateAudience = true,
        ValidAudience = jwtAudience,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();

builder.Services.AddScoped<IJwtService, JwtService>();

var usuariosApiUrl = builder.Configuration["Servicios:UsuariosApi"]
    ?? throw new InvalidOperationException("Falta configurar Servicios:UsuariosApi");
var notificacionesApiUrl = builder.Configuration["Servicios:NotificacionesApi"]
    ?? throw new InvalidOperationException("Falta configurar Servicios:NotificacionesApi");

builder.Services.AddHttpClient("UsuariosApi", client =>
{
    client.BaseAddress = new Uri(usuariosApiUrl);
    client.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddHttpClient("NotificacionesApi", client =>
{
    client.BaseAddress = new Uri(notificacionesApiUrl);
    client.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddControllers();

builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirFrontend", policy =>
    {
        policy.SetIsOriginAllowed(origin => true)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Auth.Api - Microservicio de Autenticación y Cuentas",
        Version = "v1",
        Description = "Microservicio para autenticación local, Google Sign-In, gestión de roles y tokens JWT"
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Ingrese su token JWT generado por Auth.Api. Ejemplo: Bearer {token}"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Auth.Api v1");
    });
}

app.UseCors("PermitirFrontend");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    try
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

        string[] roles = { "Cliente", "Administrador" };
        foreach (var rol in roles)
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole(rol));
                logger.LogInformation("Rol creado: {Rol}", rol);
            }
        }

        var adminEmail = "admin@sistema.com";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser == null)
        {
            adminUser = new IdentityUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true
            };

            var adminResult = await userManager.CreateAsync(adminUser, "Admin123*");
            if (adminResult.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, "Administrador");
                logger.LogInformation("Usuario Administrador inicial creado ({Email}).", adminEmail);

                try
                {
                    var httpClientFactory = services.GetRequiredService<IHttpClientFactory>();
                    var usuariosClient = httpClientFactory.CreateClient("UsuariosApi");
                    var internalKey = builder.Configuration["InternalSecurity:ApiKey"] ?? string.Empty;

                    var perfilAdmin = new
                    {
                        usuarioId = adminUser.Id,
                        email = adminEmail,
                        nombres = "Administrador",
                        apellidos = "Principal",
                        telefono = "999999999",
                        direccion = "Sede Central"
                    };

                    using var request = new HttpRequestMessage(HttpMethod.Post, "api/usuarios");
                    request.Headers.Add("X-Internal-Key", internalKey);
                    request.Content = JsonContent.Create(perfilAdmin);

                    var response = await usuariosClient.SendAsync(request);
                    if (response.IsSuccessStatusCode)
                    {
                        logger.LogInformation("Perfil de administrador sincronizado exitosamente en Usuarios.Api.");
                    }
                }
                catch (Exception ex)
                {
                    logger.LogWarning("No se pudo sincronizar el perfil del administrador en Usuarios.Api durante el arranque: {Mensaje}", ex.Message);
                }
            }
        }
    }
    catch (Exception ex)
    {
        logger.LogWarning("Nota durante inicialización de seeding (las tablas se crearán al aplicar migraciones): {Mensaje}", ex.Message);
    }
}

app.Run();
