using AssociationAccounting.Application.Categories;
using AssociationAccounting.Application.Categorization;
using AssociationAccounting.Application.Years;
using AssociationAccounting.Domain;
using AssociationAccounting.Web.Components.Shared;
using Microsoft.AspNetCore.Components;

namespace AssociationAccounting.Web.Components.Pages;

public partial class Settings : YearPageBase
{
    [Inject] private AccountingYearService Years { get; set; } = default!;
    [Inject] private CategoryService CategoryService { get; set; } = default!;
    [Inject] private RuleService RuleService { get; set; } = default!;

    public sealed class CategoryRow(AccountingCategory category, string budgetText)
    {
        public AccountingCategory Category { get; } = category;
        public string BudgetText { get; set; } = budgetText;
    }

    private string Tab { get; set; } = "years";
    private int NewYear { get; set; } = DateTime.Today.Year;
    private string? NewOpeningText { get; set; }
    private string? FeeText { get; set; }
    private string? PostageText { get; set; }
    private string? ReminderText { get; set; }
    private List<CategoryRow> CategoryRows { get; set; } = [];
    private List<CategorizationRule> Rules { get; set; } = [];
    private string? NewRuleText { get; set; }
    private string NewRuleDirection { get; set; } = "";
    private int NewRuleCategoryId { get; set; }
    private int NewRulePriority { get; set; } = 10;

    private bool IsOpen => YearState.Current?.Status == YearStatus.Open;

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        if (YearId is null)
        {
            await LoadCategoriesAndRulesAsync(null);
        }

        await SuggestOpeningAsync();
    }

    protected override async Task LoadAsync()
    {
        var year = await Years.GetAsync(YearId!.Value);
        FeeText = Format.Amount(year?.Settings?.MembershipFee ?? 0);
        PostageText = Format.Amount(year?.Settings?.PostageFee ?? 0);
        ReminderText = Format.Amount(year?.Settings?.ReminderFee ?? 0);
        NewYear = Math.Max(NewYear, (YearState.Years.Count == 0 ? DateTime.Today.Year : YearState.Years.Max(y => y.Year) + 1));
        await LoadCategoriesAndRulesAsync(YearId);
    }

    private async Task LoadCategoriesAndRulesAsync(int? yearId)
    {
        var categories = await CategoryService.GetAllAsync();
        var budgets = yearId is null ? [] : await CategoryService.GetBudgetsAsync(yearId.Value);
        CategoryRows = categories
            .Select(c => new CategoryRow(c, budgets.TryGetValue(c.Id, out var b) ? Format.Amount(b) : ""))
            .ToList();
        Rules = await RuleService.GetAllAsync();
    }

    private async Task SuggestOpeningAsync()
    {
        var suggestion = await Years.SuggestOpeningBalanceAsync(NewYear);
        NewOpeningText = suggestion is null ? null : Format.Amount(suggestion);
    }

    private Task CreateYearAsync() => RunAsync(async () =>
    {
        decimal? opening = null;
        if (!string.IsNullOrWhiteSpace(NewOpeningText))
        {
            if (!Format.TryParseAmount(NewOpeningText, out var o)) throw new DomainException("Ugyldig primobeholdning.");
            opening = o;
        }

        var created = await Years.CreateAsync(NewYear, opening);
        await YearState.RefreshAsync();
        YearState.Select(created.Id);
    }, $"Regnskabsåret er oprettet. Kontrollér kontingentsatserne.");

    private Task SaveRatesAsync() => RunAsync(async () =>
    {
        if (!Format.TryParseAmount(FeeText, out var fee) || !Format.TryParseAmount(PostageText, out var postage)
            || !Format.TryParseAmount(ReminderText, out var reminder))
        {
            throw new DomainException("Ugyldige satser.");
        }

        await Years.UpdateSettingsAsync(YearId!.Value, fee, postage, reminder);
    }, "Satserne er gemt.");

    private void AddCategory() => CategoryRows.Add(new CategoryRow(new AccountingCategory
    {
        AccountNumber = CategoryRows.Count == 0 ? 1000 : CategoryRows.Max(c => c.Category.AccountNumber) + 1,
        DisplayOrder = CategoryRows.Count == 0 ? 10 : CategoryRows.Max(c => c.Category.DisplayOrder) + 10,
        CategoryType = CategoryType.Expense
    }, ""));

    private Task SaveCategoryAsync(CategoryRow row) => RunAsync(async () =>
    {
        var saved = await CategoryService.SaveAsync(row.Category);
        if (YearId is not null && IsOpen)
        {
            decimal? budget = null;
            if (!string.IsNullOrWhiteSpace(row.BudgetText))
            {
                if (!Format.TryParseAmount(row.BudgetText, out var b)) throw new DomainException("Ugyldigt budget.");
                budget = b;
            }

            await CategoryService.SetBudgetAsync(YearId.Value, saved.Id, budget);
        }

        await LoadCategoriesAndRulesAsync(YearId);
    }, "Kategorien er gemt.");

    private Task CreateRuleAsync() => RunAsync(async () =>
    {
        bool? incoming = NewRuleDirection switch { "in" => true, "out" => false, _ => null };
        var membership = NewRuleCategoryId == 0;
        await RuleService.SaveAsync(new RuleInput(0, NewRuleText ?? "", NewRuleText ?? "", null, membership ? true : incoming,
            membership, NewRulePriority, true, membership ? [] : [new RuleLineInput(NewRuleCategoryId, null)]));
        NewRuleText = null;
        Rules = await RuleService.GetAllAsync();
    }, "Reglen er oprettet.");

    private Task DeleteRuleAsync(int id) => RunAsync(async () =>
    {
        await RuleService.DeleteAsync(id);
        Rules = await RuleService.GetAllAsync();
    });

    private string CategoryName(int id) => CategoryRows.FirstOrDefault(c => c.Category.Id == id)?.Category.Name ?? $"#{id}";

    private static string RoleName(CategoryRole r) => r switch
    {
        CategoryRole.MembershipFee => "Kontingent",
        CategoryRole.Postage => "Porto",
        CategoryRole.ReminderFee => "Rykkergebyr",
        _ => "–"
    };
}
