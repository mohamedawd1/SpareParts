// ============================================================
// SpareParts.API/Program.cs — COMPLETE FIXED VERSION
// All services registered — no missing DI registrations
// ============================================================
using Microsoft.EntityFrameworkCore;
using SpareParts.Application.Services;
using SpareParts.Application.Services.Interfaces;
using SpareParts.Infrastructure.Data;
using SpareParts.Infrastructure.Repositories;
using SpareParts.Infrastructure.Repositories.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// ── Database ─────────────────────────────────────────────────
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sql => sql.CommandTimeout(120)
    ));

// ── Generic Repository ────────────────────────────────────────
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

// ── All Application Services ──────────────────────────────────
builder.Services.AddScoped<IPartsService, PartsService>();
builder.Services.AddScoped<ICustomersService, CustomersService>();
builder.Services.AddScoped<ISalesService, SalesService>();
builder.Services.AddScoped<ISuppliersService, SuppliersService>();
builder.Services.AddScoped<IWorkshopsService, WorkshopsService>();
builder.Services.AddScoped<IMachinesService, MachinesService>();
builder.Services.AddScoped<IDrawerService, DrawerService>();
builder.Services.AddScoped<IFuelService, FuelService>();
builder.Services.AddScoped<IReportsService, ReportsService>();
builder.Services.AddScoped<IReturnsService, ReturnsService>();
builder.Services.AddScoped<IAppointmentsService, AppointmentsService>(); // ← WAS MISSING

// ── Background Services ───────────────────────────────────────
builder.Services.AddHostedService<AutoBackupService>();

// ── CORS ──────────────────────────────────────────────────────
builder.Services.AddCors(opt => opt.AddPolicy("FrontendPolicy", p =>
    p.WithOrigins(
        "http://127.0.0.1:5500",
        "http://localhost:5500",
        "http://127.0.0.1:5501",
        "http://localhost:5501",
        "http://localhost:3000",
        "http://localhost:7054",
        "https://localhost:7054"
    )
    .AllowAnyHeader()
    .AllowAnyMethod()
));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// ── Auto-migrate on startup ───────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        db.Database.Migrate();
        logger.LogInformation("Database migration completed successfully.");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Database migration failed.");
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("FrontendPolicy");
app.MapControllers();
app.Run();