using Microsoft.EntityFrameworkCore;
using TodoApi;
using TodoApi.Data;

var builder = WebApplication.CreateBuilder(args);

// The options are the same for every request, so they are created only once.
builder.Services.AddDbContext<TodoDbContext>(
    options => options.UseNpgsql(builder.Configuration.GetConnectionString("Todo")),
    optionsLifetime: ServiceLifetime.Singleton);
builder.Services.AddMemoryCache();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpClient<INotificationSender, HttpNotificationSender>();
builder.Services.AddControllers();

var app = builder.Build();

app.MapControllers();

app.Run();
