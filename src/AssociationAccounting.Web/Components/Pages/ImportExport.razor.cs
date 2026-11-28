using AssociationAccounting.Application.Categorization;
using AssociationAccounting.Application.Import;
using AssociationAccounting.Domain;
using AssociationAccounting.Web.Components.Shared;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace AssociationAccounting.Web.Components.Pages;

public partial class ImportExport : YearPageBase
{
    private const long MaxFileSize = 10 * 1024 * 1024;

    [Inject] private BankImportService ImportService { get; set; } = default!;
    [Inject] private CategorizationService CategorizationService { get; set; } = default!;

    private ImportPreview? Preview { get; set; }
    private List<ImportBatch> History { get; set; } = [];
    private bool LastBatchImported { get; set; }

    protected override async Task LoadAsync()
    {
        History = await ImportService.GetHistoryAsync(YearId!.Value);
        Preview = null;
        LastBatchImported = false;
    }

    private Task OnFileSelectedAsync(InputFileChangeEventArgs e) => RunAsync(async () =>
    {
        LastBatchImported = false;
        await using var upload = e.File.OpenReadStream(MaxFileSize);
        using var buffer = new MemoryStream();
        await upload.CopyToAsync(buffer);
        buffer.Position = 0;
        Preview = await ImportService.PreviewAsync(YearId!.Value, e.File.Name, buffer);
    });

    private Task ConfirmAsync() => RunAsync(async () =>
    {
        var batch = await ImportService.ConfirmAsync(Preview!);
        Preview = null;
        History = await ImportService.GetHistoryAsync(YearId!.Value);
        LastBatchImported = batch.RowsImported > 0;
        Message = $"{batch.RowsImported} posteringer er importeret fra {batch.FileName}.";
    });

    private Task CategorizeAsync() => RunAsync(async () =>
    {
        var count = await CategorizationService.CategorizeYearAsync(YearId!.Value);
        LastBatchImported = false;
        Message = $"{count} posteringer er analyseret. Gå til Bankposteringer for at kontrollere og godkende.";
    });

    private static string RowCss(ParsedBankRow r) => r.State switch
    {
        PreviewRowState.Invalid or PreviewRowState.WrongYear => "row-err",
        PreviewRowState.PossibleDuplicate => "row-warn",
        _ => ""
    };
}
