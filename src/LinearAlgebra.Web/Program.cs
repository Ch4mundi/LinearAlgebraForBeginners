using LinearAlgebra.Web;
using LinearAlgebra.Web.Client.Localization;
using LinearAlgebra.Web.Components;
using LinearAlgebra.Web.Localization;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Find wrong service registrations at startup, on the server too and not only during development.
builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});

builder.Services.AddOptions<SiteOptions>()
    .Bind(builder.Configuration)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddRazorComponents()
    .AddInteractiveWebAssemblyComponents();

var app = builder.Build();

// First remove "/LinearAlgebra" from the address, then look for the page. ASP.NET Core 10 also finds the
// pages without the explicit UseRouting(), but only because UsePathBase() repeats the routing itself.
app.UsePathBase(app.Services.GetRequiredService<IOptions<SiteOptions>>().Value.PathBase);
app.UseRouting();

if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAntiforgery();

app.MapStaticAssets();

// The bare address has no language yet, so the browser's preferred one decides.
app.MapGet("/", (HttpContext context) =>
{
    // Caches must keep one answer per language list, not one for everybody.
    context.Response.Headers.Vary = "Accept-Language";
    return Results.Redirect($"{context.Request.PathBase}/{PageAddress.PreferredLanguage(context.Request).Code()}");
});

app.MapRazorComponents<App>()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(LinearAlgebra.Web.Client._Imports).Assembly);

app.Run();
