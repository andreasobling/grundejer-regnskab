using AssociationAccounting.Web.State;
using Microsoft.AspNetCore.Components;

namespace AssociationAccounting.Web.Components.Shared;

/// <summary>Base for pages that depend on the selected accounting year. Reloads when the year changes.</summary>
public abstract class YearPageBase : ComponentBase, IDisposable
{
    [Inject] protected SelectedYearState YearState { get; set; } = default!;

    protected string? Error { get; set; }
    protected string? Message { get; set; }

    protected int? YearId => YearState.Current?.Id;

    protected override async Task OnInitializedAsync()
    {
        YearState.Changed += OnYearChanged;
        await YearState.EnsureLoadedAsync();
        await LoadSafeAsync();
    }

    protected abstract Task LoadAsync();

    protected async Task LoadSafeAsync()
    {
        try
        {
            if (YearId is not null)
            {
                await LoadAsync();
            }
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
    }

    /// <summary>Runs an action and shows domain errors to the user instead of crashing the circuit.</summary>
    protected async Task RunAsync(Func<Task> action, string? success = null)
    {
        Error = null;
        Message = null;
        try
        {
            await action();
            Message = success;
        }
        catch (Exception ex) when (ex is Domain.DomainException or InvalidOperationException)
        {
            Error = ex.Message;
        }
    }

    private void OnYearChanged() => _ = InvokeAsync(async () =>
    {
        await LoadSafeAsync();
        StateHasChanged();
    });

    public virtual void Dispose()
    {
        YearState.Changed -= OnYearChanged;
        GC.SuppressFinalize(this);
    }
}
