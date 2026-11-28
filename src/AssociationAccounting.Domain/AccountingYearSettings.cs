namespace AssociationAccounting.Domain;

public class AccountingYearSettings
{
    public int Id { get; set; }
    public int AccountingYearId { get; set; }
    public decimal MembershipFee { get; set; }
    public decimal PostageFee { get; set; }
    public decimal ReminderFee { get; set; }
}
