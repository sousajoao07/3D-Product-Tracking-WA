using _3DTrackingProducts.Api.Data;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Diagnostics.EntityFrameworkCore;
using _3DTrackingProducts.Api.Settings;
using _3DTrackingProducts.Api.Models.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.OpenApi.Models;
using _3DTrackingProducts.Api.Extensions;
using _3DTrackingProducts.Api.Persistence.Repositories;
using _3DTrackingProducts.Api.Core.Repositories;
using _3DTrackingProducts.Api.Core;
using _3DTrackingProducts.Api.Persistence;
using Microsoft.AspNetCore.Hosting;
using AutoMapper;
using _3DTrackingProducts.Api.Hubs;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddPolicy(name: "MyPolicy",
                      policy =>
                      {
                          // SignalR's browser transports send credentials, and the spec forbids
                          // pairing that with AllowAnyOrigin - the hub handshake fails CORS. Echoing
                          // the caller's origin keeps the previous "any origin" behaviour while
                          // remaining a valid credentialed policy.
                          policy.AllowAnyHeader()
                                .AllowAnyMethod()
                                .SetIsOriginAllowed(_ => true)
                                .AllowCredentials();
                      });
});

// Add services to the container.
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));
var jwtSettings = builder.Configuration.GetSection("Jwt").Get<JwtSettings>();

builder.Services.AddSignalR();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Vuetify number fields post numeric values as strings, and the RSSI calibration fit can
        // legitimately produce NaN/Infinity (e.g. a degenerate fit from non-monotonic measurements) -
        // without this it throws mid-response instead of reporting the bad fit as data.
        options.JsonSerializerOptions.NumberHandling =
            System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
            | System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals;
    });

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentity<User, Role>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "3D Tracking Product API", Version = "v1" });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT containing userid claim",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
    });
    var security =
        new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Id = "Bearer",
                        Type = ReferenceType.SecurityScheme
                    },
                    UnresolvedReference = true
                },
                new List<string>()
            }
        };
    options.AddSecurityRequirement(security);
});

builder.Services.AddAuth(jwtSettings);
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddAutoMapper(AppDomain.CurrentDomain.GetAssemblies());

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
    app.UseSwagger();
    app.UseSwaggerUI();
}

//app.UseHttpsRedirection();

app.UseRouting();

app.UseCors("MyPolicy");

app.UseAuth();

app.UseEndpoints(endpoints =>
{
    endpoints.MapControllers();
    endpoints.MapHub<LogHub>("/loghub");
});

app.MapControllers();

app.Run();