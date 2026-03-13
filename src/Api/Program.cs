using RagSystem.Application;
using RagSystem.Infrastructure;
using RagSystem.Api.Middleware;

var builder = WebApplication.CreateBuilder(args);

// ── Services ──────────────────────────────────────────────────────────────────
builder.Services.AddControllers()
    .AddJsonOptions(opts =>
    {
        opts.JsonSerializerOptions.PropertyNamingPolicy =
            System.Text.Json.JsonNamingPolicy.CamelCase;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title       = "AI Codebase Assistant API",
        Version     = "v1",
        Description = "RAG-powered assistant for querying and understanding codebases."
    });
});

// Application + Infrastructure layers
builder.Services.AddApplication(builder.Configuration);
builder.Services.AddInfrastructure(builder.Configuration);

// Global exception handler middleware
builder.Services.AddTransient<ExceptionHandlingMiddleware>();

// CORS — permissive for development; restrict in production via config
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader());
});

// ── Build ──────────────────────────────────────────────────────────────────────
var app = builder.Build();

// ── Middleware pipeline ───────────────────────────────────────────────────────
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "AI Codebase Assistant v1");
        c.RoutePrefix = "swagger";
    });
}

app.UseStaticFiles();   // Serves wwwroot/index.html
app.UseCors();
app.UseAuthorization();
app.MapControllers();

// Fallback to the SPA shell for non-API routes
app.MapFallbackToFile("index.html");

app.Run();

