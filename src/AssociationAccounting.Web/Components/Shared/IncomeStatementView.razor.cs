using AssociationAccounting.Domain.Reporting;
using Microsoft.AspNetCore.Components;

namespace AssociationAccounting.Web.Components.Shared;

public partial class IncomeStatementView
{
    [Parameter] public IncomeStatement? Statement { get; set; }
    [Parameter] public bool ShowBudget { get; set; }
    [Parameter] public int? SelectedCategoryId { get; set; }
    [Parameter] public EventCallback<int> OnCategoryClick { get; set; }
}
