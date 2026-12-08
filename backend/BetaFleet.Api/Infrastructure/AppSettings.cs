using System.Globalization;
using BetaFleet.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace BetaFleet.Api.Infrastructure;

/// Business rules read from the SystemSettings table (master data), loaded once per request.
public class AppSettings(AppDb db)
{
    public const string VatRatePct = "Finance.VatRatePct", ExpenseFinanceLimit = "Finance.ExpenseFinanceApprovalLimit",
        BaseCurrency = "Finance.BaseCurrency", FmTolerancePct = "Operations.FillingMasterTolerancePct",
        ContainerFreeDays = "Operations.ContainerFreeDays", TyreMinTreadMm = "Fleet.TyreMinTreadMm",
        LabourRate = "Fleet.WorkshopLabourRatePerHour", RetreadCost = "Fleet.RetreadCost", MaxRetreads = "Fleet.MaxRetreads",
        RetreadTreadMm = "Fleet.RetreadTreadMm", SpeedLimitKmh = "Fleet.SpeedLimitKmh", CompanyName = "Company.Name";

    Dictionary<string, string>? cache;

    async Task<string> Raw(string key)
    {
        cache ??= await db.Settings.AsNoTracking().ToDictionaryAsync(s => s.Key, s => s.Value);
        return cache.TryGetValue(key, out var v) ? v : throw new InvalidOperationException($"System setting '{key}' is missing. Add it under Master data → System settings.");
    }

    public async Task<decimal> Dec(string key) => decimal.Parse(await Raw(key), CultureInfo.InvariantCulture);
    public async Task<int> Int(string key) => (int)await Dec(key);
    public Task<string> Text(string key) => Raw(key);
}
