# Compatibility

## Confirmed against real Traktor Pro 4.5.1 (macOS)

- Outer container: `<NIXML><TraktorSettings><Entry Name="DeviceIO.Config.Controller" Value="<base64>">`
  -- identical structure/XPath to the 2014-era Traktor 2.x documentation.
- Inner binary chunk framing: 4-char ASCII tag + Int32 big-endian length,
  confirmed byte-for-byte against a real 664,254-byte settings file
  (round-trip: decode then re-encode produced an identical file).
- Full field layout for Device, DeviceData, DeviceTargetInfo, VersionInfo,
  MappingFileComment, DevicePorts, MidiDefinitionsContainer/MidiDefinition,
  MappingsContainer/MappingsList/Mapping/MappingSettings, and
  MidiNoteBindingList/MidiNoteBinding.
- `MappingInteractionMode.Trigger = 0` -- a real value not in the 2.x-era
  docs, observed in real one-shot command mappings (e.g. "Load Next").
- **Write path**: a file generated entirely by this library (one Deck A
  Play/Pause mapping, cloned settings from a real mapping, pointed at an
  unused MIDI note) was imported through Traktor's own Controller Manager
  on a real install and successfully controlled Deck A's Play/Pause over a
  virtual MIDI port. This is the strongest evidence available short of
  NI publishing their own format spec.

## Not yet confirmed

- The "master mapping" generator's per-command Controller Type/Interaction
  Mode defaults (see `MappingGenerator.PickDefaults`) have not been
  exhaustively import-tested across all 524 commands -- only Play/Pause
  specifically. If you hit a command that doesn't behave as expected after
  import, please open an issue with the command name and what happened.
- Several `MappingSettings` fields remain unlabelled ("Unknown*"). They're
  preserved opaquely (copied from a real mapping, never invented) rather
  than interpreted, so round-tripping and generating new mappings both work
  without needing to know what they mean -- but we can't rule out a field
  mattering for some control we haven't tested.
- Devices other than "Generic MIDI" (hardware-specific devices like S4 MK3)
  are untested. The schema should apply equally since it's the same
  Device/DeviceData frame regardless of hardware, but it hasn't been checked.

## Not automatable

Traktor Pro has no headless/Linux build and requires a real license, so CI
cannot actually run Traktor to validate a new version. The
`check-traktor-version.yml` workflow in this repo only detects *that* NI
shipped a new version (by diffing their published changelog) and opens an
issue -- someone with a real Traktor install still has to do the actual
`roundtrip-check` / `make-test-mapping` verification by hand and update this
file.

## Version history

| Traktor version | Status | Notes |
|---|---|---|
| 4.5.1 | Confirmed | round-trip + real import-test, see above |
| 4.5.0 and earlier 4.x | Assumed compatible | not individually tested |
| 3.x | Unknown | different Interaction Mode set per NI's own 2024/2025 release notes ("Trigger" additions, Pattern Player ids); likely needs its own validation pass |
| 2.x | Out of scope | that's Ivan Zlatev's original target; use his project directly |
