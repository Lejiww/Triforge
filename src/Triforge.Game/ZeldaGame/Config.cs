using System;
using System.Collections.Generic;
using System.IO;

namespace Triforge.ZeldaGame;

public enum KeyCommand
{
    Null = 0,
    Controls = 1,
    Controls_Last = Controls + 11,
    Load = 13,
    Load_Last = Load + 19,
    Save = 33,
    Save_Last = Save + 19,
    Replay = 53,
    Replay_Last = Replay + 19,
    LoadRef = 73,
    LoadRef_Last = LoadRef + 19,
    ReplayRef = 93,
    ReplayRef_Last = ReplayRef + 19,
    CheatLife = 113,
    CheatKeys,
    CheatEquipment,
    CheatWalkThroughWalls,
    ClearKeyLog,
    StopReplay,
    Fullscreen,
    Reset,
    Pause,
    PauseDimmed,
    Turbo,
    ReplayTurbo,
    WindowBigger,
    WindowSmaller,
    DisplayPerf,
    ToggleRenderer,
    VolumeUp,
    VolumeDown,
    Total,
}

/// <summary>
/// Ported from zelda3-reference/src/config.c. SDL keycodes are replaced by <see cref="KeyCode"/> values
/// (all below 0x200, so REMAP_SDL_KEYCODE is the identity on them).
/// </summary>
public class Config
{
    public int WindowWidth;
    public int WindowHeight;
    public bool EnhancedMode7;
    public int WorldMap = 2;   // port: [Graphics] WorldMap, the world map (X, the flute): 0 original, 1 original HD (drawn at 4x), 2 real world, 3 parchment (Host/Rendering/WorldMapArt)
    public static readonly string[] kWorldMapNames = { "original", "hd", "real", "parchment" };   // [Graphics] WorldMap's values
    public bool NewRenderer;
    public bool IgnoreAspectRatio;
    public byte Fullscreen;
    public byte WindowScale;
    // Host defaults (the C zero-initializes g_config and relies on zelda3.ini for these four).
    public bool EnableAudio = true;
    // Port-only ([Sound] Music / SoundEffects): mute the music or the sound effects separately (mixing only).
    public bool Music = true;
    // Port-only: ExtendedAspectRatio = ..., unchanged_sprites (kept for auto, whose width comes later)
    public bool UnchangedSprites;
    // Port-only: ExtendedAspectRatio = auto (width from the screen's shape, resolved by the host at start-up)
    // and [Graphics] FillScreen (scale the picture to fill the window instead of whole multiples only).
    public bool AutoAspect;
    public bool FillScreen;
    public bool VSync;               // port: [Graphics] VSync, wait for the screen refresh when drawing
    public int FpsLimit = 60;        // port: [Graphics] FpsLimit, pictures per second (0 = no limit); the game itself stays at 60
    public bool MotionSmoothing = true;   // port: [Graphics] MotionSmoothing, pictures between the game's frames (FPS limit above 60)
    public byte GameSpeed = 1;       // port: [General] GameSpeed, 1 = normal, 2 = the whole game twice as fast
    public bool TurboKey = true;     // port: [General] TurboKey, Tab speeds the game up while held
    public byte TurboSpeed = 4;      // port: [General] TurboSpeed, 2 / 4 / 8 times the normal speed
    public bool WideCamera = true;   // [Graphics] WideCamera: keep the wide picture inside the overworld area
    public bool SoundEffects = true;
    public byte EffectSides;         // port: [Sound] EffectSides, how far the effects go to the left and right: 0 the game's, 1 less, 2 not at all
    public bool LinearFiltering;
    public byte OutputMethod;
    public ushort AudioFreq = 44100;
    public byte AudioChannels = 2;
    public ushort AudioSamples = 2048;
    public bool Autosave;
    public byte ShowFps;   // port: 0 off, 1 window title, 2 on screen (top-right corner)
    public byte ShowUps;   // port: same choices for the game frames per second
    public byte ShowPlayTime;   // port: same choices for the time played on the game file
    public byte ExtendedAspectRatio;
    public bool ExtendY;
    public bool NoSpriteLimits;
    public bool DisplayPerfTitle;
    public byte EnableMsu;
    public bool ResumeMsu;
    public bool DisableFrameDelay;
    public byte MsuVolume;
    public uint Features0;
    public string LinkGraphics;
    public int LinkHairColor = -1;   // port: [Graphics] LinkHairColor, Link's hair (BGR555; -1: the game's own; Extensions/LinkHair.cs)
    public string Shader;
    public string Filter, ScreenEffect;
    public bool EnhWater, EnhReflections = true;   // port: [Graphics] EnhWater / EnhReflections, water enhancement
    public bool EnhSkyReflection = true, EnhWaterGlints = true, EnhCaustics;   // port: [Graphics] parts of HD water
    public int EnhWaterStyle;   // port: [Graphics] the HD water surface's look: 0 painted, 1 realistic
    public bool EnhWaterSurface = true, EnhWaterFoam = true, EnhWaterMist = true;   // port: [Graphics] HD water drawn anew (else over the game's), foam on the shores
    public bool EnhLights;   // port: [Graphics] EnhLights, glows and smooth light in dark rooms
    public bool EnhAmbience;   // port: [Graphics] EnhAmbience, the lit rooms in a dim light, their torches glowing (with EnhLights)
    public bool EnhAtmosphere, EnhShadows, EnhCloudShadows;   // port: [Graphics] EnhAtmosphere / EnhShadows / EnhCloudShadows
    public bool EnhDarkMiasma;   // port: [Graphics] EnhDarkMiasma, haze and sparks in the Dark World
   // port: [Graphics] Filter / ScreenEffect, built-in shader names (Presentation.Shaders)
    public string MsuPath;
    public string Language;

    public static Config Instance = new Config();
    private static Config g_config => Instance;

    private const int kKeyMod_ScanCode = 0x200;
    private const int kKeyMod_Alt = 0x400;
    private const int kKeyMod_Shift = 0x800;
    private const int kKeyMod_Ctrl = 0x1000;

    public const int kOutputMethod_SDL = 0;
    public const int kOutputMethod_SDLSoftware = 1;
    public const int kOutputMethod_OpenGL = 2;
    public const int kOutputMethod_OpenGL_ES = 3;

    public const byte kMsuEnabled_Msu = 1;
    public const byte kMsuEnabled_MsuDeluxe = 2;
    public const byte kMsuEnabled_Opuz = 4;

    public const int kGamepadBtn_Invalid = -1;
    public const int kGamepadBtn_A = 0, kGamepadBtn_B = 1, kGamepadBtn_X = 2, kGamepadBtn_Y = 3, kGamepadBtn_Back = 4,
        kGamepadBtn_Guide = 5, kGamepadBtn_Start = 6, kGamepadBtn_L3 = 7, kGamepadBtn_R3 = 8, kGamepadBtn_L1 = 9,
        kGamepadBtn_R1 = 10, kGamepadBtn_DpadUp = 11, kGamepadBtn_DpadDown = 12, kGamepadBtn_DpadLeft = 13,
        kGamepadBtn_DpadRight = 14, kGamepadBtn_L2 = 15, kGamepadBtn_R2 = 16, kGamepadBtn_Count = 17;

    private const int kKeys_Total = (int)KeyCommand.Total;

    // REMAP_SDL_KEYCODE(key): KeyCode values never carry SDLK_SCANCODE_MASK.
    private static int REMAP_SDL_KEYCODE(KeyCode key) => (int)key & (kKeyMod_ScanCode - 1);
    private static ushort _(KeyCode x) => (ushort)REMAP_SDL_KEYCODE(x);
    private static ushort S(KeyCode x) => (ushort)(REMAP_SDL_KEYCODE(x) | kKeyMod_Shift);
    private static ushort A(KeyCode x) => (ushort)(REMAP_SDL_KEYCODE(x) | kKeyMod_Alt);
    private static ushort C(KeyCode x) => (ushort)(REMAP_SDL_KEYCODE(x) | kKeyMod_Ctrl);
    private const ushort N = 0;

    private static readonly ushort[] kDefaultKbdControls = {
        0,
        // Controls
        _(KeyCode.Up), _(KeyCode.Down), _(KeyCode.Left), _(KeyCode.Right), _(KeyCode.RightShift), _(KeyCode.Enter), _(KeyCode.X), _(KeyCode.Z), _(KeyCode.S), _(KeyCode.A), _(KeyCode.C), _(KeyCode.V),
        // LoadState
        _(KeyCode.F1), _(KeyCode.F2), _(KeyCode.F3), _(KeyCode.F4), _(KeyCode.F5), _(KeyCode.F6), _(KeyCode.F7), _(KeyCode.F8), _(KeyCode.F9), _(KeyCode.F10), N, N, N, N, N, N, N, N, N, N,
        // SaveState
        S(KeyCode.F1), S(KeyCode.F2), S(KeyCode.F3), S(KeyCode.F4), S(KeyCode.F5), S(KeyCode.F6), S(KeyCode.F7), S(KeyCode.F8), S(KeyCode.F9), S(KeyCode.F10), N, N, N, N, N, N, N, N, N, N,
        // Replay State
        C(KeyCode.F1), C(KeyCode.F2), C(KeyCode.F3), C(KeyCode.F4), C(KeyCode.F5), C(KeyCode.F6), C(KeyCode.F7), C(KeyCode.F8), C(KeyCode.F9), C(KeyCode.F10), N, N, N, N, N, N, N, N, N, N,
        // Load Ref State
        N, N, N, N, N, N, N, N, N, N, N, N, N, N, N, N, N, N, N, N,
        // Replay Ref State
        N, N, N, N, N, N, N, N, N, N, N, N, N, N, N, N, N, N, N, N,
        // CheatLife, CheatKeys, CheatEquipment, CheatWalkThroughWalls
        _(KeyCode.W), _(KeyCode.O), S(KeyCode.W), C(KeyCode.E),
        // ClearKeyLog, StopReplay, Fullscreen, Reset, Pause, PauseDimmed, Turbo, ReplayTurbo, WindowBigger, WindowSmaller, DisplayPerf, ToggleRenderer
        _(KeyCode.K), _(KeyCode.L), A(KeyCode.Enter), C(KeyCode.R), S(KeyCode.P), _(KeyCode.P), _(KeyCode.Tab), _(KeyCode.T), N, N, _(KeyCode.F), _(KeyCode.R),
        // VolumeUp, VolumeDown (implicit zero-fill of the C array)
        N, N,
    };

    private struct KeyNameId
    {
        public string name;
        public ushort id, size;
        public KeyNameId(string name, KeyCommand id, int size) { this.name = name; this.id = (ushort)id; this.size = (ushort)size; }
    }

    private static KeyNameId M(string n, KeyCommand first, KeyCommand last) => new KeyNameId(n, first, last - first + 1);
    private static KeyNameId S1(string n, KeyCommand id) => new KeyNameId(n, id, 1);

    private static readonly KeyNameId[] kKeyNameId = {
        new KeyNameId("Null", KeyCommand.Null, 65535),
        M("Controls", KeyCommand.Controls, KeyCommand.Controls_Last), M("Load", KeyCommand.Load, KeyCommand.Load_Last),
        M("Save", KeyCommand.Save, KeyCommand.Save_Last), M("Replay", KeyCommand.Replay, KeyCommand.Replay_Last),
        M("LoadRef", KeyCommand.LoadRef, KeyCommand.LoadRef_Last), M("ReplayRef", KeyCommand.ReplayRef, KeyCommand.ReplayRef_Last),
        S1("CheatLife", KeyCommand.CheatLife), S1("CheatKeys", KeyCommand.CheatKeys), S1("CheatEquipment", KeyCommand.CheatEquipment), S1("CheatWalkThroughWalls", KeyCommand.CheatWalkThroughWalls),
        S1("ClearKeyLog", KeyCommand.ClearKeyLog), S1("StopReplay", KeyCommand.StopReplay), S1("Fullscreen", KeyCommand.Fullscreen), S1("Reset", KeyCommand.Reset),
        S1("Pause", KeyCommand.Pause), S1("PauseDimmed", KeyCommand.PauseDimmed), S1("Turbo", KeyCommand.Turbo), S1("ReplayTurbo", KeyCommand.ReplayTurbo),
        S1("WindowBigger", KeyCommand.WindowBigger), S1("WindowSmaller", KeyCommand.WindowSmaller), S1("VolumeUp", KeyCommand.VolumeUp), S1("VolumeDown", KeyCommand.VolumeDown),
        S1("DisplayPerf", KeyCommand.DisplayPerf), S1("ToggleRenderer", KeyCommand.ToggleRenderer),
    };

    private struct KeyMapHashEnt
    {
        public ushort key, cmd, next;
    }

    private static ushort[] keymap_hash_first = new ushort[255];
    private static KeyMapHashEnt[] keymap_hash;
    private static int keymap_hash_size;
    private static bool[] has_keynameid = new bool[kKeyNameId.Length];

    private static bool KeyMapHash_Add(ushort key, ushort cmd)
    {
        if ((keymap_hash_size & 0xff) == 0)
        {
            if (keymap_hash_size > 10000)
                TypeHelpers.Die("Too many keys");
            Array.Resize(ref keymap_hash, keymap_hash_size + 256);
        }
        int i = keymap_hash_size++;
        keymap_hash[i].key = key;
        keymap_hash[i].cmd = cmd;
        keymap_hash[i].next = 0;
        int j = (int)((uint)key % 255);

        // uint16 *cur: either keymap_hash_first[j] (curEnt < 0) or keymap_hash[curEnt].next
        int curEnt = -1;
        while ((curEnt < 0 ? keymap_hash_first[j] : keymap_hash[curEnt].next) != 0)
        {
            int e = (curEnt < 0 ? keymap_hash_first[j] : keymap_hash[curEnt].next) - 1;
            if (keymap_hash[e].key == key)
                return false;
            curEnt = e;
        }
        if (curEnt < 0) keymap_hash_first[j] = (ushort)(i + 1); else keymap_hash[curEnt].next = (ushort)(i + 1);
        return true;
    }

    private static int KeyMapHash_Find(ushort key)
    {
        int i = keymap_hash_first[key % 255];
        while (i != 0)
        {
            KeyMapHashEnt ent = keymap_hash[i - 1];
            if (ent.key == key)
                return ent.cmd;
            i = ent.next;
        }
        return 0;
    }

    public static int FindCmdForSdlKey(KeyCode code, bool modAlt, bool modCtrl, bool modShift)
    {
        if (((int)code & ~(kKeyMod_ScanCode - 1)) != 0)
            return 0;
        int key = 0;
        if (code != KeyCode.LeftAlt && code != KeyCode.RightAlt)
            key |= modAlt ? kKeyMod_Alt : 0;
        if (code != KeyCode.LeftControl && code != KeyCode.RightControl)
            key |= modCtrl ? kKeyMod_Ctrl : 0;
        if (code != KeyCode.LeftShift && code != KeyCode.RightShift)
            key |= modShift ? kKeyMod_Shift : 0;
        key |= REMAP_SDL_KEYCODE(code);
        return KeyMapHash_Find((ushort)key);
    }

    public static int FindCommandForKey(KeyCode key, bool shift, bool ctrl, bool alt) => FindCmdForSdlKey(key, alt, ctrl, shift);

    // SDL_GetKeyFromName (host): SDL key names -> KeyCode, KeyCode.None == SDLK_UNKNOWN.
    private static readonly Dictionary<string, KeyCode> kSdlKeyNames = new Dictionary<string, KeyCode>(StringComparer.OrdinalIgnoreCase) {
        {"Up", KeyCode.Up}, {"Down", KeyCode.Down}, {"Left", KeyCode.Left}, {"Right", KeyCode.Right},
        {"Return", KeyCode.Enter}, {"Enter", KeyCode.Enter}, {"Tab", KeyCode.Tab}, {"Space", KeyCode.Space}, {"Escape", KeyCode.Escape},
        {"Backspace", KeyCode.Back}, {"Delete", KeyCode.Delete}, {"Insert", KeyCode.Insert}, {"Home", KeyCode.Home}, {"End", KeyCode.End},
        {"PageUp", KeyCode.PageUp}, {"PageDown", KeyCode.PageDown}, {"CapsLock", KeyCode.CapsLock},
        {"Left Shift", KeyCode.LeftShift}, {"Right Shift", KeyCode.RightShift}, {"Left Ctrl", KeyCode.LeftControl}, {"Right Ctrl", KeyCode.RightControl},
        {"Left Alt", KeyCode.LeftAlt}, {"Right Alt", KeyCode.RightAlt},
        {",", KeyCode.OemComma}, {".", KeyCode.OemPeriod}, {"/", KeyCode.OemQuestion}, {";", KeyCode.OemSemicolon}, {"'", KeyCode.OemQuotes},
        {"[", KeyCode.OemOpenBrackets}, {"]", KeyCode.OemCloseBrackets}, {"\\", KeyCode.OemPipe}, {"-", KeyCode.OemMinus}, {"=", KeyCode.OemPlus}, {"`", KeyCode.OemTilde},
        {"Keypad +", KeyCode.Add}, {"Keypad -", KeyCode.Subtract}, {"Keypad *", KeyCode.Multiply}, {"Keypad /", KeyCode.Divide}, {"Keypad .", KeyCode.Decimal},
    };

    private static KeyCode SDL_GetKeyFromName(string s)
    {
        if (s.Length == 1 && s[0] >= 'a' && s[0] <= 'z') return KeyCode.A + (s[0] - 'a');
        if (s.Length == 1 && s[0] >= 'A' && s[0] <= 'Z') return KeyCode.A + (s[0] - 'A');
        if (s.Length == 1 && s[0] >= '0' && s[0] <= '9') return KeyCode.D0 + (s[0] - '0');
        if (s.Length >= 2 && (s[0] == 'F' || s[0] == 'f') && int.TryParse(s.Substring(1), out int fn) && fn >= 1 && fn <= 24) return KeyCode.F1 + (fn - 1);
        if (s.Length == 8 && Util.StringStartsWithNoCase(s, "Keypad ") != null && s[7] >= '0' && s[7] <= '9') return KeyCode.NumPad0 + (s[7] - '0');
        return kSdlKeyNames.TryGetValue(s, out KeyCode k) ? k : KeyCode.None;
    }

    // Host (Presentation.Input.InputBindings): a key's name for zelda3.ini (the SDL name the C reads; the KeyCode name for keys SDL
    // has none for here), the reverse, and the name shown to the player.
    public static KeyCode KeyFromName(string s)
    {
        KeyCode k = SDL_GetKeyFromName(s);
        if (k == KeyCode.None && Enum.TryParse(s, true, out KeyCode e) && Enum.IsDefined(e))
            k = e;
        return k;
    }

    public static string NameOfKey(KeyCode k)
    {
        if (k >= KeyCode.A && k <= KeyCode.Z) return ((char)('a' + (k - KeyCode.A))).ToString();
        if (k >= KeyCode.D0 && k <= KeyCode.D9) return ((char)('0' + (k - KeyCode.D0))).ToString();
        if (k >= KeyCode.F1 && k <= KeyCode.F24) return "F" + (k - KeyCode.F1 + 1);
        if (k >= KeyCode.NumPad0 && k <= KeyCode.NumPad9) return "Keypad " + (k - KeyCode.NumPad0);
        foreach (var kv in kSdlKeyNames)
            if (kv.Value == k)
                return kv.Key;
        return k.ToString();
    }

    public static string DisplayNameOfKey(KeyCode k)
    {
        if (k >= KeyCode.A && k <= KeyCode.Z) return ((char)('A' + (k - KeyCode.A))).ToString();
        if (k == KeyCode.Enter) return "Enter";
        if (k == KeyCode.Back) return "Backspace";
        string n = NameOfKey(k);
        return n.Length == 1 ? n : n.Replace("Ctrl", "Ctrl").Replace("Keypad", "Num");
    }

    private static void ParseKeyArray(string value, int cmd, int size)
    {
        string s;
        int i = 0;
        for (; i < size && (s = Util.NextDelim(ref value, ',')) != null; i++, cmd += (cmd != 0 ? 1 : 0))
        {
            if (s.Length == 0)
                continue;
            int key_with_mod = 0;
            for (;;)
            {
                if (Util.StringStartsWithNoCase(s, "Shift+") != null)
                {
                    key_with_mod |= kKeyMod_Shift; s = s.Substring(6);
                }
                else if (Util.StringStartsWithNoCase(s, "Ctrl+") != null)
                {
                    key_with_mod |= kKeyMod_Ctrl; s = s.Substring(5);
                }
                else if (Util.StringStartsWithNoCase(s, "Alt+") != null)
                {
                    key_with_mod |= kKeyMod_Alt; s = s.Substring(4);
                }
                else
                {
                    break;
                }
            }
            KeyCode key = SDL_GetKeyFromName(s);
            if (key == KeyCode.None)
            {
                Console.Error.Write($"Unknown key: '{s}'\n");
                continue;
            }
            if (!KeyMapHash_Add((ushort)(key_with_mod | REMAP_SDL_KEYCODE(key)), (ushort)cmd))
                Console.Error.Write($"Duplicate key: '{s}'\n");
        }
    }

    private struct GamepadMapEnt
    {
        public uint modifiers;
        public ushort cmd, next;
    }

    private static ushort[] joymap_first = new ushort[kGamepadBtn_Count];
    private static GamepadMapEnt[] joymap_ents;
    private static int joymap_size;
    private static bool has_joypad_controls;

    private static int CountBits32(uint n)
    {
        int count = 0;
        for (; n != 0; count++)
            n &= (n - 1);
        return count;
    }

    private static void GamepadMap_Add(int button, uint modifiers, ushort cmd)
    {
        if ((joymap_size & 0xff) == 0)
        {
            if (joymap_size > 1000)
                TypeHelpers.Die("Too many joypad keys");
            Array.Resize(ref joymap_ents, joymap_size + 64);
            if (joymap_ents == null) TypeHelpers.Die("realloc failure");
        }
        // uint16 *p: joymap_first[button] (pEnt < 0) or joymap_ents[pEnt].next
        int pEnt = -1;
        // Insert it as early as possible but before after any entry with more modifiers.
        int cb = CountBits32(modifiers);
        while ((pEnt < 0 ? joymap_first[button] : joymap_ents[pEnt].next) != 0 &&
               cb < CountBits32(joymap_ents[(pEnt < 0 ? joymap_first[button] : joymap_ents[pEnt].next) - 1].modifiers))
            pEnt = (pEnt < 0 ? joymap_first[button] : joymap_ents[pEnt].next) - 1;
        int i = joymap_size++;
        joymap_ents[i].modifiers = modifiers;
        joymap_ents[i].cmd = cmd;
        joymap_ents[i].next = pEnt < 0 ? joymap_first[button] : joymap_ents[pEnt].next;
        if (pEnt < 0) joymap_first[button] = (ushort)(i + 1); else joymap_ents[pEnt].next = (ushort)(i + 1);
    }

    public static int FindCmdForGamepadButton(int button, uint modifiers)
    {
        GamepadMapEnt ent;
        for (int e = joymap_first[button]; e != 0; e = ent.next)
        {
            ent = joymap_ents[e - 1];
            if ((modifiers & ent.modifiers) == ent.modifiers)
                return ent.cmd;
        }
        return 0;
    }

    // Longest substring first
    private static readonly string[] kGamepadKeyNames = {
        "Back", "Guide", "Start", "L3", "R3",
        "L1", "R1", "DpadUp", "DpadDown", "DpadLeft", "DpadRight", "L2", "R2",
        "Lb", "Rb", "A", "B", "X", "Y"
    };
    private static readonly byte[] kGamepadKeyIds = {
        kGamepadBtn_Back, kGamepadBtn_Guide, kGamepadBtn_Start, kGamepadBtn_L3, kGamepadBtn_R3,
        kGamepadBtn_L1, kGamepadBtn_R1, kGamepadBtn_DpadUp, kGamepadBtn_DpadDown, kGamepadBtn_DpadLeft, kGamepadBtn_DpadRight, kGamepadBtn_L2, kGamepadBtn_R2,
        kGamepadBtn_L1, kGamepadBtn_R1, kGamepadBtn_A, kGamepadBtn_B, kGamepadBtn_X, kGamepadBtn_Y,
    };

    private static int ParseGamepadButtonName(ref string value)
    {
        string s = value;
        for (int i = 0; i != kGamepadKeyNames.Length; i++)
        {
            string r = Util.StringStartsWithNoCase(s, kGamepadKeyNames[i]);
            if (r != null)
            {
                value = r;
                return kGamepadKeyIds[i];
            }
        }
        return kGamepadBtn_Invalid;
    }

    private static readonly byte[] kDefaultGamepadCmds = {
        kGamepadBtn_DpadUp, kGamepadBtn_DpadDown, kGamepadBtn_DpadLeft, kGamepadBtn_DpadRight, kGamepadBtn_Back, kGamepadBtn_Start,
        kGamepadBtn_B, kGamepadBtn_A, kGamepadBtn_Y, kGamepadBtn_X, kGamepadBtn_L1, kGamepadBtn_R1,
    };

    private static void ParseGamepadArray(string value, int cmd, int size)
    {
        string s;
        int i = 0;
        for (; i < size && (s = Util.NextDelim(ref value, ',')) != null; i++, cmd += (cmd != 0 ? 1 : 0))
        {
            if (s.Length == 0)
                continue;
            uint modifiers = 0;
            string ss = s;
            for (;;)
            {
                int button = ParseGamepadButtonName(ref ss);
                if (button == kGamepadBtn_Invalid)
                    goto BAD;
                int k = 0;
                while (k < ss.Length && (ss[k] == ' ' || ss[k] == '\t')) k++;
                ss = ss.Substring(k);
                if (ss.Length != 0 && ss[0] == '+')
                {
                    ss = ss.Substring(1);
                    modifiers |= 1u << button;
                }
                else if (ss.Length == 0)
                {
                    GamepadMap_Add(button, modifiers, (ushort)cmd);
                    break;
                }
                else
                    goto BAD;
                continue;
            BAD:
                Console.Error.Write($"Unknown gamepad button: '{s}'\n");
                break;
            }
        }
    }

    private static void RegisterDefaultKeys()
    {
        for (int i = 1; i < kKeyNameId.Length; i++)
        {
            if (!has_keynameid[i])
            {
                int size = kKeyNameId[i].size, k = kKeyNameId[i].id;
                for (int j = 0; j < size; j++, k++)
                    KeyMapHash_Add(kDefaultKbdControls[k], (ushort)k);
            }
        }
        if (!has_joypad_controls)
        {
            for (int i = 0; i < kDefaultGamepadCmds.Length; i++)
                GamepadMap_Add(kDefaultGamepadCmds[i], 0, (ushort)((int)KeyCommand.Controls + i));
        }
    }

    private static int GetIniSection(string s)
    {
        if (Util.StringEqualsNoCase(s, "[KeyMap]"))
            return 0;
        if (Util.StringEqualsNoCase(s, "[Graphics]"))
            return 1;
        if (Util.StringEqualsNoCase(s, "[Sound]"))
            return 2;
        if (Util.StringEqualsNoCase(s, "[General]"))
            return 3;
        if (Util.StringEqualsNoCase(s, "[Features]"))
            return 4;
        if (Util.StringEqualsNoCase(s, "[GamepadMap]"))
            return 5;
        if (Util.StringEqualsNoCase(s, "[Gamepad]"))
            return 6;  // host extension: MonoGame GamepadConfig settings (not a section of the C)
        return -1;
    }

    // C: bool ParseBool(const char *value, bool *result); |hasResult| == (result != NULL)
    public static bool ParseBool(string value, ref bool result, bool hasResult = true)
    {
        bool rv = false;
        int p = 0;
        int c0 = (p < value.Length ? value[p] : 0) | 32;
        p++;
        string rest = p <= value.Length ? value.Substring(p) : "";
        int c1 = rest.Length > 0 ? rest[0] : 0;
        switch (c0)
        {
            case '0': if (c1 == 0) break; return false;
            case 'f': if (Util.StringEqualsNoCase(rest, "alse")) break; return false;
            case 'n': if (Util.StringEqualsNoCase(rest, "o")) break; return false;
            case 'o':
                rv = (c1 | 32) == 'n';
                if (Util.StringEqualsNoCase(rest, rv ? "n" : "ff")) break;
                return false;
            case '1': rv = true; if (c1 == 0) break; return false;
            case 'y': rv = true; if (Util.StringEqualsNoCase(rest, "es")) break; return false;
            case 't': rv = true; if (Util.StringEqualsNoCase(rest, "rue")) break; return false;
            default: return false;
        }
        if (hasResult)
        {
            result = rv;
            return true;
        }
        return rv;
    }

    private static bool ParseBoolBit(string value, ref uint data, uint mask)
    {
        bool tmp = false;
        if (!ParseBool(value, ref tmp))
            return false;
        data = data & ~mask | (tmp ? mask : 0);
        return true;
    }

    // C atoi / strtol(value, NULL, 10): leading whitespace, optional sign, digits; 0 if none.
    private static int Atoi(string s)
    {
        int i = 0;
        while (i < s.Length && (s[i] == ' ' || s[i] == '\t' || s[i] == '\n' || s[i] == '\r' || s[i] == '\f' || s[i] == '\v')) i++;
        bool neg = false;
        if (i < s.Length && (s[i] == '+' || s[i] == '-')) { neg = s[i] == '-'; i++; }
        long v = 0;
        while (i < s.Length && s[i] >= '0' && s[i] <= '9') { v = v * 10 + (s[i] - '0'); if (v > int.MaxValue) v = int.MaxValue; i++; }
        return (int)(neg ? -v : v);
    }

    private static bool HandleIniConfig(int section, string key, string value)
    {
        if (section == 0)
        {
            for (int i = 0; i < kKeyNameId.Length; i++)
            {
                if (Util.StringEqualsNoCase(key, kKeyNameId[i].name))
                {
                    has_keynameid[i] = true;
                    ParseKeyArray(value, kKeyNameId[i].id, kKeyNameId[i].size);
                    return true;
                }
            }
        }
        else if (section == 5)
        {
            for (int i = 0; i < kKeyNameId.Length; i++)
            {
                if (Util.StringEqualsNoCase(key, kKeyNameId[i].name))
                {
                    if (i == 1)
                        has_joypad_controls = true;
                    ParseGamepadArray(value, kKeyNameId[i].id, kKeyNameId[i].size);
                    return true;
                }
            }
        }
        else if (section == 1)
        {
            if (Util.StringEqualsNoCase(key, "WindowSize"))
            {
                string s;
                // port: the size read afresh (the options menu applies the settings again over the config: the width
                // already set took the new width as the height, 1280x720 became 1280x1280)
                g_config.WindowWidth = 0;
                g_config.WindowHeight = 0;
                if (Util.StringEqualsNoCase(value, "Auto"))
                    return true;
                while ((s = Util.NextDelim(ref value, 'x')) != null)
                {
                    if (g_config.WindowWidth == 0)
                    {
                        g_config.WindowWidth = Atoi(s);
                    }
                    else
                    {
                        g_config.WindowHeight = Atoi(s);
                        return true;
                    }
                }
            }
            else if (Util.StringEqualsNoCase(key, "EnhancedMode7"))
            {
                return ParseBool(value, ref g_config.EnhancedMode7);
            }
            else if (Util.StringEqualsNoCase(key, "WorldMap"))
            {
                int i = Array.FindIndex(kWorldMapNames, n => Util.StringEqualsNoCase(n, value));
                if (i < 0 && !int.TryParse(value, out i))
                    return false;
                g_config.WorldMap = Math.Clamp(i, 0, kWorldMapNames.Length - 1);
                return true;
            }
            else if (Util.StringEqualsNoCase(key, "NewRenderer"))
            {
                return ParseBool(value, ref g_config.NewRenderer);
            }
            else if (Util.StringEqualsNoCase(key, "WideCamera"))
            {
                return ParseBool(value, ref g_config.WideCamera);
            }
            else if (Util.StringEqualsNoCase(key, "FillScreen"))
            {
                return ParseBool(value, ref g_config.FillScreen);
            }
            else if (Util.StringEqualsNoCase(key, "VSync"))
            {
                return ParseBool(value, ref g_config.VSync);
            }
            else if (Util.StringEqualsNoCase(key, "MotionSmoothing"))
            {
                return ParseBool(value, ref g_config.MotionSmoothing);
            }
            else if (Util.StringEqualsNoCase(key, "FpsLimit"))
            {
                g_config.FpsLimit = Math.Clamp(Atoi(value), 0, 1000);
                return true;
            }
            else if (Util.StringEqualsNoCase(key, "IgnoreAspectRatio"))
            {
                return ParseBool(value, ref g_config.IgnoreAspectRatio);
            }
            else if (Util.StringEqualsNoCase(key, "Fullscreen"))
            {
                g_config.Fullscreen = (byte)Atoi(value);
                return true;
            }
            else if (Util.StringEqualsNoCase(key, "WindowScale"))
            {
                g_config.WindowScale = (byte)Atoi(value);
                return true;
            }
            else if (Util.StringEqualsNoCase(key, "OutputMethod"))
            {
                g_config.OutputMethod = (byte)(Util.StringEqualsNoCase(value, "SDL-Software") ? kOutputMethod_SDLSoftware :
                                               Util.StringEqualsNoCase(value, "OpenGL") ? kOutputMethod_OpenGL :
                                               Util.StringEqualsNoCase(value, "OpenGL ES") ? kOutputMethod_OpenGL_ES :
                                                                                             kOutputMethod_SDL);
                return true;
            }
            else if (Util.StringEqualsNoCase(key, "LinearFiltering"))
            {
                return ParseBool(value, ref g_config.LinearFiltering);
            }
            else if (Util.StringEqualsNoCase(key, "NoSpriteLimits"))
            {
                return ParseBool(value, ref g_config.NoSpriteLimits);
            }
            else if (Util.StringEqualsNoCase(key, "LinkGraphics"))
            {
                g_config.LinkGraphics = value;
                return true;
            }
            else if (Util.StringEqualsNoCase(key, "LinkHairColor"))
            {
                // port: "" (the game's own) or #RRGGBB, taken as the Super Nintendo's 5 bits per channel
                string v = value.Trim().TrimStart('#');
                if (v.Length == 0)
                {
                    g_config.LinkHairColor = -1;
                    return true;
                }
                if (v.Length != 6 || !int.TryParse(v, System.Globalization.NumberStyles.HexNumber, null, out int rgb))
                    return false;
                g_config.LinkHairColor = (rgb >> 19 & 31) | (rgb >> 11 & 31) << 5 | (rgb >> 3 & 31) << 10;
                return true;
            }
            else if (Util.StringEqualsNoCase(key, "Shader"))
            {
                g_config.Shader = value.Length != 0 ? value : null;
                return true;
            }
            else if (Util.StringEqualsNoCase(key, "EnhWater"))
            {
                return ParseBool(value, ref g_config.EnhWater);
            }
            else if (Util.StringEqualsNoCase(key, "EnhAtmosphere"))
            {
                return ParseBool(value, ref g_config.EnhAtmosphere);
            }
            else if (Util.StringEqualsNoCase(key, "EnhShadows"))
            {
                return ParseBool(value, ref g_config.EnhShadows);
            }
            else if (Util.StringEqualsNoCase(key, "EnhLights"))
            {
                return ParseBool(value, ref g_config.EnhLights);
            }
            else if (Util.StringEqualsNoCase(key, "EnhAmbience"))
            {
                return ParseBool(value, ref g_config.EnhAmbience);   // port
            }
            else if (Util.StringEqualsNoCase(key, "EnhReflections"))
            {
                return ParseBool(value, ref g_config.EnhReflections);
            }
            else if (Util.StringEqualsNoCase(key, "EnhSkyReflection"))
            {
                return ParseBool(value, ref g_config.EnhSkyReflection);
            }
            else if (Util.StringEqualsNoCase(key, "EnhWaterStyle"))
            {
                g_config.EnhWaterStyle = Util.StringEqualsNoCase(value, "realistic") ? 1 : 0;
                return true;
            }
            else if (Util.StringEqualsNoCase(key, "EnhWaterGlints"))
            {
                return ParseBool(value, ref g_config.EnhWaterGlints);
            }
            else if (Util.StringEqualsNoCase(key, "EnhCaustics"))
            {
                return ParseBool(value, ref g_config.EnhCaustics);
            }
            else if (Util.StringEqualsNoCase(key, "EnhWaterSurface"))
            {
                return ParseBool(value, ref g_config.EnhWaterSurface);
            }
            else if (Util.StringEqualsNoCase(key, "EnhWaterFoam"))
            {
                return ParseBool(value, ref g_config.EnhWaterFoam);
            }
            else if (Util.StringEqualsNoCase(key, "EnhWaterMist"))
            {
                return ParseBool(value, ref g_config.EnhWaterMist);
            }
            else if (Util.StringEqualsNoCase(key, "EnhDarkMiasma"))
            {
                return ParseBool(value, ref g_config.EnhDarkMiasma);
            }
            else if (Util.StringEqualsNoCase(key, "EnhCloudShadows"))
            {
                return ParseBool(value, ref g_config.EnhCloudShadows);
            }
            else if (Util.StringEqualsNoCase(key, "Filter"))
            {
                g_config.Filter = value.Length != 0 ? value : null;
                return true;
            }
            else if (Util.StringEqualsNoCase(key, "ScreenEffect"))
            {
                g_config.ScreenEffect = value.Length != 0 ? value : null;
                return true;
            }
            else if (Util.StringEqualsNoCase(key, "DimFlashes"))
            {
                return ParseBoolBit(value, ref g_config.Features0, Features.kFeatures0_DimFlashes);
            }
        }
        else if (section == 2)
        {
            if (Util.StringEqualsNoCase(key, "EnableAudio"))
            {
                return ParseBool(value, ref g_config.EnableAudio);
            }
            else if (Util.StringEqualsNoCase(key, "Music"))
            {
                return ParseBool(value, ref g_config.Music);
            }
            else if (Util.StringEqualsNoCase(key, "SoundEffects"))
            {
                return ParseBool(value, ref g_config.SoundEffects);
            }
            else if (Util.StringEqualsNoCase(key, "EffectSides"))
            {
                g_config.EffectSides = (byte)Atoi(value);
                return true;
            }
            else if (Util.StringEqualsNoCase(key, "AudioFreq"))
            {
                g_config.AudioFreq = (ushort)Atoi(value);
                return true;
            }
            else if (Util.StringEqualsNoCase(key, "AudioChannels"))
            {
                g_config.AudioChannels = (byte)Atoi(value);
                return true;
            }
            else if (Util.StringEqualsNoCase(key, "AudioSamples"))
            {
                g_config.AudioSamples = (ushort)Atoi(value);
                return true;
            }
            else if (Util.StringEqualsNoCase(key, "EnableMSU"))
            {
                if (Util.StringEqualsNoCase(value, "opuz"))
                    g_config.EnableMsu = kMsuEnabled_Opuz;
                else if (Util.StringEqualsNoCase(value, "deluxe"))
                    g_config.EnableMsu = kMsuEnabled_MsuDeluxe;
                else if (Util.StringEqualsNoCase(value, "deluxe-opuz"))
                    g_config.EnableMsu = kMsuEnabled_MsuDeluxe | kMsuEnabled_Opuz;
                else
                {
                    // ParseBool(value, (bool*)&g_config.enable_msu): writes 0/1 into the uint8 only on success
                    bool b = g_config.EnableMsu != 0;
                    bool ok = ParseBool(value, ref b);
                    if (ok) g_config.EnableMsu = (byte)(b ? 1 : 0);
                    return ok;
                }
                return true;
            }
            else if (Util.StringEqualsNoCase(key, "MSUPath"))
            {
                g_config.MsuPath = value;
                return true;
            }
            else if (Util.StringEqualsNoCase(key, "MSUVolume"))
            {
                g_config.MsuVolume = (byte)Atoi(value);
                return true;
            }
            else if (Util.StringEqualsNoCase(key, "ResumeMSU"))
            {
                return ParseBool(value, ref g_config.ResumeMsu);
            }
        }
        else if (section == 3)
        {
            if (Util.StringEqualsNoCase(key, "Autosave"))
            {
                g_config.Autosave = Atoi(value) != 0;
                return true;
            }
            else if (Util.StringEqualsNoCase(key, "ShowFps"))
            {
                g_config.ShowFps = (byte)Math.Clamp(Atoi(value), 0, 2);
                return true;
            }
            else if (Util.StringEqualsNoCase(key, "GameSpeed"))
            {
                g_config.GameSpeed = (byte)(Atoi(value) >= 2 ? 2 : 1);
                return true;
            }
            else if (Util.StringEqualsNoCase(key, "TurboKey"))
            {
                return ParseBool(value, ref g_config.TurboKey);
            }
            else if (Util.StringEqualsNoCase(key, "TurboSpeed"))
            {
                int v = Atoi(value);
                g_config.TurboSpeed = (byte)(v >= 8 ? 8 : v >= 4 ? 4 : 2);
                return true;
            }
            else if (Util.StringEqualsNoCase(key, "ShowUps"))
            {
                g_config.ShowUps = (byte)Math.Clamp(Atoi(value), 0, 2);
                return true;
            }
            else if (Util.StringEqualsNoCase(key, "ShowPlayTime"))
            {
                g_config.ShowPlayTime = (byte)Math.Clamp(Atoi(value), 0, 2);   // port
                return true;
            }
            else if (Util.StringEqualsNoCase(key, "ExtendedAspectRatio"))
            {
                string s;
                int h = 224;
                bool nospr = false, novis = false;
                // todo: make it not depend on the order
                while ((s = Util.NextDelim(ref value, ',')) != null)
                {
                    if (s == "extend_y")
                    {
                        h = 240; g_config.ExtendY = true;
                    }
                    else if (s == "16:9")
                        g_config.ExtendedAspectRatio = (byte)((h * 16 / 9 - 256) / 2);
                    else if (s == "16:10")
                        g_config.ExtendedAspectRatio = (byte)((h * 16 / 10 - 256) / 2);
                    else if (s == "18:9")
                        g_config.ExtendedAspectRatio = (byte)((h * 18 / 9 - 256) / 2);
                    else if (s == "21:9")
                        g_config.ExtendedAspectRatio = (byte)((h * 21 / 9 - 256) / 2);
                    else if (s == "4:3")
                        g_config.ExtendedAspectRatio = 0;
                    else if (s == "auto")
                        g_config.AutoAspect = true;
                    else if (s == "unchanged_sprites")
                        nospr = true;
                    else if (s == "no_visual_fixes")
                        novis = true;
                    else
                        return false;
                }
                g_config.UnchangedSprites = nospr;
                if (g_config.ExtendedAspectRatio != 0 && !nospr)
                    g_config.Features0 |= Features.kFeatures0_ExtendScreen64;
                if (g_config.ExtendedAspectRatio != 0 && !novis)
                    g_config.Features0 |= Features.kFeatures0_WidescreenVisualFixes;
                return true;
            }
            else if (Util.StringEqualsNoCase(key, "DisplayPerfInTitle"))
            {
                return ParseBool(value, ref g_config.DisplayPerfTitle);
            }
            else if (Util.StringEqualsNoCase(key, "DisableFrameDelay"))
            {
                return ParseBool(value, ref g_config.DisableFrameDelay);
            }
            else if (Util.StringEqualsNoCase(key, "Language"))
            {
                g_config.Language = value;
                return true;
            }
        }
        else if (section == 4)
        {
            if (Util.StringEqualsNoCase(key, "ItemSwitchLR"))
                return ParseBoolBit(value, ref g_config.Features0, Features.kFeatures0_SwitchLR);
            else if (Util.StringEqualsNoCase(key, "ItemSwitchLRLimit"))
                return ParseBoolBit(value, ref g_config.Features0, Features.kFeatures0_SwitchLRLimit);
            else if (Util.StringEqualsNoCase(key, "TurnWhileDashing"))
                return ParseBoolBit(value, ref g_config.Features0, Features.kFeatures0_TurnWhileDashing);
            else if (Util.StringEqualsNoCase(key, "MirrorToDarkworld"))
                return ParseBoolBit(value, ref g_config.Features0, Features.kFeatures0_MirrorToDarkworld);
            else if (Util.StringEqualsNoCase(key, "CollectItemsWithSword"))
                return ParseBoolBit(value, ref g_config.Features0, Features.kFeatures0_CollectItemsWithSword);
            else if (Util.StringEqualsNoCase(key, "CarriedObjectsOnTop"))
                return ParseBoolBit(value, ref g_config.Features0, Features.kFeatures0_CarriedObjectsOnTop);
            else if (Util.StringEqualsNoCase(key, "MushroomOnce"))
                return ParseBoolBit(value, ref g_config.Features0, Features.kFeatures0_MushroomOnce);
            else if (Util.StringEqualsNoCase(key, "OpenWorld"))
                return ParseBoolBit(value, ref g_config.Features0, Features.kFeatures0_OpenWorld);
            else if (Util.StringEqualsNoCase(key, "PondBigGifts"))
                return ParseBoolBit(value, ref g_config.Features0, Features.kFeatures0_PondBigGifts);
            else if (Util.StringEqualsNoCase(key, "BreakPotsWithSword"))
                return ParseBoolBit(value, ref g_config.Features0, Features.kFeatures0_BreakPotsWithSword);
            else if (Util.StringEqualsNoCase(key, "BreakPotsWithFirstSword"))
                return ParseBoolBit(value, ref g_config.Features0, Features.kFeatures0_PotsWithFirstSword);
            else if (Util.StringEqualsNoCase(key, "DisableLowHealthBeep"))
                return ParseBoolBit(value, ref g_config.Features0, Features.kFeatures0_DisableLowHealthBeep);
            else if (Util.StringEqualsNoCase(key, "SkipIntroOnKeypress"))
                return ParseBoolBit(value, ref g_config.Features0, Features.kFeatures0_SkipIntroOnKeypress);
            else if (Util.StringEqualsNoCase(key, "ShowMaxItemsInYellow"))
                return ParseBoolBit(value, ref g_config.Features0, Features.kFeatures0_ShowMaxItemsInYellow);
            else if (Util.StringEqualsNoCase(key, "MoreActiveBombs"))
                return ParseBoolBit(value, ref g_config.Features0, Features.kFeatures0_MoreActiveBombs);
            else if (Util.StringEqualsNoCase(key, "CarryMoreRupees"))
                return ParseBoolBit(value, ref g_config.Features0, Features.kFeatures0_CarryMoreRupees);
            else if (Util.StringEqualsNoCase(key, "MiscBugFixes"))
                return ParseBoolBit(value, ref g_config.Features0, Features.kFeatures0_MiscBugFixes);
            else if (Util.StringEqualsNoCase(key, "GameChangingBugFixes"))
                return ParseBoolBit(value, ref g_config.Features0, Features.kFeatures0_GameChangingBugFixes);
            else if (Util.StringEqualsNoCase(key, "CancelBirdTravel"))
                return ParseBoolBit(value, ref g_config.Features0, Features.kFeatures0_CancelBirdTravel);
        }
        else if (section == 6)
        {
            // host extension: [gamepad] (Deadzone, analog_stick, the former configurator's mapping) is read by Presentation.Input.InputBindings
            return true;
        }
        return false;
    }

    private static bool ParseOneConfigFile(string filename, int depth)
    {
        byte[] raw = Util.ReadWholeFile(filename, out int len);
        if (raw == null)
            return false;
        string filedata = System.Text.Encoding.UTF8.GetString(raw, 0, len), p;

        int section = -2;

        for (int lineno = 1; (p = Util.NextLineStripComments(ref filedata)) != null; lineno++)
        {
            if (p.Length == 0)
                continue; // empty line
            if (p[0] == '[')
            {
                section = GetIniSection(p);
                if (section < 0)
                    Console.Error.Write($"{filename}:{lineno}: Invalid .ini section {p}\n");
            }
            else if (p[0] == '!' && Util.SkipPrefix(p.Substring(1), "include ") != null)
            {
                string tt = p.Substring(8);
                string new_filename = Util.ReplaceFilenameWithNewPath(filename, Util.NextPossiblyQuotedString(ref tt));
                if (depth > 10 || !ParseOneConfigFile(new_filename, depth + 1))
                    Console.Error.Write($"Warning: Unable to read {new_filename}\n");
            }
            else if (section == -2)
            {
                Console.Error.Write($"{filename}:{lineno}: Expecting [section]\n");
            }
            else
            {
                string v = Util.SplitKeyValue(ref p);
                if (v == null)
                {
                    Console.Error.Write($"{filename}:{lineno}: Expecting 'key=value'\n");
                    continue;
                }
                if (section >= 0 && !HandleIniConfig(section, p, v))
                    Console.Error.Write($"{filename}:{lineno}: Can't parse '{p}'\n");
            }
        }
        return true;
    }

    /// <summary>
    /// Port: a fresh config, with no key and no button yet. The C reads its config once; the launcher on Android reads
    /// it again in the same process at each option changed, and the keys added each time ended up out of room.
    /// </summary>
    private static void StartAfresh()
    {
        Instance = new Config();
        g_config.MsuVolume = 100;  // default msu volume, 100%
        Array.Clear(keymap_hash_first);
        keymap_hash_size = 0;
        Array.Clear(has_keynameid);
        Array.Clear(joymap_first);
        joymap_size = 0;
        has_joypad_controls = false;
    }

    /// <summary>
    /// Port: the config from (section, key, value) lines instead of a file, as ParseConfigFile reads them: the
    /// engine's settings translated (Triforge.Engine.Settings.ConfigTranslation). A fresh config, then each line
    /// through the C's own parser, then the default keys.
    /// </summary>
    public static void Load(IEnumerable<(string Section, string Key, string Value)> lines)
    {
        StartAfresh();
        Apply(lines);
        RegisterDefaultKeys();
    }

    /// <summary>Port: lines applied over the config in place (a setting changed while the game runs).</summary>
    public static void Apply(IEnumerable<(string Section, string Key, string Value)> lines)
    {
        foreach (var (section, key, value) in lines)
        {
            int s = GetIniSection("[" + section + "]");
            if (s < 0 || !HandleIniConfig(s, key, value ?? ""))
                Console.Error.Write($"Warning: setting [{section}] {key} = '{value}' not understood\n");
        }
        LinkHair.Refresh();   // port: a hair color chosen while the game runs shows at once
    }

    public static void ParseConfigFile(string filename = null)
    {
        StartAfresh();

        if (filename != null || !ParseOneConfigFile("zelda3.user.ini", 0))
        {
            if (filename == null)
                filename = "zelda3.ini";
            if (!ParseOneConfigFile(filename, 0))
                Console.Error.Write($"Warning: Unable to read config file {filename}\n");
        }
        RegisterDefaultKeys();
    }
}
