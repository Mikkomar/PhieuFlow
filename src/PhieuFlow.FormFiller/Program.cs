using Serilog;
using PhieuFlow.FormFiller;
using PhieuFlow.FormFiller.Components;
using PhieuFlow.Hub.Contracts.Submissions;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// The Hub, Keycloak and RabbitMQ, or the in-memory stand-ins when UseDemoMode is true.
builder.AddFormFillerIntegrations();

// The submission is published without waiting for a result, so FillPage must check it
// against each question's constraints first. The Hub consumer runs the same validator.
builder.Services.AddSingleton<SubmissionAnswersValidator>();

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
