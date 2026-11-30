using ConfeccionesYarely.Data;
using ConfeccionesYarely.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Configuración de servicios
builder.Services.AddControllersWithViews();
builder.Services.AddScoped<ICotizacionService, CotizacionService>();
builder.Services.AddScoped<IPagoService, PagoService>();
builder.Services.AddScoped<IEntregaService, EntregaService>();
builder.Services.AddScoped<ReporteService>();
builder.Services.AddScoped<IProduccionService, ProduccionService>();
builder.Services.AddScoped<IInventarioService, InventarioService>();

// Configuración de SQL Server
builder.Services.AddDbContext<YarelyDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Servicios de seguridad
builder.Services.AddScoped<IPasswordService, PasswordService>();

// Servicios de auditoría
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAuditoriaService, AuditoriaService>();


// Autenticación por cookies
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Acceso/Login";
        options.LogoutPath = "/Acceso/Logout";
        options.AccessDeniedPath = "/Acceso/AccesoDenegado";

        options.Cookie.Name = ".ConfeccionesYarely.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;

        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = true;

        // Validación de usuarios autenticados
        options.Events.OnValidatePrincipal = async context =>
        {
            var idUsuario = context.Principal?
                .FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(idUsuario, out int id))
            {
                context.RejectPrincipal();

                await context.HttpContext.SignOutAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme);

                return;
            }

            var dbContext = context.HttpContext.RequestServices
                .GetRequiredService<YarelyDbContext>();

            var usuario = await dbContext.Usuarios
                .Include(u => u.Rol)
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.IdUsuario == id);

            var rolSesion = context.Principal?
                .FindFirst(ClaimTypes.Role)?.Value;

            var nombreUsuarioSesion = context.Principal?
                .FindFirst(ClaimTypes.Name)?.Value;

            var huellaSesion = context.Principal?
                .FindFirst("HuellaSeguridad")?.Value;

            // Validar existencia, estado, rol y nombre de usuario
            if (usuario == null ||
                !usuario.Estado ||
                usuario.Rol == null ||
                usuario.Rol.Nombre != rolSesion ||
                usuario.NombreUsuario != nombreUsuarioSesion)
            {
                context.RejectPrincipal();

                await context.HttpContext.SignOutAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme);

                return;
            }

            // Generar la huella de seguridad actual
            byte[] bytes = Encoding.UTF8.GetBytes(
                usuario.PasswordHash);

            byte[] hash = SHA256.HashData(bytes);

            string huellaActual = Convert.ToBase64String(hash);

            // Invalidar la sesión si cambió la contraseña
            if (string.IsNullOrEmpty(huellaSesion) ||
                !CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(huellaSesion),
                    Encoding.UTF8.GetBytes(huellaActual)))
            {
                context.RejectPrincipal();

                await context.HttpContext.SignOutAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme);

                return;
            }
        };
    });

// Configuración de autorización
builder.Services.AddAuthorization();

// Limitación de intentos de inicio de sesión
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;

    options.AddPolicy("LoginPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?
                .ToString() ?? "desconocido",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

var app = builder.Build();

// Inicialización del administrador en desarrollo local
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();

    var context = scope.ServiceProvider
        .GetRequiredService<YarelyDbContext>();

    var passwordService = scope.ServiceProvider
        .GetRequiredService<IPasswordService>();

    await DbInitializer.InitializeAsync(
        context,
        passwordService,
        app.Configuration);
}

// Configuración del pipeline HTTP
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseRateLimiter();

app.UseAuthentication();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();



