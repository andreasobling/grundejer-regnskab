using AssociationAccounting.Application.Abstractions;
using AssociationAccounting.Domain;
using Microsoft.EntityFrameworkCore;

namespace AssociationAccounting.Application.Import;

public sealed class BankImportService(IAccountingDbContext db, IBankFileReader reader, IClock clock)
{
    public async Task<ImportPreview> PreviewAsync(int accountingYearId, string fileName, Stream stream, CancellationToken ct = default)
    {
        var year = await db.AccountingYears.AsNoTracking().SingleAsync(y => y.Id == accountingYearId, ct);

        IReadOnlyList<RawBankRow> raw;
        try
        {
            raw = reader.Read(stream);
        }
        catch (BankFileFormatException ex)
        {
            return new ImportPreview(year.Id, year.Year, fileName, [], [ex.Message]);
        }

        if (raw.Count == 0)
        {
            return new ImportPreview(year.Id, year.Year, fileName, [], ["Filen indeholder ingen posteringer."]);
        }

        var existing = await db.BankTransactions.AsNoTracking()
            .Where(t => t.AccountingYearId == accountingYearId)
            .Select(t => new { t.TransactionDate, t.Amount, t.Description, t.BankBalance })
            .ToListAsync(ct);

        var keys = existing.Select(e => DuplicateKey.From(e.TransactionDate, e.Amount, e.Description, e.BankBalance));
        var rows = BankRowValidator.Validate(raw, year.Year, keys);
        return new ImportPreview(year.Id, year.Year, fileName, rows, []);
    }

    public async Task<ImportBatch> ConfirmAsync(ImportPreview preview, CancellationToken ct = default)
    {
        if (preview.FileErrors.Count > 0)
        {
            throw new DomainException("Filen kan ikke importeres: " + string.Join("; ", preview.FileErrors));
        }

        var year = await db.AccountingYears.SingleAsync(y => y.Id == preview.AccountingYearId, ct);
        year.EnsureOpen();

        var selected = preview.Rows
            .Where(r => r.Include
                        && (r.State is PreviewRowState.Valid or PreviewRowState.PossibleDuplicate)
                        && r.Date.HasValue
                        && r.Amount.HasValue)
            .ToList();

        var batch = new ImportBatch
        {
            AccountingYearId = year.Id,
            FileName = preview.FileName,
            ImportedAt = clock.UtcNow,
            RowsRead = preview.Rows.Count,
            RowsImported = selected.Count,
            RowsRejected = preview.Rows.Count - selected.Count,
            PossibleDuplicates = preview.DuplicateCount,
            Errors = preview.Rows.Any(r => r.State is PreviewRowState.Invalid or PreviewRowState.WrongYear)
                ? string.Join(Environment.NewLine, preview.Rows
                    .Where(r => r.State is PreviewRowState.Invalid or PreviewRowState.WrongYear)
                    .Select(r => $"Række {r.RowNumber}: {r.Message}"))
                : null
        };

        db.ImportBatches.Add(batch);
        await db.SaveChangesAsync(ct);

        foreach (var row in selected)
        {
            db.BankTransactions.Add(new BankTransaction
            {
                AccountingYearId = year.Id,
                ImportBatchId = batch.Id,
                TransactionDate = row.Date!.Value,
                Description = row.Description,
                AdditionalText = row.ExtraText,
                Amount = row.Amount!.Value,
                BankBalance = row.Balance,
                SourceRowNumber = row.RowNumber,
                CategorizationStatus = CategorizationStatus.Uncategorized
            });
        }

        await db.SaveChangesAsync(ct);
        return batch;
    }

    public Task<List<ImportBatch>> GetHistoryAsync(int accountingYearId, CancellationToken ct = default) =>
        db.ImportBatches.AsNoTracking()
            .Where(b => b.AccountingYearId == accountingYearId)
            .OrderByDescending(b => b.ImportedAt)
            .ToListAsync(ct);
}
