using AssociationAccounting.Application.Abstractions;
using AssociationAccounting.Application.Export;
using AssociationAccounting.Application.Import;
using AssociationAccounting.Infrastructure.Excel;
using AssociationAccounting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AssociationAccounting.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AccountingDbContext>(o => o.UseNpgsql(connectionString));
        services.AddScoped<IAccountingDbContext>(sp => sp.GetRequiredService<AccountingDbContext>());
        services.AddSingleton<IBankFileReader, ClosedXmlBankFileReader>();
        services.AddSingleton<IAnnualReportExporter, ClosedXmlAnnualReportExporter>();
        return services;
    }

    /// <summary>Applies pending migrations (creates the database on first start) and seeds default categories.</summary>
    public static async Task MigrateAndSeedAsync(IServiceProvider services, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountingDbContext>();
        await db.Database.MigrateAsync(ct);
        await CategorySeeder.SeedAsync(db, ct);
    }
}
