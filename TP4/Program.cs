using Microsoft.EntityFrameworkCore;
using tp.Data;
using tp.Repositories;
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// deux bases PostgreSQL : catalogue (films, genres) et location (clients, locations)
builder.Services.AddDbContext<CatalogueDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddDbContext<RentalDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection2")));

// I.2 : repository générique (TContext = la base de l'entité, cf. Q1) + Unit of Work (Q2)
builder.Services.AddScoped(typeof(IGenericRepository<,>), typeof(GenericRepository<,>));
builder.Services.AddScoped(typeof(IUnitOfWork<>), typeof(UnitOfWork<>));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
