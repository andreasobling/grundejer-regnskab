namespace AssociationAccounting.Domain;

public class ImportBatch
{
    public int Id { get; set; }
    public int AccountingYearId { get; set; }
    public string FileName { get; set; } = "";
    public DateTime ImportedAt { get; set; }
    public int RowsRead { get; set; }
    public int RowsImported { get; set; }
    public int RowsRejected { get; set; }
    public int PossibleDuplicates { get; set; }
    public string? Errors { get; set; }
}
