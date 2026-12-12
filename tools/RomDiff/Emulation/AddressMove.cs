namespace RomDiff.Emulation;

/// <summary>A place of the USA's code (as zelda3 knows it) and where it is in another version (SNES addresses).</summary>
public readonly record struct AddressMove(int Usa, int Here, string What);
