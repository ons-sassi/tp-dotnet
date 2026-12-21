using Microsoft.EntityFrameworkCore;
using tp.Data;
using tp.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------- Services ----------
builder.Services.AddControllersWithViews();

// base 1 : catalogue (films, genres)
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// base 2 : location (clients, abonnements, locations)
builder.Services.AddDbContext<RentalDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection2")));

// MongoClient est thread-safe -> une seule instance pour toute l'application
builder.Services.AddSingleton<MongoReviewService>();

// dépend des DbContext (scoped) -> doit être scoped lui aussi
builder.Services.AddScoped<RentalService>();

var app = builder.Build();

// ---------- Pipeline HTTP ----------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

// TP1 : route spécifique AVANT la route par défaut
// year = entier de 4 chiffres, month = 1..12 et optionnel
app.MapControllerRoute(
    name: "released",
    pattern: "Movie/released/{year:int:length(4)}/{month:int:range(1,12)?}",
    defaults: new { controller = "Movie", action = "ByRelease" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
