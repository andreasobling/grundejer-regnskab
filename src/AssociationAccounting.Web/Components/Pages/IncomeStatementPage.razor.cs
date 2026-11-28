using AssociationAccounting.Application.Reporting;
using AssociationAccounting.Domain.Reporting;
using AssociationAccounting.Web.Components.Shared;
using Microsoft.AspNetCore.Components;

namespace AssociationAccounting.Web.Components.Pages;

public partial class IncomeStatementPage : YearPageBase
{
    [Inject] private ReportService Reports { get; set; } = default!;

    private IncomeStatement? Statement { get; set; }
    private List<DrillDownLine>? Lines { get; set; }
    private int? SelectedCategoryId { get; set; }
    private string? SelectedCategoryName { get; set; }

    protected override async Task LoadAsync()
    {
        Statement = await Reports.GetIncomeStatementAsync(YearId!.Value);
        Lines = null;
        SelectedCategoryId = null;
    }

    private async Task ShowCategoryAsync(int categoryId)
    {
        SelectedCategoryId = categoryId;
        SelectedCategoryName = Statement?.Income.Concat(Statement.Expenses).Concat(Statement.Liabilities)
            .FirstOrDefault(l => l.Category.Id == categoryId)?.Category.Name;
        Lines = await Reports.GetCategoryLinesAsync(YearId!.Value, categoryId);
    }
}
