using AssociationAccounting.Application.Years;

namespace AssociationAccounting.Web.State;

/// <summary>Holds the accounting year selected by the user for the current circuit.</summary>
public sealed class SelectedYearState(AccountingYearService years)
{
    public YearSummary? Current { get; private set; }

    public IReadOnlyList<YearSummary> Years { get; private set; } = [];

    public event Action? Changed;

    public async Task EnsureLoadedAsync()
    {
        if (Years.Count == 0)
        {
            await RefreshAsync();
        }
    }

    public async Task RefreshAsync()
    {
        Years = await years.GetYearsAsync();
        Current = Years.FirstOrDefault(y => y.Id == Current?.Id) ?? Years.FirstOrDefault();
        Changed?.Invoke();
    }

    public void Select(int id)
    {
        Current = Years.FirstOrDefault(y => y.Id == id) ?? Current;
        Changed?.Invoke();
    }
}
