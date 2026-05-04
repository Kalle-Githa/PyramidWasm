using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using PyramidWasm.Core.Interfaces;
using PyramidWasm.Core.Models;

namespace PyramidWasm.Pages;

public partial class Pyramid
{
    [Inject] private IPyramidCalculator Calculator { get; set; } = null!;
    [Inject] private IJSRuntime JS { get; set; } = null!;

    // ── Kalkylator-state ────────────────────────────────────────────────────
    private bool isShort;
    private bool isAmountMode;
    private bool shouldRenderChart;
    private string? error;

    private decimal startPrice = 5165m;
    private decimal endPrice = 5150m;
    private decimal stopPrice = 5092m;
    private decimal riskAmount = 100m;
    private decimal totalAmount = 500m;
    private int orders = 7;
    private decimal rFactor = 1.15m;

    private bool resultIsShort;
    private bool resultIsAmount;
    private PyramidResult? result;
    private string activeSection = "settings";

    // ── Mode-toggle ─────────────────────────────────────────────────────────
    private void SetMode(bool shortMode)
    {
        isAmountMode = false;
        isShort = shortMode;

        // Sätt rimliga default-priser för respektive läge
        (startPrice, endPrice, stopPrice) = isShort
            ? (5150m, 5165m, 5220m)
            : (5165m, 5150m, 5092m);

        result = null;
        error = null;
    }

    private void SetAmountMode()
    {
        isAmountMode = true;
        isShort = false;

        startPrice = 5165m;
        endPrice = 5150m;
        totalAmount = 500m;

        result = null;
        error = null;
    }

    // ── Generera plan ───────────────────────────────────────────────────────
    private async Task Generate()
    {
        error = null;
        result = null;

        try
        {
            var errs = Validate();
            if (errs.Count > 0) { error = string.Join("\n", errs); return; }

            if (isAmountMode)
            {
                result = Calculator.CalculateByAmount(
                    startPrice, endPrice, totalAmount, orders, rFactor, isShort);
            }
            else
            {
                result = Calculator.Calculate(
                    startPrice, endPrice, stopPrice, riskAmount, orders, rFactor, isShort);
            }

            resultIsShort = isShort;
            resultIsAmount = isAmountMode;
            shouldRenderChart = true;
            activeSection = "result";

            // Auto-scroll till resultet på mobil — väntar en frame så DOM:en hinner uppdateras
            await Task.Delay(50);
            await JS.InvokeVoidAsync("scrollToSection", "section-result");
        }
        catch (Exception ex) { error = ex.Message; }
    }

    // ── Navigation ──────────────────────────────────────────────────────────
    private async Task ScrollTo(string sectionId)
    {
        activeSection = sectionId == "section-settings" ? "settings" : "result";
        await JS.InvokeVoidAsync("scrollToSection", sectionId);
    }

    private async Task NewCalculation()
    {
        result = null;
        error = null;
        activeSection = "settings";
        await JS.InvokeVoidAsync("scrollToSection", "section-settings");
    }

    // ── Chart-rendering ─────────────────────────────────────────────────────
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (shouldRenderChart && result is not null)
        {
            shouldRenderChart = false;
            await Task.Delay(50);
            var labels = result.Orders.Select(o => $"#{o.Index}").ToArray();
            var values = result.Orders.Select(o => (double)o.SizeFiat).ToArray();
            await JS.InvokeVoidAsync("renderPyramidChart", "pyramidChart", labels, values, resultIsShort);
        }
    }

    // ── Validering ──────────────────────────────────────────────────────────
    private List<string> Validate()
    {
        var errs = new List<string>();
        if (startPrice <= 0) errs.Add("Start Price måste vara > 0.");
        if (endPrice <= 0) errs.Add("End Price måste vara > 0.");
        if (orders <= 0) errs.Add("Orders måste vara > 0.");
        if (rFactor <= 1) errs.Add("R måste vara > 1.");

        if (isAmountMode)
        {
            if (totalAmount <= 0) errs.Add("Amount måste vara > 0.");
        }
        else
        {
            if (stopPrice <= 0) errs.Add("Stop Price måste vara > 0.");
            if (riskAmount <= 0) errs.Add("Risk Amount måste vara > 0.");
        }

        if (errs.Count > 0) return errs;

        // Pris-relationer beroende på läge
        if (!isShort)
        {
            if (startPrice <= endPrice) errs.Add("Long: Start Price måste vara > End Price.");
            if (!isAmountMode && endPrice <= stopPrice)
                errs.Add("Long: End Price måste vara > Stop Price.");
        }
        else
        {
            if (startPrice >= endPrice) errs.Add("Short: Start Price måste vara < End Price.");
            if (!isAmountMode && endPrice >= stopPrice)
                errs.Add("Short: End Price måste vara < Stop Price.");
        }
        return errs;
    }
}
