namespace AssociationAccounting.Application.Import;

/// <summary>Raw cell values from one row of a bank file. Values are already typed by the reader where possible.</summary>
public sealed record RawBankRow(int RowNumber, object? Date, object? Text, object? Amount, object? Balance, object? Currency, object? ExtraText);

/// <summary>Reads the bank's Excel export into raw rows. Format errors are thrown as <see cref="BankFileFormatException"/>.</summary>
public interface IBankFileReader
{
    IReadOnlyList<RawBankRow> Read(Stream stream);
}

public sealed class BankFileFormatException(string message) : Exception(message);
