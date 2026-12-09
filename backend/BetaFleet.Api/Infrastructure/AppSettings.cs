using System.Globalization;

namespace BetaFleet.Api.Infrastructure;

/// The prototype's fixed business rules. Kept behind one class so endpoints read them by name.
public class AppSettings
{
    public const string VatRatePct = "VatRatePct", ExpenseFinanceLimit = "ExpenseFinanceLimit", FmTolerancePct = "FmTolerancePct",
        ContainerFreeDays = "ContainerFreeDays", TyreMinTreadMm = "TyreMinTreadMm", LabourRate = "LabourRate",
        RetreadCost = "RetreadCost", MaxRetreads = "MaxRetreads", RetreadTreadMm = "RetreadTreadMm", SpeedLimitKmh = "SpeedLimitKmh";

    static readonly Dictionary<string, decimal> Values = new()
    {
        [VatRatePct] = 18,           // VAT on services; disbursements are exempt
        [ExpenseFinanceLimit] = 1000, // above this the Finance manager also approves
        [FmTolerancePct] = 5,        // filling-master variance needing a reason
        [ContainerFreeDays] = 14,    // free days before detention
        [TyreMinTreadMm] = 4,
        [LabourRate] = 15,
        [RetreadCost] = 140,
        [MaxRetreads] = 2,
        [RetreadTreadMm] = 12,
        [SpeedLimitKmh] = 80
    };

    public Task<decimal> Dec(string key) => Task.FromResult(Values[key]);
    public async Task<int> Int(string key) => (int)await Dec(key);
}
