using Intercon.Application.Extensions;
using Intercon.Application.FilesManagement;
using Intercon.Infrastructure.Extensions;
using Intercon.Presentation.Extensions;
using Intercon.Presentation.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
    options.Limits.MaxRequestBodySize = ImageUploadRules.MaxRequestBytes);

builder.Services
    .AddInfrastructure(builder.Configuration)
    .AddApplication()
    .AddPresentation(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.EnsureDatabaseCreated();
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (args.Contains("--migrate"))
{
    app.EnsureDatabaseCreated();
    return;
}

if (!app.Environment.IsDevelopment())
{
    ProxyConfiguration.ValidateSigningKey(app.Configuration);
}

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseMiddleware<SecurityHeadersMiddleware>();

var uploads = Path.Combine(AppContext.BaseDirectory, "uploads");
Directory.CreateDirectory(uploads);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(uploads),
    RequestPath = "/uploads",
    // Uploaded files get a new GUID name each time, so they never change.
    OnPrepareResponse = ctx =>
    {
        var headers = ctx.Context.Response.Headers;
        headers.CacheControl = "public, max-age=31536000, immutable";
        headers.XContentTypeOptions = "nosniff";
        headers.ContentDisposition = "inline";
        headers.ContentSecurityPolicy = "default-src 'none'; sandbox";
    }
});
app.MapGet("/health", async (Intercon.Infrastructure.Persistence.InterconDbContext db) =>
    await db.Database.CanConnectAsync() ? Results.Ok(new { status = "ok" }) : Results.StatusCode(503));

app.MapVersion(app.Environment.EnvironmentName);

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseRouting();

app.UseRateLimiter();

if (ProxyConfiguration.AllowedCorsOrigins(app.Configuration).Length > 0)
{
    app.UseCors();
}

app.UseMiddleware<CsrfProtectionMiddleware>();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();
