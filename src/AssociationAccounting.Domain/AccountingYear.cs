namespace AssociationAccounting.Domain;

public class AccountingYear
{
    public int Id { get; set; }
    public int Year { get; set; }
    public decimal OpeningBalance { get; set; }

    /// <summary>Closing balance according to the bank (entered manually).</summary>
    public decimal? ClosingBalance { get; set; }

    public YearStatus Status { get; private set; } = YearStatus.Open;
    public DateTime? ClosedAt { get; private set; }

    public AccountingYearSettings? Settings { get; set; }
    public List<BankTransaction> Transactions { get; set; } = [];
    public List<YearCategorySnapshot> CategorySnapshots { get; set; } = [];

    public bool IsOpen => Status == YearStatus.Open;

    public DateOnly StartDate => new(Year, 1, 1);
    public DateOnly EndDate => new(Year, 12, 31);

    public bool Contains(DateOnly date) => date.Year == Year;

    public void EnsureOpen()
    {
        if (!IsOpen)
        {
            throw new DomainException($"Regnskabsåret {Year} er afsluttet og kan ikke ændres.");
        }
    }

    public void Close(DateTime utcNow)
    {
        EnsureOpen();
        Status = YearStatus.Closed;
        ClosedAt = utcNow;
    }

    public void Reopen()
    {
        Status = YearStatus.Open;
        ClosedAt = null;
        CategorySnapshots.Clear();
    }
}
