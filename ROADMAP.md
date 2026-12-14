# Roadmap

Sims Corse 1.0.0 shipped with a deliberate scope. This file is the living
backlog — bugs, quirks, and wishlist. The issue tracker mirrors it.

## 🐛 Bugs (none known at 1.0.0)

The full regression pass (fresh database + production data) closed the
remaining known issues. New finds go here first.

## ⚠ Quirks (documented, intentional)

- Parts staged while editing an old log attach to that log — features, not
  accidents.
- Buttons don't disable on invalid input; guard messages report refusals.
- Legacy ledger rows (pre-1.0.0) lack cost snapshots; roll-ups use current
  cost for them.
- Spec-sheet view-model lacks change notification — the oldest code in the
  app (v0.2.0), works via view-side re-pointing; modernize someday.
- Schedule↔log pairing is exact-string on task names.

## 💡 Wishlist (priority order, rough)

1. **Computed parts-total on maintenance logs** from ledger snapshots —
   "$12 parts + $40 labor = $52" on the history grid and expanded details.
2. Generated vector art per bike (styled line-art diagrams from photos).
3. Dashboard within-tier urgency ranking.
4. Backup/restore of the database from inside the app.
5. Export/print service history (PDF or HTML).
6. Gauge caption shrink-to-fit for long task names.
7. Enum display converter.
8. Multi-user notes / shared garage mode (far future).

## 🏁 v3.x fun shelf (explicitly parked)

Animated needle sweeps, gauge glow rings, cluster skins, mode morphing.
Restraint is a design principle until it isn't — this release is for fun.

## Not going to happen (decided)

- Disable-until-valid buttons (won't fix).
- OEM parts-table imports per bike (rejected early — the spec sheet holds
  the numbers that matter).
