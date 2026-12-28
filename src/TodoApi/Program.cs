using Microsoft.EntityFrameworkCore;
using TodoApi;
using TodoApi.Data;
using TodoApi.Endpoints;

var builder = WebApplication.CreateBuilder(args);

// The options are the same for every request, so they are created only once.
builder.Services.AddDbContext<TodoDbContext>(
    options => options.UseNpgsql(builder.Configuration.GetConnectionString("Todo")),
    optionsLifetime: ServiceLifetime.Singleton);
builder.Services.AddMemoryCache();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpClient<INotificationSender, HttpNotificationSender>();
builder.Services.AddValidation();
builder.Services.AddProblemDetails();

// Invalid requests are answered by 400 also in development, where the default is an exception.
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);

var app = builder.Build();

// Gives a problem details body to errors without one, for example to a request with invalid JSON.
app.UseStatusCodePages();

app.MapLists();
app.MapItems();
app.MapTags();
app.MapComments();

app.Run();
