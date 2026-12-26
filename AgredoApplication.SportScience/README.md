# AgredoApplication.SportScience

Sportwissenschaftliche Berechnungen ohne Abhängigkeiten. Jedes Ergebnis nennt seine Methode, seine Quelle und, wo die Studie sie angibt, seine Ungenauigkeit.

| Ordner | Aufgabe |
|---|---|
| `Profiles` | Angaben zur Person, alle freiwillig |
| `Evidence` | Quellen |
| `Estimation` | Schätzwerte aus dem Profil, erweiterbar über `IProfileEstimator` |
| `Energy` | MET-Werte und Energieverbrauch von Aktivitäten |
| `Equipment` | auflegbare Gewichte aus Stange und Scheiben |
| `Load` | Trainingsbelastung aus Anstrengung und Dauer |
| `Volume` | Sätze pro Muskel und Woche |
| `Guidelines` | Vergleich mit der WHO-Empfehlung |
| `Trends` | Prognose aus gemessenen Leistungen |

```csharp
var engine = EstimationEngine.CreateDefault();
var results = engine.Evaluate(new BodyProfile { Age = 35, WeightKg = 80 });
// results: ein Eintrag je Kennzahl, mit Schätzwert oder den fehlenden Angaben
```

## Erweitern

Für eine neue Methode `IProfileEstimator` implementieren und an `EstimationEngine` übergeben. Gibt es für eine Kennzahl mehrere passende Methoden, gewinnt die mit der höchsten `Priority`. Eine neue Kennzahl braucht nur eine neue `Metric`.

## Grenzen

Die Formeln beschreiben Durchschnitte gesunder Erwachsener. Sie ersetzen keine Messung und keine ärztliche Beratung. Unter 18 Jahren liefert das Paket bewusst keine Schätzwerte.
