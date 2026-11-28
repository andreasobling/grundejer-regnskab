using AssociationAccounting.Domain;
using AssociationAccounting.Domain.Membership;
using AssociationAccounting.Domain.Reporting;

namespace AssociationAccounting.Tests;

public class MembershipFeeSplitterTests
{
    private static readonly AccountingYearSettings Rates2025 = new() { MembershipFee = 400m, PostageFee = 50m, ReminderFee = 100m };

    private static decimal Line(MembershipSplit s, CategoryRole role) => s.Lines.Where(l => l.Role == role).Sum(l => l.Amount);

    [Fact]
    public void Payment_of_350_books_350_as_membership_fee()
    {
        var split = MembershipFeeSplitter.Split(350m, Rates2025);
        Assert.Single(split.Lines);
        Assert.Equal(350m, Line(split, CategoryRole.MembershipFee));
    }

    [Fact]
    public void Payment_of_350_does_not_create_negative_line()
    {
        var split = MembershipFeeSplitter.Split(350m, Rates2025);
        Assert.DoesNotContain(split.Lines, l => l.Amount < 0m);
    }

    [Fact]
    public void Payment_of_350_is_flagged_as_possible_underpayment()
    {
        var split = MembershipFeeSplitter.Split(350m, Rates2025);
        var review = Assert.Single(split.Reviews);
        Assert.Equal(ReviewType.PossibleUnderpayment, review.Type);
        Assert.Equal(400m, review.ExpectedAmount);
        Assert.False(split.RequiresManualReview);
    }

    [Theory]
    [InlineData(400, 400, 0, 0)]
    [InlineData(450, 400, 50, 0)]
    [InlineData(500, 400, 0, 100)]
    [InlineData(550, 400, 50, 100)]
    public void Known_combinations_are_split(decimal amount, decimal fee, decimal postage, decimal reminder)
    {
        var split = MembershipFeeSplitter.Split(amount, Rates2025);
        Assert.False(split.RequiresManualReview);
        Assert.Empty(split.Reviews);
        Assert.Equal(fee, Line(split, CategoryRole.MembershipFee));
        Assert.Equal(postage, Line(split, CategoryRole.Postage));
        Assert.Equal(reminder, Line(split, CategoryRole.ReminderFee));
        Assert.Equal(amount, split.Lines.Sum(l => l.Amount));
        Assert.DoesNotContain(split.Lines, l => l.Amount == 0m);
    }

    [Fact]
    public void Unknown_overpayment_requires_review_and_creates_no_lines()
    {
        var split = MembershipFeeSplitter.Split(475m, Rates2025);
        Assert.True(split.RequiresManualReview);
        Assert.Empty(split.Lines);
        Assert.Equal(ReviewType.PossibleOverpayment, Assert.Single(split.Reviews).Type);
    }

    [Fact]
    public void Double_payment_is_flagged_not_booked_automatically()
    {
        var split = MembershipFeeSplitter.Split(800m, Rates2025);
        Assert.True(split.RequiresManualReview);
        Assert.Equal(ReviewType.PossibleDuplicatePayment, Assert.Single(split.Reviews).Type);
    }

    [Fact]
    public void Negative_amount_is_not_treated_as_membership_payment()
    {
        var split = MembershipFeeSplitter.Split(-400m, Rates2025);
        Assert.True(split.RequiresManualReview);
        Assert.Empty(split.Lines);
    }

    [Fact]
    public void Ambiguous_rates_require_manual_split()
    {
        var split = MembershipFeeSplitter.Split(350m, new AccountingYearSettings { MembershipFee = 300m, PostageFee = 50m, ReminderFee = 50m });
        Assert.True(split.RequiresManualReview);
        Assert.Equal(ReviewType.AmbiguousSplit, Assert.Single(split.Reviews).Type);
    }

    [Fact]
    public void Different_years_use_their_own_rates()
    {
        var y2024 = new AccountingYearSettings { MembershipFee = 300m, PostageFee = 50m, ReminderFee = 100m };
        Assert.Equal(300m, Line(MembershipFeeSplitter.Split(300m, y2024), CategoryRole.MembershipFee));
        Assert.Equal(300m, Line(MembershipFeeSplitter.Split(300m, Rates2025), CategoryRole.MembershipFee));
        Assert.Single(MembershipFeeSplitter.Split(300m, Rates2025).Reviews);
        Assert.Empty(MembershipFeeSplitter.Split(300m, y2024).Reviews);
    }
}

public class AllocationAndReportingTests
{
    [Fact]
    public void Approve_requires_allocations_summing_to_bank_amount()
    {
        var t = new BankTransaction { Amount = 550m };
        t.ReplaceAllocations([(1, 400m), (2, 50m)]);
        Assert.ThrowsAny<Exception>(t.Approve);

        t.ReplaceAllocations([(1, 400m), (2, 50m), (3, 100m)]);
        t.Approve();
        Assert.Equal(CategorizationStatus.ManuallyApproved, t.CategorizationStatus);
        Assert.Equal(t.Amount, t.Allocations.Sum(a => a.Amount));
        Assert.Equal(550m, t.Amount);
    }

    [Fact]
    public void Income_statement_sums_allocations_and_ignores_review_flags()
    {
        CategoryInfo[] cats =
        [
            new(1, 1001, "Kontingent", CategoryType.Income, 1, true),
            new(2, 3008, "Bankgebyrer", CategoryType.Expense, 2, true)
        ];
        var t = new BankTransaction { Amount = 350m };
        t.ReplaceAllocations([(1, 350m)]);
        t.Reviews.Add(new TransactionReview { ReviewType = ReviewType.PossibleUnderpayment, ExpectedAmount = 400m, ActualAmount = 350m });

        var allocations = t.Allocations.Select(a => new AllocationAmount(a.AccountingCategoryId, a.Amount))
            .Append(new AllocationAmount(2, -131m));
        var statement = IncomeStatementCalculator.Calculate(cats, allocations);

        Assert.Equal(350m, statement.TotalIncome);
        Assert.Equal(131m, statement.TotalExpenses);
        Assert.Equal(219m, statement.Result);
    }

    [Fact]
    public void Reconciliation_uses_actual_bank_movements_only()
    {
        var r = BankReconciliation.Calculate(1000m, [350m, -131m, 550m], 1769m);
        Assert.Equal(900m, r.TotalIncoming);
        Assert.Equal(131m, r.TotalOutgoing);
        Assert.Equal(1769m, r.CalculatedClosingBalance);
        Assert.True(r.IsReconciled);
    }

    [Fact]
    public void Reconciliation_reports_difference()
    {
        var r = BankReconciliation.Calculate(1000m, [100m], 1050m);
        Assert.Equal(-50m, r.Difference);
        Assert.False(r.IsReconciled);
    }

    [Fact]
    public void Closing_validation_reports_unapproved_and_missing_closing_balance()
    {
        var year = new AccountingYear { Year = 2025, OpeningBalance = 0m };
        var t = new BankTransaction { Amount = 400m };
        var issues = YearClosingValidator.Validate(year, [t]);
        Assert.True(issues.Count >= 2);
    }

    [Fact]
    public void Closing_validation_passes_when_everything_matches_even_with_underpayment_flag()
    {
        var year = new AccountingYear { Year = 2025, OpeningBalance = 100m, ClosingBalance = 450m };
        var t = new BankTransaction { Amount = 350m };
        t.ReplaceAllocations([(1, 350m)]);
        t.Approve();
        t.Reviews.Add(new TransactionReview { ReviewType = ReviewType.PossibleUnderpayment, ActualAmount = 350m, IsResolved = true });
        Assert.Empty(YearClosingValidator.Validate(year, [t]));
    }
}
