using Microsoft.EntityFrameworkCore;
using TodoApi;
using TodoApi.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<TodoDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Todo")));
builder.Services.AddMemoryCache();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpClient<INotificationSender, HttpNotificationSender>();
builder.Services.AddControllers();

var app = builder.Build();

app.MapControllers();

app.Run();
