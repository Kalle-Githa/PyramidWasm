using PyramidWasm.Core.Models;

namespace PyramidWasm.Core.Interfaces;

public interface IPyramidCalculator
{
    /// <summary>
    /// Beräknar en pyramidplan utifrån önskat riskbelopp och stop-loss.
    /// Storleken på varje order skalas så att totala risken (avstånd
    /// från viktat snittpris till stop) matchar <paramref name="riskAmount"/>.
    /// </summary>
    PyramidResult Calculate(
        decimal startPrice,
        decimal endPrice,
        decimal stopPrice,
        decimal riskAmount,
        int orderCount,
        decimal r,
        bool isShort = false);

    /// <summary>
    /// Fördelar ett fast belopp geometriskt över ett prisintervall.
    /// Används när man vill investera ett bestämt belopp utan att
    /// utgå från stop-loss/risk.
    /// </summary>
    PyramidResult CalculateByAmount(
        decimal startPrice,
        decimal endPrice,
        decimal totalAmount,
        int orderCount,
        decimal r,
        bool isShort = false);
}
