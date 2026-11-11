# Bokningssystem för SXX Maskin

Individuell uppgift i PROG26. Konsolapplikation i C#/.NET som bokar ett ledigt utrustningsexemplar eller nekar bokningen om inget är tillgängligt.

## Körning

Kräver .NET 10 SDK.

Öppna mappen med projektfilen `.csproj` och kör:

```bash
dotnet run
```

## Verifiering

Programmet kör automatiskt två scenarier:

1. Ett ledigt exemplar bokas och en bekräftelse visas.
2. Ett nytt försök för samma period nekas.

Efter körningen ska endast en bokning finnas sparad.

## Avgränsningar

Data lagras i minnet. Inloggning, giltig hyresperiod och framtaget pris förutsätts. Verkligt samtidiga bokningsförsök ingår inte.

## Diagram

Redigerbara PlantUML-filer finns i mappen `diagrams`. Analys och verifieringsresultat finns i inlämningsdokumentet.
