using AssociationAccounting.Application.Abstractions;
using AssociationAccounting.Application.Categories;
using AssociationAccounting.Application.Categorization;
using AssociationAccounting.Application.Export;
using AssociationAccounting.Application.Import;
using AssociationAccounting.Application.Reporting;
using AssociationAccounting.Application.Transactions;
using AssociationAccounting.Application.Years;
using AssociationAccounting.Domain.Categorization;
using Microsoft.Extensions.DependencyInjection;

namespace AssociationAccounting.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton(_ => CategorizationEngine.CreateDefault());
        services.AddScoped<AccountingYearService>();
        services.AddScoped<CategoryService>();
        services.AddScoped<BankImportService>();
        services.AddScoped<CategorizationService>();
        services.AddScoped<RuleService>();
        services.AddScoped<TransactionService>();
        services.AddScoped<ReportService>();
        services.AddScoped<AnnualReportService>();
        return services;
    }
}
