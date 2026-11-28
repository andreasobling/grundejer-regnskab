using AssociationAccounting.Application.Reporting;
using AssociationAccounting.Application.Years;
using AssociationAccounting.Domain;
using AssociationAccounting.Domain.Reporting;
using AssociationAccounting.Web.Components.Shared;
using Microsoft.AspNetCore.Components;

namespace AssociationAccounting.Web.Components.Pages;

public partial class BalancePage : YearPageBase
{
    [Inject] private ReportService Reports { get; set; } = default!;
    [Inject] private AccountingYearService Years { get; set; } = default!;

    private BankReconciliation? Reconciliation { get; set; }
    private BalanceSheet? BalanceSheetData { get; set; }
    private BalanceSheet? Balance => BalanceSheetData;
    private IReadOnlyList<ClosingIssue>? Issues { get; set; }
    private decimal? SuggestedOpening { get; set; }
    private string? OpeningText { get; set; }
    private string? ClosingText { get; set; }
    private bool ConfirmReopen { get; set; }

    private bool IsOpen => YearState.Current?.Status == YearStatus.Open;

    protected override async Task LoadAsync()
    {
        Reconciliation = await Reports.GetReconciliationAsync(YearId!.Value);
        BalanceSheetData = await Reports.GetBalanceSheetAsync(YearId.Value);
        SuggestedOpening = await Years.SuggestOpeningBalanceAsync(YearState.Current!.Year);
        OpeningText = Format.Amount(Reconciliation.OpeningBalance);
        ClosingText = Reconciliation.RegisteredClosingBalance is null ? "" : Format.Amount(Reconciliation.RegisteredClosingBalance);
        Issues = null;
        ConfirmReopen = false;
    }

    private void UseSuggestion() => OpeningText = Format.Amount(SuggestedOpening);

    private Task SaveBalancesAsync() => RunAsync(async () =>
    {
        if (!Format.TryParseAmount(OpeningText, out var opening))
        {
            throw new DomainException("Ugyldig primobeholdning.");
        }

        decimal? closing = null;
        if (!string.IsNullOrWhiteSpace(ClosingText))
        {
            if (!Format.TryParseAmount(ClosingText, out var c)) throw new DomainException("Ugyldig ultimobeholdning.");
            closing = c;
        }

        await Years.UpdateBalancesAsync(YearId!.Value, opening, closing);
        await YearState.RefreshAsync();
    }, "Beholdningerne er gemt.");

    private async Task CheckClosingAsync() => Issues = await Years.GetClosingIssuesAsync(YearId!.Value);

    private Task CloseYearAsync() => RunAsync(async () =>
    {
        Issues = await Years.CloseAsync(YearId!.Value);
        if (Issues.Count == 0)
        {
            await YearState.RefreshAsync();
        }
    }, "RegnskabsÃ¥ret er afsluttet.");

    private Task ReopenAsync() => RunAsync(async () =>
    {
        await Years.ReopenAsync(YearId!.Value, ConfirmReopen);
        await YearState.RefreshAsync();
    }, "RegnskabsÃ¥ret er genÃ¥bnet.");
}
