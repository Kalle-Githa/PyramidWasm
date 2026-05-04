namespace PyramidWasm.Core.Models;

/// <summary>
/// Resultat av en pyramidberäkning.
/// </summary>
/// <param name="TotalPosition">Total positionsstorlek i kvotvalutan.</param>
/// <param name="AvgEntry">Viktat snittpris för hela positionen.</param>
/// <param name="TillSL">Procentuellt avstånd från snittpris till stop-loss.</param>
/// <param name="RiskCheck">Återberäknad risksumma för validering.</param>
/// <param name="Orders">De planerade ordrarna.</param>
public sealed record PyramidResult(
    decimal TotalPosition,
    decimal AvgEntry,
    decimal TillSL,
    decimal RiskCheck,
    List<PlannedOrder> Orders
);
