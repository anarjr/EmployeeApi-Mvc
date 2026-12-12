using System.Text;
using EmployeeApi.Data;
using EmployeeApi.DTOs;
using EmployeeApi.Interfaces;
using EmployeeApi.Mappings;
using EmployeeApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddIdentityCore<IdentityUser>(options =>
    options.User.RequireUniqueEmail = true)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>();

var jwtKey = builder.Configuration["Jwt:Key"]!;
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateLifetime = true
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddAutoMapper(configuration =>
{
    var licenseKey = builder.Configuration["AutoMapper:LicenseKey"];
    if (!string.IsNullOrWhiteSpace(licenseKey))
    {
        configuration.LicenseKey = licenseKey;
    }

    configuration.AddProfile<MappingProfile>();
});
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter a JWT bearer token."
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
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

await SeedIdentityAsync(app.Services, app.Configuration);

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

var auth = app.MapGroup("/api/auth").WithTags("Authentication");

auth.MapPost("/register", async (RegisterDto registerDto, IAuthService service) =>
{
    var result = await service.RegisterAsync(registerDto);
    return result.Succeeded
        ? Results.Ok(new { message = "Registration successful." })
        : Results.BadRequest(new { errors = result.Errors });
});

auth.MapPost("/login", async (LoginDto loginDto, IAuthService service) =>
{
    var token = await service.LoginAsync(loginDto);
    return token is null ? Results.Unauthorized() : Results.Ok(new { token });
});

var employees = app.MapGroup("/api/employees").WithTags("Employees").RequireAuthorization();

employees.MapGet("/", async (IEmployeeService service) =>
    Results.Ok(await service.GetAllAsync()));

employees.MapPost("/", async (CreateEmployeeDto employeeDto, IEmployeeService service) =>
{
    var employee = await service.CreateAsync(employeeDto);
    return Results.Created($"/api/employees/{employee.Id}", employee);
}).RequireAuthorization(policy => policy.RequireRole("Admin"));

employees.MapPut("/{id:int}", async (int id, UpdateEmployeeDto employeeDto, IEmployeeService service) =>
{
    var employee = await service.UpdateAsync(id, employeeDto);
    return employee is null ? Results.NotFound() : Results.Ok(employee);
}).RequireAuthorization(policy => policy.RequireRole("Admin"));

employees.MapDelete("/{id:int}", async (int id, IEmployeeService service) =>
    await service.DeleteAsync(id) ? Results.NoContent() : Results.NotFound())
    .RequireAuthorization(policy => policy.RequireRole("Admin"));

employees.MapGet("/{id:int}", async (int id, IEmployeeService service) =>
{
    var employee = await service.GetByIdAsync(id);
    return employee is null ? Results.NotFound() : Results.Ok(employee);
});

employees.MapGet("/search", async (string term, IEmployeeService service) =>
    Results.Ok(await service.SearchAsync(term)));

employees.MapGet("/filter", async (int minAge, int maxAge, IEmployeeService service) =>
    Results.Ok(await service.FilterByAgeAsync(minAge, maxAge)));

app.Run();

static async Task SeedIdentityAsync(IServiceProvider services, IConfiguration configuration)
{
    var adminUserName = configuration["Admin:UserName"];
    var adminEmail = configuration["Admin:Email"];
    var adminPassword = configuration["Admin:Password"];
    if (string.IsNullOrWhiteSpace(adminUserName) ||
        string.IsNullOrWhiteSpace(adminEmail) ||
        string.IsNullOrWhiteSpace(adminPassword))
    {
        throw new InvalidOperationException("Configure Admin:UserName, Admin:Email, and Admin:Password using user-secrets or another secure configuration provider.");
    }

    using var scope = services.CreateScope();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

    foreach (var roleName in new[] { "Admin", "User" })
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            var roleResult = await roleManager.CreateAsync(new IdentityRole(roleName));
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException($"Unable to seed the {roleName} role: {string.Join("; ", roleResult.Errors.Select(error => error.Description))}");
            }
        }
    }

    var admin = await userManager.FindByNameAsync(adminUserName);
    if (admin is null)
    {
        admin = new IdentityUser { UserName = adminUserName, Email = adminEmail, EmailConfirmed = true };
        var userResult = await userManager.CreateAsync(admin, adminPassword);
        if (!userResult.Succeeded)
        {
            throw new InvalidOperationException($"Unable to seed the default admin: {string.Join("; ", userResult.Errors.Select(error => error.Description))}");
        }
    }

    if (!await userManager.IsInRoleAsync(admin, "Admin"))
    {
        var roleResult = await userManager.AddToRoleAsync(admin, "Admin");
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException($"Unable to assign the Admin role: {string.Join("; ", roleResult.Errors.Select(error => error.Description))}");
        }
    }
}
