using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace NetwarmAnalytics.API.Models;

// SRP: сущность отвечает исключительно за описание магистрального теплового контура
public class HeatingContour
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string District { get; set; } = string.Empty;

    public decimal MaxImbalancePct { get; set; } = 0.50m;
}

// SRP: сущность журнала технологических инцидентов и утечек
public class LeakIncident
{
    [Key]
    public long Id { get; set; }

    [Required]
    public int ContourId { get; set; }

    [Required, MaxLength(40)]
    public string AnomalyType { get; set; } = "LEAK_IMBALANCE";

    public decimal ImbalancePct { get; set; }
    public decimal EstimatedLossM3h { get; set; }
    public DateTime DetectedAt { get; set; } = DateTime.UtcNow;

    [Required, MaxLength(20)]
    public string Status { get; set; } = "NEW";
}

// KISS: лаконичные неизменяемые DTO-контракты для REST API
public record BalanceCalculateRequest(
    [Required] int ContourId,
    [Required] decimal SupplyVolumeM3,
    [Required] decimal ReturnVolumeM3,
    decimal? CustomThresholdPct = null
);

public record BalanceCalculateResponse(
    int ContourId,
    decimal ImbalancePct,
    decimal EstimatedLossM3h,
    bool IsLeakDetected,
    long? IncidentId
);
