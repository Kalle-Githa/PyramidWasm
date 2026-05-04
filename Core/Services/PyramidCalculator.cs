using PyramidWasm.Core.Interfaces;
using PyramidWasm.Core.Models;

namespace PyramidWasm.Core.Services;

public class PyramidCalculator : IPyramidCalculator
{
    // ── Risk-baserad beräkning ───────────────────────────────────────────────
    public PyramidResult Calculate(
        decimal startPrice,
        decimal endPrice,
        decimal stopPrice,
        decimal riskAmount,
        int orderCount,
        decimal r,
        bool isShort = false)
    {
        if (startPrice <= 0) throw new ArgumentOutOfRangeException(nameof(startPrice));
        if (endPrice <= 0) throw new ArgumentOutOfRangeException(nameof(endPrice));
        if (stopPrice <= 0) throw new ArgumentOutOfRangeException(nameof(stopPrice));
        if (riskAmount <= 0) throw new ArgumentOutOfRangeException(nameof(riskAmount));
        if (orderCount <= 0) throw new ArgumentOutOfRangeException(nameof(orderCount));
        if (r <= 1) throw new ArgumentOutOfRangeException(nameof(r), "r måste vara > 1.");

        if (!isShort)
        {
            if (startPrice < endPrice) throw new ArgumentException("Long: startPrice måste vara >= endPrice.");
            if (endPrice <= stopPrice) throw new ArgumentException("Long: endPrice måste vara > stopPrice.");
        }
        else
        {
            if (startPrice > endPrice) throw new ArgumentException("Short: startPrice måste vara <= endPrice.");
            if (endPrice >= stopPrice) throw new ArgumentException("Short: endPrice måste vara < stopPrice.");
        }

        // Steg 1 — bygg "temp"-ordrar med totalstorlek 1.0 för att hitta viktat snittpris.
        var tempOrders = BuildRawOrders(startPrice, endPrice, 1.0m, orderCount, r, isShort);

        decimal totalTempFiat = tempOrders.Sum(o => o.SizeFiat);
        decimal totalTempQty = tempOrders.Sum(o => o.SizeFiat / o.Price);
        decimal avgEntry = totalTempFiat / totalTempQty;

        // Steg 2 — räkna ut riktig totalposition utifrån avstånd till stop.
        decimal distance = Math.Abs(avgEntry - stopPrice) / avgEntry;
        decimal totalPosition = riskAmount / distance;

        // Steg 3 — skala temp-ordrarna proportionellt till verklig storlek.
        decimal scaleFactor = totalPosition / totalTempFiat;
        var orders = new List<PlannedOrder>(orderCount);
        decimal allocated = 0m;

        for (int i = 0; i < tempOrders.Count; i++)
        {
            var temp = tempOrders[i];
            decimal size;

            if (i < tempOrders.Count - 1)
            {
                size = Math.Round(temp.SizeFiat * scaleFactor, 2, MidpointRounding.AwayFromZero);
                allocated += size;
            }
            else
            {
                // Sista ordern: kompensera för avrundningar så summan blir exakt.
                size = Math.Round(totalPosition - allocated, 2, MidpointRounding.AwayFromZero);
            }

            decimal quantity = Math.Round(size / temp.Price, 6, MidpointRounding.AwayFromZero);
            orders.Add(new PlannedOrder(i + 1, temp.Price, size, quantity));
        }

        // Räkna om från exakta värden så avrundningsfel inte fortplantar sig.
        decimal finalTotalFiat = orders.Sum(o => o.SizeFiat);
        decimal exactTotalQty = orders.Sum(o => o.SizeFiat / o.Price);
        decimal finalAvgEntry = finalTotalFiat / exactTotalQty;
        decimal finalDistance = Math.Abs(finalAvgEntry - stopPrice) / finalAvgEntry;
        decimal riskCheck = finalTotalFiat * finalDistance;
        decimal tillSLPercent = finalDistance * 100;

        return new PyramidResult(
            TotalPosition: Math.Round(finalTotalFiat, 2),
            AvgEntry: Math.Round(finalAvgEntry, 2),
            TillSL: Math.Round(tillSLPercent, 2),
            RiskCheck: Math.Round(riskCheck, 2),
            Orders: orders
        );
    }

    // ── Belopp-baserad beräkning ─────────────────────────────────────────────
    public PyramidResult CalculateByAmount(
        decimal startPrice,
        decimal endPrice,
        decimal totalAmount,
        int orderCount,
        decimal r,
        bool isShort = false)
    {
        if (startPrice <= 0) throw new ArgumentOutOfRangeException(nameof(startPrice));
        if (endPrice <= 0) throw new ArgumentOutOfRangeException(nameof(endPrice));
        if (totalAmount <= 0) throw new ArgumentOutOfRangeException(nameof(totalAmount));
        if (orderCount <= 0) throw new ArgumentOutOfRangeException(nameof(orderCount));
        if (r <= 1) throw new ArgumentOutOfRangeException(nameof(r), "r måste vara > 1.");

        if (!isShort && startPrice < endPrice)
            throw new ArgumentException("Long: startPrice måste vara >= endPrice.");
        if (isShort && startPrice > endPrice)
            throw new ArgumentException("Short: startPrice måste vara <= endPrice.");

        // Bygg ordrar direkt med totalAmount — ingen skalning behövs här
        // eftersom vi inte är begränsade av en risk/stop-relation.
        var orders = BuildRawOrders(startPrice, endPrice, totalAmount, orderCount, r, isShort);

        // Viktat snittpris från exakta värden
        decimal finalTotalFiat = orders.Sum(o => o.SizeFiat);
        decimal exactTotalQty = orders.Sum(o => o.SizeFiat / o.Price);
        decimal finalAvgEntry = finalTotalFiat / exactTotalQty;

        return new PyramidResult(
            TotalPosition: Math.Round(finalTotalFiat, 2),
            AvgEntry: Math.Round(finalAvgEntry, 2),
            TillSL: 0m,   // ej relevant i belopp-läget
            RiskCheck: 0m,   // ej relevant i belopp-läget
            Orders: orders
        );
    }

    // ── Hjälpmetoder ─────────────────────────────────────────────────────────
    private static List<PlannedOrder> BuildRawOrders(
        decimal startPrice, decimal endPrice, decimal totalFiat,
        int orderCount, decimal r, bool isShort)
    {
        if (orderCount == 1)
        {
            decimal q = Math.Round(totalFiat / startPrice, 6, MidpointRounding.AwayFromZero);
            return [new PlannedOrder(1, startPrice, totalFiat, q)];
        }

        decimal step = (endPrice - startPrice) / (orderCount - 1);
        decimal rPowN = Pow(r, orderCount);
        decimal a = totalFiat * (r - 1) / (rPowN - 1);

        var list = new List<PlannedOrder>(orderCount);
        decimal allocated = 0m;

        for (int i = 0; i < orderCount; i++)
        {
            decimal price = Math.Round(startPrice + step * i, 2, MidpointRounding.AwayFromZero);
            decimal rawSize = a * Pow(r, i);

            decimal size;
            if (i < orderCount - 1)
            {
                size = Math.Round(rawSize, 6, MidpointRounding.AwayFromZero);
                allocated += size;
            }
            else
            {
                // Sista raden får resten så summan blir exakt totalFiat.
                size = totalFiat - allocated;
            }

            decimal quantity = Math.Round(size / price, 6, MidpointRounding.AwayFromZero);
            list.Add(new PlannedOrder(i + 1, price, size, quantity));
        }

        return list;
    }

    /// <summary>
    /// Egen heltals-potens på decimal — Math.Pow stödjer inte decimal.
    /// </summary>
    private static decimal Pow(decimal x, int n)
    {
        decimal result = 1m;
        for (int i = 0; i < n; i++) result *= x;
        return result;
    }
}
