# Finds, in another version's ROM, every place zelda3's verification patches or hooks in the USA's (src/zelda_cpu_infra.c
# PatchRom, snes/cpu.c's BRK hooks): the start of a new tools/RomDiff/Versions/<Version>.cs. Each place is looked for by
# the USA's bytes around it (a window found once only), its original bytes compared; the unused space (FF) of the
# banks zelda3's added routines need is listed (check it is the disassembly's free space: an FF run may be data read). What is not found is said so: that version's code differs there (read
# its disassembly: the place moved, or the code is not in that version, as Japan 1.0's lacks the USA's clearing of
# ancilla_arr22/23).
#   python tools/RomDiff/find_version_places.py <USA rom> <other rom>
import sys

# (kind, USA SNES address, size checked, what) - kind: 'site' a patched place, 'hook' a BRK hook (snes/cpu.c),
# 'target' an address a hook jumps to or reads, 'free' the unused space zelda3 writes its routines into (its bank)
PLACES = [
    ('site', 0x06E434, 9, 'uninitialized read: the branch after the load (rom+0x36434)'),
    ('site', 0x02F4A7, 3, 'BufferAndBuildMap16Stripes_Y store 1 (STA $0500,X)'),
    ('site', 0x02F4B5, 3, '  store 2'),
    ('site', 0x02F3DD, 3, '  store 3'),
    ('site', 0x02F3EF, 3, '  store 4'),
    ('free', 0x02FF6E, 12, '  its guard (bank 02)'),
    ('site', 0x0DBA71, 3, 'random numbers: the call site'),
    ('free', 0x0DFFC1, 16, '  the routine (bank 0D)'),
    ('site', 0x1BC0F1, 4, 'SmashRockPile_fromLift: JSL Overworld_DoMapUpdate32x32_B'),
    ('free', 0x0DFFD8, 19, '  the routine keeping R0/R2 (any bank: called long)'),
    ('site', 0x1DF9B9, 1, 'TalkingTree_SpitBomb (rom+0xef9b9)'),
    ('site', 0x1BF107, 3, 'Palette_AgahnimClone keeps X (rom+0xdf107)'),
    ('site', 0x06B2B7, 5, 'Smithy_Frog keeps X (rom+0x332b7)'),
    ('site', 0x08C3FE, 2, 'the ancilla code reads the sound chip: $0648 (rom+0x443fe)'),
    ('site', 0x08C607, 2, '  (rom+0x44607)'),
    ('site', 0x099D0C, 5, 'AncillaAdd_AddAncilla_Bank09 keeps R14 (rom+0x49d0c)'),
    ('site', 0x008888, 1, 'LoadSongBank: RTS (rom+0x888)'),
    ('site', 0x02C7E6, 2, 'CleanUpAndPrepDesertPrayerHDMA: 0x1df'),
    ('site', 0x0DDFAD, 2, 'Hud_Rebuild instead of Hud_UpdateOnly'),
    ('site', 0x00E589, 2, 'Decomp_spr call (sheets under 12)'),
    ('free', 0x00E852, 9, '  its check (bank 00)'),
    ('target', 0x00E772, 3, '  Decomp_spr_low'),
] + [('site', a, 2, f'door debris / ancilla variable moved ({what})') for a, what in [
    (0x01CFC7, '3b6'), (0x01D29E, '3b6'), (0x089795, '3b6'), (0x0897A4, '3b6'), (0x08A0A2, '3b6'), (0x08EDCB, '3b6'),
    (0x099AA7, '3b6'), (0x089798, '3b7'), (0x0897A7, '3b7'), (0x01CFD8, '3ba'), (0x01D2AF, '3ba'), (0x08A09A, '3ba'),
    (0x08EDC6, '3ba'), (0x099AA2, '3ba'), (0x01CFB3, '3be'), (0x01D2BB, '3be'), (0x08A0B8, '3be'), (0x089FBA, '3c0'),
    (0x089FC1, '3c0'), (0x098158, '3c0'), (0x099C4A, '3c0'), (0x089FC4, '3c2'), (0x089FC7, '3c2'), (0x08A0AF, '3c2'),
    (0x08AB7D, '3c2'), (0x08ABA8, '3c2'), (0x08ABB7, '3c2'), (0x08AE93, '3c2'), (0x08BAE3, '3c2'), (0x08BB00, '3c2'),
    (0x08F42A, '3c2'), (0x098149, '3c2'), (0x098E0B, '3c2'), (0x098EBD, '3c2'), (0x09920B, '3c2'), (0x09931F, '3c2'),
    (0x099880, '3c2'), (0x099C45, '3c2'), (0x09816C, 'arr23 d2'), (0x09816F, 'arr22 3e1'), (0x0FFDE1, 'arr22 3e1'),
    (0x0FFDE8, 'arr22 3e1'), (0x0FFDEB, 'arr23 d2'), (0x0FFDEE, 'arr23 d2'), (0x0FFDF7, 'arr23 d2'), (0x0FFDFA, 'arr23 d2'),
]] + [('hook', a, 1, what) for a, what in [
    (0x05DEC7, 'Uncle_AtHome'), (0x09BE5E, 'Overlord05_FallingStalfos'), (0x1AF9A4, 'Lanmola_SpawnShrapnel'),
    (0x1E8A46, 'Helmasaur'), (0x1E8A52, 'Helmasaur'), (0x09A966, 'Follower_AnimateMovement'),
    (0x1DE0E5, 'GreatCatfish'), (0x06D0B6, 'Sprite_CommonItemPickup'), (0x06D0C6, 'Sprite_CommonItemPickup'),
    (0x1D8F29, 'adc'), (0x1DDBD3, 'adc'), (0x1DF856, 'adc'), (0x1E88DA, 'adc'), (0x06ED0B, 'adc'), (0x1DC812, 'adc'),
    (0x09B46C, 'adc'), (0x09B478, 'adc'), (0x09B468, 'sbc'), (0x09B46A, 'sbc'), (0x09B474, 'sbc'), (0x09B476, 'sbc'),
    (0x09B60C, 'sbc'), (0x08F708, 'scratch_c'), (0x1DCDEB, 'Y destroyed'), (0x07B269, 'Link_APress_LiftCarryThrow'),
]] + [('target', a, 1, what) for a, what in [
    (0x05DEB0, 'Uncle_AtHome reads its table'), (0x05DEEA, 'Uncle_AtHome jumps'), (0x1DE164, 'GreatCatfish jumps'),
    (0x07B280, 'Link_APress_LiftCarryThrow returns'),
]]

# The frame's places, by their own instructions (their surroundings differ between versions: the NMI's register
# writes are in another order in the France one): (what, the bank searched, the bytes, the place's offset in them).
# The NMI's end comes before the IRQ's in bank 00, and both end alike: the first place found is the one.
FRAME_PLACES = [
    ('FramePlaces.MainLoopWait    (MainGameLoop: LDA $12 : BEQ)', 0x00, bytes.fromhex('a5 12 f0 fc'), 0),
    ('FramePlaces.NmiBody         (SEP #$30 : LDA RDNMI)', 0x00, bytes.fromhex('e2 30 ad 10 42'), 2),
    ('FramePlaces.NmiReturn       (REP #$30 : PLB PLD PLY PLX PLA RTI)', 0x00, bytes.fromhex('c2 30 ab 2b 7a fa 68 40'), 0),
    ('FramePlaces.IrqThreadReturn (STX $1F0A : PLB ... RTI)', 0x00, bytes.fromhex('8e 0a 1f ab 2b 7a fa 68 40'), 3),
    ('FramePlaces.PolyhedralThread (Polyhedral_RunThread: LDA $00 : BEQ, its direct page $1F00)', 0x09, bytes.fromhex('a5 00 f0 fc'), 0),
]

WINDOWS = [(8, 8), (12, 12), (16, 16), (4, 12), (12, 4), (24, 24), (6, 6), (32, 32), (3, 8), (8, 3), (2, 6), (6, 2)]


def load(path):
    data = open(path, 'rb').read()
    return data[0x200:] if (len(data) & 0xfffff) == 0x200 else data


def offset(address):
    return ((address >> 16) & 0x7f) * 0x8000 + (address & 0x7fff)


def address(off):
    return (off // 0x8000) << 16 | (off % 0x8000) | 0x8000


def find(usa, other, at):
    for before, after in WINDOWS:
        window = usa[at - before:at + after]
        hits = []
        i = other.find(window)
        while i != -1 and len(hits) < 2:
            hits.append(i)
            i = other.find(window, i + 1)
        if len(hits) == 1:
            return hits[0] + before
    return None


SHORT_WINDOWS = [(2, 4), (3, 3), (1, 5), (4, 2), (0, 6), (5, 1), (2, 3), (3, 2)]


def guess(usa, other, at, deltas):
    """Short windows (an operand moved inside the longer ones): each place they hit is a candidate; the one whose
    shift is closest to the shifts already found in that bank wins."""
    candidates = {}
    for before, after in SHORT_WINDOWS:
        window = usa[at - before:at + after]
        i = other.find(window)
        while i != -1:
            candidates[i + before] = candidates.get(i + before, 0) + 1
            i = other.find(window, i + 1)
    if not candidates or not deltas:
        return None
    deltas = sorted(deltas)
    median = deltas[len(deltas) // 2]
    best = min(candidates, key=lambda c: (abs((c - at) - median), -candidates[c]))
    return best if abs((best - at) - median) <= 0x40 else None


def free_runs(rom, bank, need):
    start = bank * 0x8000
    runs, i = [], start
    while i < start + 0x8000:
        if rom[i] == 0xff:
            j = i
            while j < start + 0x8000 and rom[j] == 0xff:
                j += 1
            # the run's first bytes may end an instruction's operand (JMP $FF5B: 4C 5B FF): from its third on
            if j - (i + 2) >= need:
                runs.append(f'{address(i + 2):06X} ({j - i - 2} bytes)')
            i = j
        else:
            i += 1
    return runs


def main():
    usa, other = load(sys.argv[1]), load(sys.argv[2])
    missing = 0
    deltas = {}   # the shifts found in each bank, for the guesses
    for kind, us, size, what in PLACES:
        if kind != 'free':
            here = find(usa, other, offset(us))
            if here is not None:
                deltas.setdefault(us >> 16, []).append(here - offset(us))
    for what, bank, code, at in FRAME_PLACES:
        hits = [i for i in range(bank * 0x8000, (bank + 1) * 0x8000 - len(code)) if other[i:i + len(code)] == code]
        found = f'{address(hits[0] + at):06X}' if hits else 'not found: read the disassembly'
        print(f'frame   {found:7}  {what}')
    print()
    print(f'{"kind":7} {"USA":7} {"here":7} {"delta":>6}  check  what')
    for kind, us, size, what in PLACES:
        if kind == 'free':
            same = all(b == 0xff for b in other[offset(us):offset(us) + size])
            runs = free_runs(other, us >> 16, size)
            print(f'{kind:7} {us:06X}  {"same" if same else "taken":7} {"":6}  {"":5}  {what}; unused space there: '
                  + (', '.join(runs[-3:]) or 'none'))
            continue
        here, how = find(usa, other, offset(us)), ''
        if here is None:
            here, how = guess(usa, other, offset(us), deltas.get(us >> 16, [])), '  <- a guess: check it'
        if here is None:
            missing += 1
            print(f'{kind:7} {us:06X}  {"?":7} {"":6}  {"":5}  {what}  <- not found: read the disassembly')
            continue
        ok = usa[offset(us):offset(us) + size] == other[here:here + size]
        print(f'{kind:7} {us:06X}  {address(here):06X} {here - offset(us):+6d}  {"same" if ok else "DIFF":5}  {what}{how}')
    print(f'\n{missing} place(s) to find by hand. Moved hooks go in HookSites, moved targets in HookTargets; a site whose '
          'bytes differ (DIFF) was found but changed: check it in the disassembly before patching it.')


if __name__ == '__main__':
    main()
