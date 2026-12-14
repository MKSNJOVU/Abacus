using ABACUSModels.Abacus_Records;
using Bogus;

namespace ABACUSInfrastructure;

public class AbacusDataGenerator
{
    #region StatementLine Fake Data

    private static readonly Faker<StatementLine> _statementLineFaker = new Faker<StatementLine>().UseSeed(42)
        .RuleFor(s => s.AmountMinor, line => line.Random.Long(100, 500_000))
        .RuleFor(s => s.TransactionId, line => line.Random.Uuid().ToString()).RuleFor(s => s.Currency, line => line.Finance.Currency().Code)
        .RuleFor(s => s.Description, line => line.Lorem.Sentence(3)).RuleFor(s => s.BookingDate,
            line => line.Date.BetweenDateOnly(new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 1)));

    #endregion

    #region BankStatement Fake Data

    private static readonly Faker<BankStatementData> _bankStatementFaker = new Faker<BankStatementData>().UseSeed(42)
        .RuleFor(s => s.Balance, line => line.Random.Long(100, 500_000_000))
        .RuleFor(s => s.Debit, line => line.Random.Long(100, 500_000_000))
        .RuleFor(s => s.Credit, line => line.Random.Long(100, 500_000_000)).RuleFor(s => s.AccountNumber, line => line.Finance.Account())
        .RuleFor(s => s.VendorName, line => line.Company.CompanyName())
        .RuleFor(s => s.TransactionType, line => line.Finance.TransactionType()).RuleFor(s => s.TransactionDate,
            f => f.Date.BetweenOffset(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero)));

    #endregion
}

public static class BankStatementGenerator
{
    public static IReadOnlyList<BankStatementData> Generate(string accountNumber, long openingBalance, int count, int seed = 42)
    {
        DateTimeOffset start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        DateTimeOffset end = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

        Faker<BankStatementData> lineFaker = new Faker<BankStatementData>().UseSeed(seed).RuleFor(s => s.AccountNumber, _ => accountNumber)
            .RuleFor(s => s.TransactionType, f => f.PickRandom("Debit", "Credit"))
            .RuleFor(s => s.Debit, (f, s) => s.TransactionType == "Debit" ? f.Random.Long(100, 5_000_000) : 0)
            .RuleFor(s => s.Credit, (f, s) => s.TransactionType == "Credit" ? f.Random.Long(100, 5_000_000) : 0)
            .RuleFor(s => s.VendorName, f => f.Company.CompanyName())
            .RuleFor(s => s.TransactionDate, f => f.Date.BetweenOffset(start, end));

        IOrderedEnumerable<BankStatementData> lines = lineFaker.Generate(count).OrderBy(l => l.TransactionDate);

        List<BankStatementData> statement = new(count);
        long balance = openingBalance;
        foreach (BankStatementData line in lines)
        {
            balance += line.Credit - line.Debit;
            statement.Add(line with { Balance = balance });
        }

        return statement;
    }
}
