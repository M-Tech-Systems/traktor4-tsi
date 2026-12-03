# traktor4-tsi

A clean-room C# library, CLI, and cross-platform GUI for reading and writing
**Traktor Pro 4.x** `.tsi` controller-mapping files, built by the team behind
[ResidentSet](https://residentset.com) (a DJ/MIR product that automates
Traktor over MIDI as part of a preview-mix engine). The GUI covers both bulk
operations (verify/inspect a file, generate a full mapping) and a complete
per-field mapping editor, so DJs who have no reason to touch a command line
can still build and tweak mappings by hand.

## Screenshots

| Quick Actions (bulk ops) | Mapping Editor (per-field) | Help (in-app docs) |
|---|---|---|
| ![Quick Actions tab](docs/screenshots/quick-actions.png) | ![Mapping Editor tab](docs/screenshots/mapping-editor.png) | ![Help tab](docs/screenshots/help.png) |

## Why this exists

The `.tsi` binary mapping format was reverse-engineered for Traktor Pro 2.x
back in 2014 ([Ivan Zlatev](https://github.com/ivanz/TraktorMappingFileFormat),
AGPL-3.0) and extended for 3.3 by the [cmdr](https://github.com/cmdr-editor/cmdr)
editor (GPL-3.0, Windows-only .NET Framework). Neither documents Traktor 4,
and the frameworks they're built on don't run cross-platform. We needed to
generate and verify real `.tsi` mappings for our own product and found no
up-to-date, cross-platform, permissively-licensed way to do it -- so we built
one and are giving it back.

**This library, CLI, and GUI are open source starting now** -- MIT-licensed,
free to use, fork, modify, and build on immediately, no waiting period and
no strings attached. [ResidentSet](https://residentset.com), the commercial
DJ/MIR product that motivated this work, stays a separate, closed-source
product built *using* this repo -- it is not the other way around, and this
repo doesn't become proprietary if ResidentSet changes. The two are
independent: this code is yours to use regardless of what happens to our
commercial product.

**What's confirmed, not guessed:** the outer XML container, the inner
binary chunk framing, and every field layout in this repo were verified
byte-for-byte against real Traktor Pro 4.5.1 files on a real Mac install --
decode, re-encode, compare. A file this library generates from scratch was
also imported through Traktor's own Controller Manager and controlled a
real deck. See `docs/COMPATIBILITY.md` for exactly what's been proven vs.
still assumed.

**Maintenance:** we intend to keep this current as long as ResidentSet is a
going concern -- we have our own practical reason to (our product depends on
it). If ResidentSet stops, we can't promise this keeps getting updated, but
per our own standing policy we'll open-source anything of ours that's
shutting down rather than let it go dark, so this repo (or ResidentSet's
own Traktor-automation code) would end up here either way.

## What's in here

- **`Traktor4Tsi.Core`** -- the library: TLV binary reader/writer, every
  record type (Device, Mapping, MappingSettings, MIDI definitions/bindings),
  the outer XML+base64 container, and a generator that builds a mapping
  covering an entire command catalog.
- **`Traktor4Tsi.Cli`** -- a command-line tool:
  - `roundtrip-check <file>` -- read-only: proves a file decodes and
    re-encodes byte-identical, before you trust anything else this tool does.
  - `inspect <file>` -- read-only: dumps every parsed field for a file.
  - `make-test-mapping <source> <output>` -- builds a minimal, portable,
    non-personal one-control test mapping, for import-testing that the
    *write* path actually works in real Traktor.
  - `generate-full-mapping <template> <catalog.json> <output>` -- builds a
    "master mapping" covering every command in the catalog (877 mappings
    for the 524-command v4.5.1 catalog: 417 In + 460 Out), each on its own
    MIDI CC slot, as a generic starting point to refine per-control in
    Controller Manager. Every command targets a single instance (Deck A /
    FX Unit 1) -- fine for commands with no per-instance meaning, but a
    real limitation for anything deck- or FX-unit-scoped (confirmed
    against a real Traktor Pro 4.5.1 live test, 2026-12-03: there is no
    way to drive a second deck from this mapping alone).
  - `generate-quad-mapping <template> <catalog.json> <output>` -- same
    idea, but every command whose catalog `target` is `"deck"` gets 4
    instances (Decks A/B/C/D, Traktor's own deck ceiling) and every
    `"FX unit"`-target command gets 4 instances (FX 1/2/3/4), each on its
    own new CC slot (1968 mappings total for the v4.5.1 catalog, including
    the hotcue-value expansion below). Deck
    A / FX 1 keep the exact same CC assignments `generate-full-mapping`
    would produce, so an already-imported master mapping's bindings don't
    move -- this just adds the missing B/C/D and FX 2/3/4 instances.
    Commands with no per-instance meaning (global settings, browser
    actions, etc.) and Remix Deck commands (their own, separate
    4-decks-x-4-slots addressing) stay single-instance either way.
    "Select/Set+Store Hotcue" additionally gets its own value axis --
    its catalog entry documents 8 discrete values (HotCue 1-8), each
    needing its own mapping instance the same way a second deck does --
    so it ends up with 8 hotcues x 4 decks = 32 instances per direction,
    the full exposed surface up to Traktor's own 8-hotcue ceiling.
- **`data/traktor_commands_catalog_v4.5.1.json`** -- every command Traktor
  Pro 4.5.1's Controller Manager offers, with the id a `.tsi` carries for
  each. Sourced from [Interaktiv Audio](https://interaktivaudio.com/traktor-commands)
  (CC BY 4.0), who verified it against real Traktor import/export for their
  own commercial product -- not decompiled, not guessed.
- **`Traktor4Tsi.Gui`** -- a cross-platform desktop app (Avalonia, Mac/
  Windows/Linux) wrapping the same four operations above with file pickers
  and a results pane, for DJs who have no reason to touch a command line.
  Run it with `dotnet run --project src/Traktor4Tsi.Gui`.

## A generated mapping, ready to import

Two pre-built mappings are attached to the latest
[release](../../releases/latest) for anyone who just wants a starting point
without building anything:

- **`quad-mapping.tsi`** (recommended) -- all 524 commands, every
  deck-scoped command on Decks A/B/C/D and every FX-unit-scoped command on
  FX 1/2/3/4 (1968 bindings). The full exposed surface up to Traktor's own
  4-deck ceiling, built so you never have to come back to Controller
  Manager just to add a second (or third, or fourth) deck or FX unit
  later -- including all 8 hotcues x 4 decks for "Select/Set+Store Hotcue".
- **`master-mapping.tsi`** -- the older, single-instance-per-command
  version (877 bindings: Deck A / FX Unit 1 only), kept for anyone who
  specifically wants the smaller file.

Import via Traktor's Controller Manager -> **Add...** -> **Import**, assign
your In/Out ports, then refine the handful of controls you actually use --
both are deliberately generic, not a finished performance mapping.

## Running via Docker

A container image covers the CLI (file-in, file-out operations need no
display). The GUI is deliberately out of scope here -- see
[issue discussion](../../issues/2) for why.

```sh
docker build -t traktor4-tsi .
docker run --rm -v "$PWD:/data" traktor4-tsi roundtrip-check /data/Settings.tsi
docker run --rm -v "$PWD:/data" traktor4-tsi generate-full-mapping \
  /data/Settings.tsi /app/data/traktor_commands_catalog_v4.5.1.json /data/master-mapping.tsi
docker run --rm -v "$PWD:/data" traktor4-tsi generate-quad-mapping \
  /data/Settings.tsi /app/data/traktor_commands_catalog_v4.5.1.json /data/quad-mapping.tsi
```

The catalog JSON ships inside the image at `/app/data/traktor_commands_catalog_v4.5.1.json`;
mount your own `.tsi` files (and an output directory) via `-v`.

## The "M-Tech phosphor terminal" look

Every GUI/TUI we build carries the same visual identity: a dark background
and monospace phosphor-green text by default (classic terminal look), with
an **Amber phosphor** toggle for anyone who prefers that instead, and an
entirely optional **Retro CRT effects** toggle (scanlines + glow) for
anyone who wants it -- off by default, never forced on. `App.axaml` in
`Traktor4Tsi.Gui` defines this as reusable `DynamicResource` brushes
(`PhosphorBrush`, `PhosphorDimBrush`, `TerminalBackgroundBrush`); copy that
resource block and the `Application.Styles` below it into any other
Avalonia project to carry the same look over.

## Format notes for contributors

- Big-endian throughout: every int/float is 4 bytes, big-endian; "wide
  strings" are an Int32BE character count followed by that many UTF-16
  Big-Endian characters.
- Every chunk is `<4-char ASCII tag><Int32BE length><payload>`.
- `MappingInteractionMode.Trigger = 0` is a real addition since the 2.x-era
  docs (confirmed against real 4.5.1 data, not guessed) -- Traktor 4's UI
  calls this "Trigger" and it's not in Ivan Zlatev's original enum.
- Several `MappingSettings` fields are still unlabelled ("Unknown*") from
  the original reverse-engineering and preserved opaquely. PRs narrowing
  these down with evidence (a before/after file diff from a specific
  Controller Manager change) are very welcome.

## License

MIT. See `LICENSE` for attribution notes on the prior art this was informed
by, and the command catalog's CC BY 4.0 sourcing.
