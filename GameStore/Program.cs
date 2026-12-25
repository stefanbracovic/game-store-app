using System.Security.Claims;
using System.Text;
using System.Text.Json;
using GameStore.Engine.Engine;
using GameStore.Engine.Engine.Outbox;
using GameStore.Engine.Engine.QueryPipeline;
using GameStore.Engine.Exporters;
using GameStore.Engine.Interfaces;
using GameStore.Logging;
using GameStore.Middleware;
using GameStore.Repository;
using GameStore.Repository.Interfaces;
using GameStore.Repository.Mongo;
using GameStore.Repository.Repository;
using GameStore.Repository.Seed;
using GameStore.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Net.Http.Headers;
using Microsoft.OpenApi.Models;
using MongoDB.Driver;
using Polly;
using Polly.Extensions.Http;
using QuestPDF.Infrastructure;

QuestPDF.Settings.License = LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

const string PermissionClaimType = "permission";

static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
{
    return HttpPolicyExtensions
        .HandleTransientHttpError()
        .WaitAndRetryAsync(
            3,
            retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));
}

builder.Logging.ClearProviders();
builder.Logging.AddProvider(new DailyFileLoggerProvider("Logs", "app"));
builder.Logging.AddConsole();
builder.Logging.AddProvider(new DailyFileLoggerProvider("Logs", "requests"));
builder.Logging.AddProvider(new DailyFileLoggerProvider("Logs", "exceptions"));

builder.Services.AddDbContext<GameStoreDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.Configure<MongoReadModelOptions>(
    builder.Configuration.GetSection("MongoReadModel"));

builder.Services.AddSingleton<IMongoClient>(_ =>
{
    var connectionString = builder.Configuration.GetConnectionString("MongoDb")
        ?? throw new InvalidOperationException("MongoDb connection string is missing.");

    return new MongoClient(connectionString);
});

builder.Services.AddScoped<IMongoReadDbContext, MongoReadDbContext>();
builder.Services.AddScoped<MongoReadModelInitializer>();

builder.Services.AddScoped<IGameFileService, DownloadGameFile>();
builder.Services.AddSingleton<IGameFileExporter, JsonGameFileExporter>();
builder.Services.AddSingleton(new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    WriteIndented = true,
});

builder.Services.AddScoped<IGameRepository, GameRepository>();
builder.Services.AddScoped<IGameEngine, GameEngine>();

builder.Services.AddScoped<IGenreRepository, GenreRepository>();
builder.Services.AddScoped<IGenreEngine, GenreEngine>();

builder.Services.AddScoped<IPlatformRepository, PlatformRepository>();
builder.Services.AddScoped<IPlatformEngine, PlatformEngine>();

builder.Services.AddScoped<IPublisherRepository, PublisherRepository>();
builder.Services.AddScoped<IPublisherEngine, PublisherEngine>();

builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IOrderEngine, OrderEngine>();

builder.Services.AddScoped<IPaymentEngine, PaymentEngine>();

builder.Services.AddScoped<ICommentRepository, CommentRepository>();
builder.Services.AddScoped<ICommentBanRepository, CommentBanRepository>();
builder.Services.AddScoped<ICommentEngine, CommentEngine>();

builder.Services.AddScoped<IGameQueryStep, GameFilteringStep>();
builder.Services.AddScoped<IGameQueryStep, GameSortingStep>();
builder.Services.AddScoped<GameQueryPipeline>();
builder.Services.AddScoped<IGamePaginationStep, GamePaginationStep>();

builder.Services.AddScoped<IMongoReadModelBackfillService, MongoReadModelBackfillService>();
builder.Services.AddScoped<IGameReadService, MongoGameReadService>();
builder.Services.AddScoped<ICommentReadService, MongoCommentReadService>();

builder.Services.AddScoped<IOutboxWriter, OutboxWriterRepository>();
builder.Services.AddScoped<IOutboxRepository, OutboxRepository>();
builder.Services.AddHostedService<OutboxProcessorWorker>();

builder.Services.AddScoped<ISyncHealthService, SyncHealthService>();

builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

builder.Services.AddScoped<IUserEngine, UserEngine>();
builder.Services.AddScoped<IRoleRepository, RoleRepository>();
builder.Services.AddScoped<IRoleEngine, RoleEngine>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IPermissionEngine, PermissionEngine>();
builder.Services.AddScoped<IPermissionRepository, PermissionRepository>();

builder.Services.AddTransient<IClaimsTransformation, DatabaseClaimsTransformation>();

builder.Services.AddScoped<DatabaseSeeder>();
builder.Services.AddScoped<BigDataSeeder>();

builder.Services.AddHttpClient<IAuthMicroserviceClient, AuthMicroserviceClient>(client =>
{
    var authBaseUrl = builder.Configuration["AuthService:BaseUrl"]
        ?? throw new InvalidOperationException("AuthService:BaseUrl is not configured.");

    client.BaseAddress = new Uri(authBaseUrl);
})
.AddPolicyHandler(GetRetryPolicy());

builder.Services.AddHttpClient<IPaymentMicroserviceClient, PaymentMicroserviceClient>(client =>
{
    var paymentBaseUrl = builder.Configuration["PaymentMicroservice:BaseUrl"]
        ?? throw new InvalidOperationException("PaymentMicroservice:BaseUrl is not configured.");

    client.BaseAddress = new Uri(paymentBaseUrl);
})
.AddPolicyHandler(GetRetryPolicy());

builder.Services.AddMemoryCache();

builder.Services.Configure<BlobStorageOptions>(
    builder.Configuration.GetSection("BlobStorage"));
builder.Services.AddSingleton<IImageStorageService, BlobImageStorageService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Default", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:8080",
                "http://localhost:5000",
                "https://localhost:7149",
                "https://localhost:5001")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var jwtKey = builder.Configuration["Jwt:Key"];
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];

if (string.IsNullOrWhiteSpace(jwtKey))
{
    throw new InvalidOperationException("Jwt:Key is not configured.");
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = false;
        options.SaveToken = true;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey)),
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role,
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var authHeader = context.Request.Headers[HeaderNames.Authorization].ToString();

                if (!string.IsNullOrWhiteSpace(authHeader))
                {
                    context.Token = authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                        ? authHeader["Bearer ".Length..].Trim()
                        : authHeader.Trim();
                }

                return Task.CompletedTask;
            },
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("CanViewGames", policy => policy.RequireClaim(PermissionClaimType, "ViewGame"))
    .AddPolicy("CanAddGame", policy => policy.RequireClaim(PermissionClaimType, "AddGame"))
    .AddPolicy("CanUpdateGame", policy => policy.RequireClaim(PermissionClaimType, "UpdateGame"))
    .AddPolicy("CanDeleteGame", policy => policy.RequireClaim(PermissionClaimType, "DeleteGame"))
    .AddPolicy("CanManageGames", policy => policy.RequireAssertion(context =>
        context.User.HasClaim(c => c.Type == PermissionClaimType && c.Value == "AddGame") ||
        context.User.HasClaim(c => c.Type == PermissionClaimType && c.Value == "UpdateGame") ||
        context.User.HasClaim(c => c.Type == PermissionClaimType && c.Value == "DeleteGame")))
    .AddPolicy("CanManageUsers", policy => policy.RequireClaim(PermissionClaimType, "ManageUsers"))
    .AddPolicy("CanManageRoles", policy => policy.RequireClaim(PermissionClaimType, "ManageRoles"))
    .AddPolicy("CanViewRoles", policy => policy.RequireClaim(PermissionClaimType, "ManageRoles"))
    .AddPolicy("CanEditOrders", policy => policy.RequireClaim(PermissionClaimType, "EditOrders"))
    .AddPolicy("CanShipOrders", policy => policy.RequireClaim(PermissionClaimType, "ShipPaidOrders"))
    .AddPolicy("CanManageComments", policy => policy.RequireClaim(PermissionClaimType, "ManageComments"))
    .AddPolicy("CanViewOrderHistory", policy => policy.RequireClaim(PermissionClaimType, "ViewOrderHistory"))
    .AddPolicy("CanViewDeletedGames", policy => policy.RequireClaim(PermissionClaimType, "ViewDeletedGames"));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "GameStore API",
        Version = "v1",
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter JWT token. Example: Bearer eyJhbGciOiJIUzI1NiIs...",
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer",
                },
            },
            Array.Empty<string>()
        },
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<GameStoreDbContext>();

    await db.Database.EnsureCreatedAsync();

    var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
    await seeder.SeedAsync();

    var bigDataSeeder = scope.ServiceProvider.GetRequiredService<BigDataSeeder>();
    await bigDataSeeder.SeedAsync(
        builder.Configuration.GetValue("BigDataSeed:GameCount", 100_000));

    var mongoOptions = scope.ServiceProvider
        .GetRequiredService<IOptions<MongoReadModelOptions>>()
        .Value;

    if (mongoOptions.Enabled)
    {
        var initializer = scope.ServiceProvider.GetRequiredService<MongoReadModelInitializer>();
        await initializer.InitializeAsync();

        var backfill = scope.ServiceProvider
            .GetRequiredService<IMongoReadModelBackfillService>();

        await backfill.RunInitialSyncAsync();
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "GameStore API V1");
    });
}

app.UseMiddleware<ErrorHandlingMiddleware>();

app.UseHttpsRedirection();

app.UseRouting();

app.UseCors("Default");

app.UseAuthentication();
app.UseAuthorization();

app.UseRequestLogging();

app.MapControllers();

await app.RunAsync();