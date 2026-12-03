namespace Traktor4Tsi.Core.Format;

// All enum values below are taken from Ivan Zlatev's reverse-engineering of
// the Traktor Pro 2.x mapping format (github.com/ivanz/Traktor.Mapping,
// AGPL-3.0, last updated 2015), reimplemented clean-room here in C# under
// MIT. They are being validated against real Traktor Pro 4.5.1 files as
// part of this project -- see docs/COMPATIBILITY.md for what's confirmed
// vs. still assumed.

public enum DeviceTarget
{
    Focus = 0,
    DeckA = 1,
    DeckB = 2,
    DeckC = 3,
    DeckD = 4,
}

public enum MappingControllerType
{
    Button = 0,
    FaderOrKnob = 1,
    Encoder = 2,
    Led = 65535,
}

public enum MappingInteractionMode
{
    /// <summary>
    /// Not in ivanz's original TP2.x-era enum (which started at Toggle=1) --
    /// confirmed empirically against real Traktor Pro 4.5.1 data: one-shot
    /// commands like "Load Next" use value 0 here. Traktor 4's Controller
    /// Manager UI calls this "Trigger". A real format addition since 2.x,
    /// not a guess.
    /// </summary>
    Trigger = 0,
    Toggle = 1,
    Hold = 2,
    Direct = 3,
    Relative = 4,
    Increment = 5,
    Decrement = 6,
    Reset = 7,
    Output = 8,
}

public enum MappingTargetDeck
{
    DeviceTarget = -1,
    AorFx1orRemixDeck1Slot1OrGlobal = 0,
    BorFx2orRemixDeck1Slot2 = 1,
    CorFx3orRemixDeck1Slot3 = 2,
    DorFx4orRemixDeck1Slot4 = 3,
    RemixDeck2Slot1 = 4,
    RemixDeck2Slot2 = 5,
    RemixDeck2Slot3 = 6,
    RemixDeck2Slot4 = 7,
    RemixDeck3Slot1 = 8,
    RemixDeck3Slot2 = 9,
    RemixDeck3Slot3 = 10,
    RemixDeck3Slot4 = 11,
    RemixDeck4Slot1 = 12,
    RemixDeck4Slot2 = 13,
    RemixDeck4Slot3 = 14,
    RemixDeck4Slot4 = 15,
}

public enum MappingType
{
    In = 0,
    Out = 1,
}

public enum MappingResolution
{
    Fine = 0x0000803C,
    Min = 0x0000803D,
    Default = 0x0000803D,
    Coarse = 0x0000003E,
    Switch = 0x0000003F,
}

public enum MidiEncoderMode
{
    Mode3FhTo41h = 0,
    Mode7FhTo01h = 1,
}

/// <summary>
/// What area of Traktor a command targets. Distinct from
/// <see cref="MappingTargetDeck"/>, which is the specific deck/slot slot
/// chosen for a given mapping instance.
/// </summary>
public enum TargetType
{
    Unknown,
    Global,
    Track,
    Remix,
    Fx,
}
