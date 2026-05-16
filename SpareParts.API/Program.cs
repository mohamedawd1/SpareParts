
// ============================================================
// SpareParts.API/Program.cs
// ============================================================
using Microsoft.EntityFrameworkCore;
using SpareParts.Infrastructure.Data;
using SpareParts.Infrastructure.Repositories;
using SpareParts.Infrastructure.Repositories.Interfaces;


var builder = WebApplication.CreateBuilder(args);

// ── Database ─────────────────────────────────────────────────
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ── Repositories ─────────────────────────────────────────────
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

// ── Services ─────────────────────────────────────────────────


// ── CORS (allow frontend on any local port) ───────────────────
builder.Services.AddCors(opt => opt.AddPolicy("FrontendPolicy", p =>
    p.WithOrigins(
        "http://127.0.0.1:5500",
        "http://localhost:5500",
        "http://localhost:3000"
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
    db.Database.Migrate();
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
