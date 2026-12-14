# Sims Corse — RedlineGarage

A garage manager for a Ducati fleet: records with integrity, inventory with a
ledger, and a dashboard that belongs on the bike.

**Sims Corse** is a standalone WPF desktop app for managing real motorcycles —
per-bike specs, maintenance history and service schedules, rebuild projects,
parts inventory with signed stock movements, technical diagrams with live
callouts, and a fleet dashboard styled after a 2002 Ducati 748 instrument
cluster (the owner's own bike, photographed for reference).

![Fleet dashboard](docs/screenshots/fleet-dashboard.png)

## Features

### Fleet dashboard
Every active bike at a glance — sections ordered worst-first, health LEDs
(red/amber/green), and tachometer-style interval gauges: green arc while OK,
amber at 80% of the interval, redline band at overdue. One click expands a
service row to details and MARK DONE, which pre-fills a real maintenance
entry — completions are always documented, cost and parts included.

### Bikes & spec sheets
Per-bike profiles with photos, odometers, and spec sheets — battery, tires,
plugs, oil, chain, sprockets, fuel — with seeded spec groups. Archiving is
soft: deactivated bikes leave the dashboard but keep their records.

### Maintenance
Date, odometer, task, cost, hours, notes, who did the work (self or shop),
with a shops editor, service-interval schedules, and full history management:
edit, delete (with automatic stock reversal), parts staging per visit,
attach-parts-after-the-fact, and a parts-used column on every entry.

### Projects
Rebuild/restoration projects per bike: tasks, budgets, dates. Booking parts
against a project writes the same signed ledger rows; RETURN TO STOCK reverses
them; cost roll-ups use **booking-time** part costs (snapshotted), so history
doesn't rewrite when prices change.

### Inventory & the ledger law
Parts with locations (cabinet/shelf/box/bin), minimum quantities with
low-stock surfacing, and one rule enforced everywhere: **every stock change
flows through a signed `PartUsage` row** — manual adjustments, maintenance,
projects, initial stock. Quantity on hand is reconstructible from the ledger
alone; deleting a log or project reverses its rows.

### Diagrams & links
Your own photo (or any image) of the bike, with callout pins placed by click,
reading **live values from the spec sheet**. Pin positions are anchored to
the image itself, so they survive any window size. The LINKS tab holds
manuals, parts catalogues (local file paths open your PDF reader), forums,
and cheat sheets.

## Tech

- **WPF on .NET 10**, C#, MVVM without frameworks (hand-rolled view-models and `RelayCommand`)
- **EF Core 10** on SQL Server Express; all migrations committed and replayable
- .NET code: `RedlineGarage.Core` (models/services), `RedlineGarage.Data` (EF, migrations), `RedlineGarage.App` (WPF)

### Design notes
Dark Ducati-Corse theme (carbon panels, CorseRed accents, semantic
green/amber/red). The dashboard's gauge craft is derived from the owner's own
**2002 Ducati 748** cluster — the final model year of the 748 line — with
structural layout cues from the 2025 Panigale V4 TFT. No animations, no
chrome-for-chrome's-sake: restraint as a principle.

### Known limits (documented deliberately)
- Parts staged while **editing an old log** add fresh ledger rows to it —
  intentional: parts discovered after a service still belong to that service.
- Legacy ledger rows created before v1.0.0 lack cost snapshots and fall back
  to the part's current cost in roll-ups.
- Buttons don't disable on invalid input — guard messages report refusals
  instead (deliberate UX choice).
- Schedule↔log pairing is exact-string on task names.

## Setup

1. **SQL Server Express** (named instance `SQLEXPRESS`; enable the SQL Browser
   service if connecting by name).
2. Clone, restore, build: `dotnet build`
3. Copy `appsettings.example.json` → `appsettings.json`, set your connection
   string (database `GarageApp`).
4. `dotnet ef database update --project RedlineGarage.Data --startup-project RedlineGarage.App`
5. `dotnet run --project RedlineGarage.App`

## Roadmap

Post-1.0 work lives in the issue tracker and `ROADMAP.md` — small polish,
wishlist features, and a "fun shelf" of animated cluster effects for some
future 3.x.

## License

MIT — see [LICENSE](LICENSE).
