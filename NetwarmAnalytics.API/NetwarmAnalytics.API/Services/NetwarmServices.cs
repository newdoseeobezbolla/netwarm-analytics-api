using Microsoft.EntityFrameworkCore;
using NetwarmAnalytics.API.Data;
using NetwarmAnalytics.API.Models;

namespace NetwarmAnalytics.API.Services;

// ISP & DIP: специализированный интерфейс для аналитических расчетов баланса
public interface IBalanceCalculator
{
    (decimal ImbalancePct, decimal LossM3, bool IsLeak) Evaluate(
        decimal supplyVolumeM3, decimal returnVolumeM3, decimal thresholdPct);
}

// DRY & KISS: единая чистая функция расчета небаланса без дублирования логики
public class BalanceCalculator : IBalanceCalculator
{
    public (decimal ImbalancePct, decimal LossM3, bool IsLeak) Evaluate(
        decimal supplyVolumeM3, decimal returnVolumeM3, decimal thresholdPct)
    {
        if (supplyVolumeM3 <= 0)
            return (0m, 0m, false);

        var lossM3 = Math.Max(0m, supplyVolumeM3 - returnVolumeM3);
        var imbalancePct = Math.Round((lossM3 / supplyVolumeM3) * 100m, 2);
        var isLeak = imbalancePct > thresholdPct;

        return (imbalancePct, Math.Round(lossM3, 3), isLeak);
    }
}

// DIP: абстракция доступа к хранилищу данных
public interface INetwarmRepository
{
    Task<IEnumerable<HeatingContour>> GetAllContoursAsync();
    Task<HeatingContour?> GetContourByIdAsync(int contourId);
    Task<LeakIncident?> GetIncidentByIdAsync(long id);
    Task<IEnumerable<LeakIncident>> GetAllIncidentsAsync();
    Task CreateIncidentAsync(LeakIncident incident);
    Task<bool> SaveChangesAsync();
}

public class NetwarmRepository : INetwarmRepository
{
    private readonly AppDbContext _context;

    // Шаблон DI: внедрение контекста БД через конструктор
    public NetwarmRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<HeatingContour>> GetAllContoursAsync()
        => await _context.HeatingContours.AsNoTracking().ToListAsync();

    public async Task<HeatingContour?> GetContourByIdAsync(int contourId)
        => await _context.HeatingContours.FindAsync(contourId);

    public async Task<LeakIncident?> GetIncidentByIdAsync(long id)
        => await _context.LeakIncidents.FindAsync(id);

    public async Task<IEnumerable<LeakIncident>> GetAllIncidentsAsync()
        => await _context.LeakIncidents.OrderByDescending(i => i.DetectedAt).ToListAsync();

    public async Task CreateIncidentAsync(LeakIncident incident)
    {
        ArgumentNullException.ThrowIfNull(incident);
        await _context.LeakIncidents.AddAsync(incident);
    }

    // DRY: единый метод сохранения изменений для всех операций записи
    public async Task<bool> SaveChangesAsync()
        => (await _context.SaveChangesAsync()) >= 0;
}
