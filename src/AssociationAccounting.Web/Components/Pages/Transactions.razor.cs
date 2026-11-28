using AssociationAccounting.Application.Categories;
using AssociationAccounting.Application.Categorization;
using AssociationAccounting.Application.Reporting;
using AssociationAccounting.Application.Transactions;
using AssociationAccounting.Domain;
using AssociationAccounting.Domain.Reporting;
using AssociationAccounting.Web.Components.Shared;
using Microsoft.AspNetCore.Components;

namespace AssociationAccounting.Web.Components.Pages;

public partial class Transactions : YearPageBase
{
    [Inject] private TransactionService TransactionService { get; set; } = default!;
    [Inject] private CategoryService CategoryService { get; set; } = default!;
    [Inject] private CategorizationService CategorizationService { get; set; } = default!;
    [Inject] private RuleService RuleService { get; set; } = default!;
    [Inject] private ReportService Reports { get; set; } = default!;

    [SupplyParameterFromQuery(Name = "handling")] private int? NeedsActionQuery { get; set; }
    [SupplyParameterFromQuery(Name = "kategori")] private int? CategoryQuery { get; set; }

    private List<TransactionListItem> Items { get; set; } = [];
    private List<AccountingCategory> Categories { get; set; } = [];
    private IncomeStatement? Statement { get; set; }
    private AllocationEditor? Editor { get; set; }

    private DateOnly? FilterFrom { get; set; }
    private DateOnly? FilterTo { get; set; }
    private int FilterCategoryId { get; set; }
    private string FilterStatus { get; set; } = "";
    private string? FilterSearch { get; set; }
    private bool FilterNeedsAction { get; set; }
    private bool FilterMissingVoucher { get; set; }

    private string _sort = "date";
    private bool _desc;

    private bool ShowRuleForm { get; set; }
    private string? RuleText { get; set; }
    private bool RuleIsMembership { get; set; }

    private bool IsOpen => YearState.Current?.Status == YearStatus.Open;

    protected override void OnParametersSet()
    {
        FilterNeedsAction = NeedsActionQuery == 1;
        FilterCategoryId = CategoryQuery ?? 0;
    }

    protected override async Task LoadAsync()
    {
        Categories = await CategoryService.GetAllAsync();
        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        if (YearId is null) return;
        var filter = new TransactionFilter(
            FilterFrom, FilterTo,
            FilterCategoryId == 0 ? null : FilterCategoryId,
            Enum.TryParse<CategorizationStatus>(FilterStatus, out var s) ? s : null,
            FilterSearch, FilterNeedsAction, FilterMissingVoucher);
        Items = await TransactionService.GetListAsync(YearId.Value, filter);
        Statement = await Reports.GetIncomeStatementAsync(YearId.Value);
        if (Editor is not null && Items.All(i => i.Id != Editor.Id))
        {
            Editor = null;
        }
    }

    private IEnumerable<TransactionListItem> Sorted
    {
        get
        {
            Func<TransactionListItem, object?> key = _sort switch
            {
                "text" => i => i.Description,
                "amount" => i => i.Amount,
                "cat" => i => i.Categories,
                "status" => i => i.Status,
                "conf" => i => i.Confidence,
                "voucher" => i => i.VoucherNumber,
                "diff" => i => i.Difference,
                _ => i => i.Date
            };
            return _desc ? Items.OrderByDescending(key) : Items.OrderBy(key);
        }
    }

    private void SortBy(string column)
    {
        _desc = _sort == column && !_desc;
        _sort = column;
    }

    private string SortMark(string column) => _sort != column ? "" : _desc ? "▼" : "▲";

    private async Task SelectAsync(int id)
    {
        var t = await TransactionService.GetAsync(id);
        Editor = t is null ? null : new AllocationEditor(t);
        ShowRuleForm = false;
        RuleText = t is null ? null : TextNormalizer.Key(t.Description);
        RuleIsMembership = false;
    }

    private async Task SaveAsync(bool approve)
    {
        if (Editor is null) return;
        if (!Editor.TryBuild(out var lines, out var parseError))
        {
            Error = parseError;
            return;
        }

        var id = Editor.Id;
        await RunAsync(async () =>
        {
            await TransactionService.UpdateAsync(new TransactionUpdate(id, lines, Editor.VoucherNumber, Editor.Comment, approve));
            await ReloadAsync();
            await SelectAsync(id);
        }, approve ? "Posteringen er gemt og godkendt." : "Posteringen er gemt.");
    }

    private Task UnapproveAsync() => RunAsync(async () =>
    {
        var id = Editor!.Id;
        await TransactionService.UnapproveAsync(id);
        await ReloadAsync();
        await SelectAsync(id);
    });

    private Task AutoCategorizeAsync() => RunAsync(async () =>
    {
        var count = await CategorizationService.CategorizeYearAsync(YearId!.Value);
        await ReloadAsync();
        Message = $"{count} ikke-godkendte posteringer er analyseret. Godkendte posteringer er ikke ændret.";
    });

    private Task SaveRuleAsync() => RunAsync(async () =>
    {
        if (Editor is null || !Editor.TryBuild(out var lines, out var err))
        {
            throw new DomainException("Fordelingen er ugyldig.");
        }

        var sign = Math.Sign(Editor.Transaction.Amount);
        var ruleLines = lines.Count == 1
            ? [new RuleLineInput(lines[0].CategoryId, null)]
            : lines.Select((l, i) => new RuleLineInput(l.CategoryId, i == 0 ? null : Math.Abs(l.Amount))).ToList();
        await RuleService.SaveAsync(new RuleInput(0, RuleText ?? "", RuleText ?? "", null,
            sign == 0 ? null : sign > 0, RuleIsMembership, 10, true, ruleLines));
        ShowRuleForm = false;
    }, "Reglen er oprettet og bruges ved næste automatiske kategorisering.");

    private async Task FilterOnCategoryAsync(int categoryId)
    {
        FilterCategoryId = FilterCategoryId == categoryId ? 0 : categoryId;
        await ReloadAsync();
    }
}
