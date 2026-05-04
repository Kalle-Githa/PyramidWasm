namespace PyramidWasm.Core.Models;

/// <summary>
/// En planerad order i pyramiden.
/// </summary>
/// <param name="Index">Ordningsnummer (1-baserat).</param>
/// <param name="Price">Limitpris för ordern.</param>
/// <param name="SizeFiat">Storlek i kvotvalutan (t.ex. USDT).</param>
/// <param name="Quantity">Mängd av basvalutan (SizeFiat / Price).</param>
public sealed record PlannedOrder(int Index, decimal Price, decimal SizeFiat, decimal Quantity);
