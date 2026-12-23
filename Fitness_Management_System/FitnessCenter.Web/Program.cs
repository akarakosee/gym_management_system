using FitnessCenter.Web.Services;
using FitnessCenter.Web.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// Veritabanı bağlantısını yapılandırıyorum
builder.Services.AddDbContext<FitnessDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Servislerin kaydı
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<AppointmentService>();
builder.Services.AddScoped<TrainerService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<ServiceService>();
builder.Services.AddScoped<GymService>();
builder.Services.AddSingleton<FitnessCenter.Web.Helpers.GroqApiClient>();
builder.Services.AddSingleton<FitnessCenter.Web.Helpers.PollinationsClient>();
builder.Services.AddScoped<AIService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<FitnessDbContext>();
    var environment = scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
    await DataSeeder.SeedFromJsonAsync(context, environment);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// app.UseHttpsRedirection(); // HTTP üzerinde çalışırken devre dışı
app.UseStaticFiles();

app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
