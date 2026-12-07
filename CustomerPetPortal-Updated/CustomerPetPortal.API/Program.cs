using System.Text.Json.Serialization;
using CustomerPetPortal.API.Application.Options;
using CustomerPetPortal.API.Application.Services;
using CustomerPetPortal.API.Data;
using CustomerPetPortal.API.Domain.Entities;
using CustomerPetPortal.API.Middleware;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<PetInsuranceOptions>(
    builder.Configuration.GetSection(PetInsuranceOptions.SectionName));

var rawConnectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(rawConnectionString))
    rawConnectionString = Environment.GetEnvironmentVariable("SUPABASE_CONNECTION_STRING") ?? string.Empty;

var connectionString = rawConnectionString;
if (!string.IsNullOrWhiteSpace(rawConnectionString))
{
    var csBuilder = new NpgsqlConnectionStringBuilder(rawConnectionString)
    {
        KeepAlive = 30,
        NoResetOnClose = true,
        Timeout = 30,
        CommandTimeout = 60,
        MaxAutoPrepare = 0
    };
    connectionString = csBuilder.ConnectionString;
}

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString, npgsql =>
    {
        npgsql.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(10),
            errorCodesToAdd: null);
        npgsql.CommandTimeout(60);
    }));

builder.Services.AddScoped<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();
builder.Services.AddScoped<IPremiumCalculatorService, PremiumCalculatorService>();
builder.Services.AddScoped<IClaimCalculatorService, ClaimCalculatorService>();
builder.Services.AddScoped<ICustomerPortalService, CustomerPortalService>();
builder.Services.AddScoped<IQuoteService, QuoteService>();
builder.Services.AddScoped<IPolicyService, PolicyService>();
builder.Services.AddScoped<IClaimService, ClaimService>();
builder.Services.AddScoped<IExcelWorkbookService, ExcelWorkbookService>();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "CustomerPetPortal Unified API",
        Version = "v1",
        Description = "Enterprise Pet Insurance Portal API (Customer Portal, Pets, Quotes, Policies, Claims & Excel) backed by Supabase PostgreSQL."
    });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("PortalCors", policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHttpsRedirection();
}

app.UseCors("PortalCors");

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();
app.MapFallbackToFile("index.html");

app.Run();
