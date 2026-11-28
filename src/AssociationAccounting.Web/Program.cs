using AssociationAccounting.Application;
using AssociationAccounting.Application.Export;
using AssociationAccounting.Infrastructure;
using AssociationAccounting.Web.Components;
using AssociationAccounting.Web.State;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Accounting")
	?? throw new InvalidOperationException("Connection string 'Accounting' mangler.");

builder.Services.AddRazorComponents()
	.AddInteractiveServerComponents();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);
builder.Services.AddSingleton(builder.Configuration.GetSection("Export").Get<ExportOptions>() ?? new ExportOptions());
builder.Services.AddScoped<SelectedYearState>();

var app = builder.Build();

await AssociationAccounting.Infrastructure.DependencyInjection.MigrateAndSeedAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
	app.UseExceptionHandler("/Error", createScopeForErrors: true);
	app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
if (!app.Configuration.GetValue<bool>("DisableHttpsRedirection"))
{
	app.UseHttpsRedirection();
}

app.UseAntiforgery();

app.MapStaticAssets();
app.MapGet("/export/{yearId:int}", async (int yearId, AnnualReportService service, CancellationToken ct) =>
{
	var data = await service.BuildAsync(yearId, ct);
	var bytes = await service.ExportAsync(yearId, ct);
	var suffix = data.IsFinal ? "" : "_FORELOEBIG";
	return Results.File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Regnskab_{data.Year}{suffix}.xlsx");
});
app.MapRazorComponents<App>()
	.AddInteractiveServerRenderMode();

app.Run();
