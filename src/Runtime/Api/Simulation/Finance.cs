using System;

namespace Mgs.ModApi;

public enum Expense { Room = 0, Furniture = 1, EngineFeature = 2, Payroll = 9, SubsidiaryAdmin = 30, Subsidy = 33 }
public enum Income { FurnitureSale = 0, GameSales = 3 }

public readonly struct Transaction
{
    public readonly bool IsIncome;
    public readonly int Code;
    public readonly long Amount, Balance;
    public Transaction(bool isIncome, int code, long amount, long balance)
    {
        IsIncome = isIncome;
        Code = code;
        Amount = amount;
        Balance = balance;
    }
}

public readonly struct Budget
{
    public readonly long Balance, MonthProfit, PreviousMonthProfit, YearProfit, PreviousYearProfit;
    public readonly int Year, Month, Week;
    public Budget(long balance, long monthProfit, long previousMonthProfit, long yearProfit,
        long previousYearProfit, int year, int month, int week)
    {
        Balance = balance;
        MonthProfit = monthProfit;
        PreviousMonthProfit = previousMonthProfit;
        YearProfit = yearProfit;
        PreviousYearProfit = previousYearProfit;
        Year = year;
        Month = month;
        Week = week;
    }
}

public interface IFinance
{
    Budget? Snapshot();
    bool TrySpend(Budget expected, long amount, Expense category);
    bool TryEarn(Budget expected, long amount, Income category);
}

public sealed partial class Context
{
    public IFinance Finance => Company as IFinance;
    public Action<Transaction> OnTransaction { get; set; }
    internal readonly Timing TransactionTime = new();
}

public sealed partial class Runtime
{
    public bool ReportingTransaction { get; private set; }

    public void ReportTransaction(Transaction item)
    {
        if (ReportingTransaction) return;
        ReportingTransaction = true;
        try
        {
            foreach (var c in contexts)
            {
                if (c.OnTransaction == null) continue;
                long start = Profiling ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
                try { c.OnTransaction(item); }
                catch (Exception ex) { c.OnTransaction = null; Fault(c, "OnTransaction", ex); }
                if (Profiling) c.TransactionTime.Sample(start);
            }
        }
        finally { ReportingTransaction = false; }
    }
}
