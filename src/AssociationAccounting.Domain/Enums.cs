namespace AssociationAccounting.Domain;

public enum YearStatus
{
    Open = 0,
    Closed = 1
}

public enum CategoryType
{
    Income = 0,
    Expense = 1,
    Liability = 2
}

/// <summary>
/// Marks categories with a special role for membership-fee recognition. Configured in data, not by name.
/// </summary>
public enum CategoryRole
{
    None = 0,
    MembershipFee = 1,
    Postage = 2,
    ReminderFee = 3
}

public enum CategorizationStatus
{
    Uncategorized = 0,
    AutoSuggested = 1,
    ManuallyApproved = 2,
    NeedsReview = 3
}

public enum ConfidenceLevel
{
    Unknown = 0,
    Low = 1,
    Medium = 2,
    High = 3
}

public enum ReviewType
{
    PossibleUnderpayment = 0,
    PossibleOverpayment = 1,
    PossibleDuplicatePayment = 2,
    UnknownPayment = 3,
    AmbiguousSplit = 4
}
