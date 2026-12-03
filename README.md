# traktor4-tsi

A clean-room C# library and CLI for reading and writing **Traktor Pro 4.x**
`.tsi` controller-mapping files, built by the team behind
[ResidentSet](https://residentset.com) (a DJ/MIR product that automates
Traktor over MIDI as part of a preview-mix engine).

## Why this exists

The `.tsi` binary mapping format was reverse-engineered for Traktor Pro 2.x
back in 2014 ([Ivan Zlatev](https://github.com/ivanz/TraktorMappingFileFormat),
AGPL-3.0) and extended for 3.3 by the [cmdr](https://github.com/cmdr-editor/cmdr)
editor (GPL-3.0, Windows-only .NET Framework). Neither documents Traktor 4,
and the frameworks they're built on don't run cross-platform. We needed to
generate and verify real `.tsi` mappings for our own product and found no
up-to-date, cross-platform, permissively-licensed way to do it -- so we built
one and are giving it back.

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
    Controller Manager.
- **`data/traktor_commands_catalog_v4.5.1.json`** -- every command Traktor
  Pro 4.5.1's Controller Manager offers, with the id a `.tsi` carries for
  each. Sourced from [Interaktiv Audio](https://interaktivaudio.com/traktor-commands)
  (CC BY 4.0), who verified it against real Traktor import/export for their
  own commercial product -- not decompiled, not guessed.

## A generated master mapping, ready to import

A pre-built master mapping (all 524 commands, 877 In+Out bindings on
sequential MIDI CCs) is attached to the latest
[release](../../releases/latest) for anyone who just wants a starting point
without building anything. Import it via Traktor's Controller Manager ->
**Add...** -> **Import**, assign your In/Out ports, then refine the handful
of controls you actually use -- it is deliberately generic, not a finished
performance mapping.

## Status: CLI-only today, GUI planned

This targets DJs, most of whom have no reason to touch a command line.
A proper cross-platform GUI (pick a file, generate a mapping, done) is
planned -- tracked in [issues](../../issues). Until then, the CLI commands
above are usable as-is if you're comfortable with a terminal.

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
