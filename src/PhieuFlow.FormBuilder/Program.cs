using Serilog;
using PhieuFlow.FormBuilder;
using PhieuFlow.FormBuilder.Components;
using PhieuFlow.FormBuilder.Services;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// The Hub and Keycloak, or the in-memory stand-ins when UseDemoMode is true.
builder.AddFormBuilderIntegrations();

builder.Services.AddScoped<IFormsService, FormsService>();

var app = builder.Build();

app.UseSerilogRequestLogging();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS lifetime is 30 days. Change it for production. See https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapDefaultEndpoints();

app.Run();
