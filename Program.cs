using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using PyramidWasm;
using PyramidWasm.Core.Interfaces;
using PyramidWasm.Core.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

// ===== 1. Root-komponenter =====
// Talar om för Blazor vilken komponent som ska renderas i index.html
// (#app) och var <head>-innehåll från PageTitle-komponenter ska hamna.
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// ===== 2. DI-registreringar =====
// Här registreras applikationens services. Singleton räcker eftersom
// kalkylatorn är stateless — samma instans kan delas av alla komponenter.
builder.Services.AddSingleton<IPyramidCalculator, PyramidCalculator>();

await builder.Build().RunAsync();
