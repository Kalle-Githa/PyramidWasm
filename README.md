# PyramidWasm

En Blazor WebAssembly-app som beräknar pyramid-positioner för trading. Hela
applikationen körs i webbläsaren — C# kompileras till WebAssembly och behöver
inget backend.

## Vad appen gör

En "pyramid" är en serie limit-ordrar som fördelas över ett prisintervall.
Storleken på varje order ökar geometriskt med en faktor `r`, så att största
delen av positionen ligger på de sämsta priserna (botten för longs, toppen
för shorts). Det ger ett bättre snittpris än en jämn fördelning.

Appen stödjer två lägen:

- **Risk-läge** — du anger stop-loss och hur mycket du tillåter dig att
  förlora. Appen räknar baklänges från det till total positionsstorlek.
- **Belopp-läge** — du anger ett fast belopp som ska fördelas geometriskt
  över intervallet. Ingen stop-loss inblandad.

Båda lägena fungerar för long och short.

## Stack

- **.NET 10** / **C#**
- **Blazor WebAssembly** (Standalone, ingen backend)
- **Chart.js** via JS interop för orderfördelning
- **DM Sans** + **JetBrains Mono** för UI
- Tänkt deployment-target: **Azure Static Web Apps**

## Arkitektur

```
PyramidWasm/
├── Core/
│   ├── Interfaces/      IPyramidCalculator
│   ├── Services/        PyramidCalculator   (matematiken)
│   └── Models/          PlannedOrder, PyramidResult
├── Layout/              MainLayout.razor
├── Pages/               Pyramid.razor (+ code-behind .razor.cs)
└── wwwroot/             index.html, css/, js/, images/
```

`PyramidCalculator` är registrerad som singleton via DI i `Program.cs`:

```csharp
builder.Services.AddSingleton<IPyramidCalculator, PyramidCalculator>();
```

Sidan injicerar interfacet, inte den konkreta klassen, vilket gör att
beräkningen lätt kan bytas ut eller mockas i tester.

## Beräkningen i korthet

Risk-läget fungerar i tre steg, eftersom vi inte vet totalstorleken förrän vi
vet det viktade snittpriset:

1. Bygg "temp"-ordrar med totalstorlek 1.0 enligt geometrisk fördelning.
2. Räkna ut viktat snittpris och avstånd till stop. Total position blir
   `riskAmount / distance`.
3. Skala temp-ordrarna proportionellt till verklig storlek. Sista ordern
   absorberar avrundningsfel så summan stämmer exakt.

Mängd (`Quantity`) avrundas till 6 decimaler för att undvika att
avrundningsfel ackumuleras vid höga priser.

## Köra lokalt

```bash
dotnet run
```

Visual Studio: öppna `PyramidWasm.sln` och tryck F5.

Krav: .NET 10 SDK.

## Status

Personligt projekt under utveckling.
