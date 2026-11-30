using Intercon.Application.Extensions;
using Intercon.Infrastructure.Extensions;
using Intercon.Presentation.Extensions;
using Intercon.Presentation.Middleware;

var builder = WebApplication.CreateBuilder(args);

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

var uploads = Path.Combine(AppContext.BaseDirectory, "uploads");
Directory.CreateDirectory(uploads);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(uploads),
    RequestPath = "/uploads",
    // Uploaded files get a new GUID name each time, so they never change.
    OnPrepareResponse = ctx =>
        ctx.Context.Response.Headers.CacheControl = "public, max-age=31536000, immutable"
});
app.MapGet("/health", async (Intercon.Infrastructure.Persistence.InterconDbContext db) =>
    await db.Database.CanConnectAsync() ? Results.Ok(new { status = "ok" }) : Results.StatusCode(503));

app.MapVersion(app.Environment.EnvironmentName);

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseRouting();

app.UseCors("AllowAll");

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();
