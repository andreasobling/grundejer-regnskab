using AssociationAccounting.Web.State;
using Microsoft.AspNetCore.Components;

namespace AssociationAccounting.Web.Components.Shared;

public partial class YearSelector : IDisposable
{
    [Inject] private SelectedYearState State { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        State.Changed += OnStateChanged;
        await State.EnsureLoadedAsync();
    }

    private void OnChange(ChangeEventArgs e)
    {
        if (int.TryParse(e.Value?.ToString(), out var id))
        {
            State.Select(id);
        }
    }

    private void OnStateChanged() => InvokeAsync(StateHasChanged);

    public void Dispose() => State.Changed -= OnStateChanged;
}
