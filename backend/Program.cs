using backend.NewFolder;
using backend.Service.Massege;
using backend.Service.NewFolder1;
using backend.Service.User;
using backend.NewFolder; // ?? make sure ye add ho
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// -----------------------------------------------------
// Add Services
// -----------------------------------------------------
builder.Services.AddControllers();

// ? Add SignalR Service
builder.Services.AddSignalR();

// ? CORS Policy Add Karo
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularApp",
        policy =>
        {
            policy.WithOrigins("http://localhost:4200") // Angular app ka URL
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials() // ?? for SignalR, required
            .WithExposedHeaders("*");
        });
});

// User Services
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IFriendService, FriendService>();
builder.Services.AddScoped<IMessageService, MessageService>();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Auth API",
        Version = "v1"
    });
});

// -----------------------------------------------------
// Build App
// -----------------------------------------------------
var app = builder.Build();

// -----------------------------------------------------
// Middleware
// -----------------------------------------------------
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// ? CORS enable karo — order matter karta hai
app.UseCors("AllowAngularApp");

app.UseAuthorization();

// ? SignalR Hub Map Karo
app.MapHub<ChatHub>("/chatHub");

app.MapControllers();

app.Run();
