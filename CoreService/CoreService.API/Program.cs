using CoreService.Infrastructure;
using CoreService.Application;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddApplication();

// Libera requisições do frontend (React Native Web / Expo) em desenvolvimento
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();


app.UseHttpsRedirection();
app.UseCors("AllowFrontend");
app.MapControllers();

app.Run();