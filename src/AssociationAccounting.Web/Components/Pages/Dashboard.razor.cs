using AssociationAccounting.Application.Reporting;
using AssociationAccounting.Web.Components.Shared;
using Microsoft.AspNetCore.Components;

namespace AssociationAccounting.Web.Components.Pages;

public partial class Dashboard : YearPageBase
{
    [Inject] private ReportService Reports { get; set; } = default!;

    private DashboardData? Data { get; set; }

    protected override async Task LoadAsync() => Data = await Reports.GetDashboardAsync(YearId!.Value);
}
