using AssociationAccounting.Domain;
using Microsoft.EntityFrameworkCore;

namespace AssociationAccounting.Infrastructure.Persistence;

/// <summary>
/// Seeds categories from "Regnskab 2025.xlsx" (Resultatopgørelse + Balance) on an empty database.
/// Data is inserted only once; afterwards the user maintains categories in the UI.
/// </summary>
public static class CategorySeeder
{
    public static IReadOnlyList<AccountingCategory> DefaultCategories() =>
    [
        new() { AccountNumber = 1001, Name = "Kontingent", CategoryType = CategoryType.Income, Role = CategoryRole.MembershipFee, DisplayOrder = 10 },
        new() { AccountNumber = 1002, Name = "Ikke betalt kontingent", CategoryType = CategoryType.Income, DisplayOrder = 20,
            Description = "Fra 2025-regnskabet. Bruges normalt ikke, da regnskabet bygger på faktiske indbetalinger." },
        new() { AccountNumber = 1003, Name = "Rykkergebyrer", CategoryType = CategoryType.Income, Role = CategoryRole.ReminderFee, DisplayOrder = 30 },
        new() { AccountNumber = 1004, Name = "Porto", CategoryType = CategoryType.Income, Role = CategoryRole.Postage, DisplayOrder = 40 },
        new() { AccountNumber = 1005, Name = "Forespørgsler fra ejendomsmægler", CategoryType = CategoryType.Income, DisplayOrder = 50 },
        new() { AccountNumber = 1006, Name = "Renteindtægter", CategoryType = CategoryType.Income, DisplayOrder = 60 },
        new() { AccountNumber = 3001, Name = "Advokat inkassosager", CategoryType = CategoryType.Expense, DisplayOrder = 110 },
        new() { AccountNumber = 3002, Name = "Fastelavnsfest", CategoryType = CategoryType.Expense, DisplayOrder = 120 },
        new() { AccountNumber = 3003, Name = "Sankt Hans, inkl oprydning", CategoryType = CategoryType.Expense, DisplayOrder = 130 },
        new() { AccountNumber = 3005, Name = "Pasning af fællesarealer", CategoryType = CategoryType.Expense, DisplayOrder = 140 },
        new() { AccountNumber = 3006, Name = "Generalforsamling og medlemsmøder", CategoryType = CategoryType.Expense, DisplayOrder = 150 },
        new() { AccountNumber = 3007, Name = "Gaver", CategoryType = CategoryType.Expense, DisplayOrder = 160 },
        new() { AccountNumber = 3008, Name = "Bankgebyrer", CategoryType = CategoryType.Expense, DisplayOrder = 170 },
        new() { AccountNumber = 3009, Name = "Adm. (Kontorartikler, porto, mv.)", CategoryType = CategoryType.Expense, DisplayOrder = 180 },
        new() { AccountNumber = 3010, Name = "Forsikring", CategoryType = CategoryType.Expense, DisplayOrder = 190 },
        new() { AccountNumber = 3011, Name = "Drift af hjemmeside", CategoryType = CategoryType.Expense, DisplayOrder = 200 },
        new() { AccountNumber = 3013, Name = "Bestyrelsesarbejde", CategoryType = CategoryType.Expense, DisplayOrder = 210,
            Description = "I 2025-kassebogen er 'Julefrokost' (bestyrelsens) bogført her." },
        new() { AccountNumber = 3015, Name = "Renteudgifter", CategoryType = CategoryType.Expense, DisplayOrder = 220 },
        new() { AccountNumber = 5001, Name = "Forudbetalt kontingent", CategoryType = CategoryType.Liability, DisplayOrder = 310,
            Description = "Passiv: indbetalinger der vedrører næste år. Påvirker ikke årets resultat." },
        new() { AccountNumber = 5002, Name = "Afventende betaling (gæld)", CategoryType = CategoryType.Liability, DisplayOrder = 320 },
    ];

    public static IReadOnlyList<(string Text, int Account, bool? Incoming)> DefaultRules() =>
    [
        ("Gebyr", 3008, false),
        ("Forsikring", 3010, null),
        ("TryghedsGruppen", 3010, true),
        ("Punktum DK", 3011, false),
        ("Webhotel", 3011, false),
        ("Græs", 3005, false),
        ("Fastelavn", 3002, false),
        ("Sankt Hans", 3003, false),
        ("GFR", 3006, false),
        ("Bestyrelses", 3013, false),
        ("Julefrokost", 3013, false),
    ];

    public static async Task SeedAsync(AccountingDbContext db, CancellationToken ct = default)
    {
        if (await db.AccountingCategories.AnyAsync(ct))
        {
            return;
        }

        var categories = DefaultCategories();
        db.AccountingCategories.AddRange(categories);
        await db.SaveChangesAsync(ct);

        var byAccount = categories.ToDictionary(c => c.AccountNumber, c => c.Id);
        foreach (var (text, account, incoming) in DefaultRules())
        {
            db.CategorizationRules.Add(new CategorizationRule
            {
                Name = text,
                MatchText = text,
                IncomingOnly = incoming,
                Priority = 10,
                Lines = [new CategorizationRuleLine { AccountingCategoryId = byAccount[account] }]
            });
        }

        db.CategorizationRules.Add(new CategorizationRule
        {
            Name = "Kontingent (tekst)", MatchText = "kontingent", IncomingOnly = true, IsMembershipPayment = true, Priority = 20
        });

        await db.SaveChangesAsync(ct);
    }
}
