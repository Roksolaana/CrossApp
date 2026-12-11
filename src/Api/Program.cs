using System.Text.Encodings.Web;
using System.Text.Json;
using Api.Contracts;
using Api.Endpoints;
using Api.Errors;
using Api.Validators;
using Core.Abstractions;
using FluentValidation;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    o.SerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
});

builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);

var rawConnection = builder.Configuration.GetConnectionString("AppDb") ?? "Data Source=data/app.db";
var connection = new SqliteConnectionStringBuilder(rawConnection);
if (!Path.IsPathRooted(connection.DataSource))
{
    var fullPath = Path.Combine(builder.Environment.ContentRootPath, connection.DataSource);
    Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
    connection.DataSource = fullPath;
}

var webOrigin = builder.Configuration["Cors:WebOrigin"] ?? "http://localhost:5090";

builder.Services.AddOpenApi();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<IValidator<SaveProductRequest>, SaveProductRequestValidator>();
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(connection.ConnectionString));
builder.Services.AddScoped<ICatalogStore, EfCatalogStore>();
builder.Services.AddCors(o => o.AddPolicy("web", p => p
    .WithOrigins(webOrigin)
    .AllowAnyHeader()
    .AllowAnyMethod()));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors("web");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapProducts();

app.Run();

public partial class Program;
