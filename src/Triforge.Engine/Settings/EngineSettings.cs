using System;
using System.Text.Json.Serialization;

namespace Triforge.Engine.Settings;

/// <summary>
/// The engine's general settings (settings.json next to the game), applied at every start: the display, the HD
/// effects, the sound, the controls, the system. What changes how the game plays belongs to each game file
/// (<see cref="GameFileOptions"/>); the defaults of a new game file are <see cref="NewGameDefaults"/>.
/// </summary>
public sealed class EngineSettings
{
    public DisplaySettings Display { get; set; } = new();
    public EffectSettings Effects { get; set; } = new();
    public AudioSettings Audio { get; set; } = new();
    public ControlSettings Controls { get; set; } = new();
    public TouchSettings Touch { get; set; } = new();
    public SystemSettings System { get; set; } = new();
    public GameFileOptions NewGameDefaults { get; set; } = new();
}

public enum CounterPlace { Off, Title, Screen }

/// <summary>How a phone's screen is held: lying down, as the phone is turned, or upright.</summary>
public enum ScreenTurn { Landscape, Auto, Portrait }

/// <summary>The panel on a device's second screen: Auto, the consoles with two screens; Always, any other screen connected too.</summary>
public enum SecondScreenMode { Auto, Always, Never }
public enum PanelPage { Items, Map, Menu }

public sealed class DisplaySettings
{
    /// <summary>"auto" (the window from WindowScale, the desktop in fullscreen) or "WxH".</summary>
    public string Resolution { get; set; } = "auto";
    /// <summary>The window as a multiple of the SNES picture (1-6), with Resolution "auto".</summary>
    public int WindowScale { get; set; } = 3;
    public bool Fullscreen { get; set; }
    /// <summary>The largest picture of its shape, not a whole multiple of the SNES's (a phone or a tablet: its screen is small).</summary>
    public bool FillScreen { get; set; } = OperatingSystem.IsAndroid();
    public bool VSync { get; set; }
    /// <summary>Pictures per second, 0 for no limit; the game itself stays at 60 frames per second.</summary>
    public int FpsLimit { get; set; } = 60;
    /// <summary>"4:3" (the SNES's), "auto" (the screen's shape), "16:9", "16:10", "18:9", "21:9", as the C reads it (", unchanged_sprites"
    /// or ", no_visual_fixes" may follow). Applied at start.</summary>
    public string AspectRatio { get; set; } = "4:3";
    /// <summary>Sixteen more lines at the bottom. Applied at start.</summary>
    public bool TallerScreen { get; set; }
    /// <summary>With a wide or taller picture, the enemies wake and leave where the SNES's 4:3 picture has them do so.</summary>
    public bool ConsoleEnemies { get; set; }
    public bool FastRenderer { get; set; }
    /// <summary>The game's HUD at the sides of a wide picture, not where the 4:3 one ends.</summary>
    public bool HudAtEdges { get; set; }
    /// <summary>The HUD's pieces the player moved ("Life:R16,T15;Rupees:C-20,T15": from the left, the right or the centre, from
    /// the top or the bottom), "" for none.</summary>
    public string HudLayout { get; set; } = "";
    /// <summary>A filter's name (Presentation.Shaders), "" for none.</summary>
    public string Filter { get; set; } = "";
    /// <summary>A screen effect's name, "" for none.</summary>
    public string ScreenEffect { get; set; } = "";
    /// <summary>The game's picture darker or brighter, 50-150 %; 100: as it is.</summary>
    public int Brightness { get; set; } = 100;
    public bool MotionSmoothing { get; set; } = true;
    public CounterPlace ShowFps { get; set; }
    public CounterPlace ShowUps { get; set; }
    /// <summary>The time played on the game file (counted with its achievements), where the FPS go.</summary>
    public CounterPlace ShowPlayTime { get; set; }
    /// <summary>The engine's menus' text, in percent of its design size: 100, 115 or 130.</summary>
    public int MenuTextSize { get; set; } = 100;
    /// <summary>A phone or a tablet: which way the game is played on it.</summary>
    public ScreenTurn Orientation { get; set; }
    /// <summary>The hearts, the counters, the items and the map on a second screen.</summary>
    public SecondScreenMode SecondScreen { get; set; }
    /// <summary>The game's HUD leaves the picture while the panel shows it.</summary>
    public bool HudOnPanel { get; set; } = true;
    /// <summary>The page the panel shows.</summary>
    public PanelPage PanelPage { get; set; }
    /// <summary>How near its map is: 0 the whole world, 1 as wide as the page, then each time half as near again.</summary>
    public int PanelMapZoom { get; set; } = 1;
    /// <summary>The menu on the panel's third page ("ModId/its line on the mod's page"), "" for none chosen.</summary>
    public string PanelMenu { get; set; } = "";
}

public enum WorldMapStyle { Original, OriginalHd, RealWorld, Parchment }
public enum MapNamesMode { Off, Parchment, Always }
public enum WaterStyle { Painted, Realistic }

public sealed class EffectSettings
{
    public bool Water { get; set; }
    public bool WaterSurface { get; set; } = true;
    /// <summary>The HD water surface's look.</summary>
    public WaterStyle WaterStyle { get; set; }
    public bool WaterFoam { get; set; } = true;
    public bool WaterMist { get; set; } = true;
    public bool Reflections { get; set; } = true;
    public bool SkyReflection { get; set; } = true;
    public bool WaterGlints { get; set; } = true;
    public bool Caustics { get; set; }
    public bool Lights { get; set; }
    /// <summary>With the HD lights: how strong the glow of the flames is and their light on what is around them, percent.</summary>
    public int LightStrength { get; set; } = 100;
    /// <summary>With the HD lights: the lit rooms in a dim light, their torches glowing, Link's lamp lighting around him.</summary>
    public bool Ambience { get; set; }
    public bool CloudShadows { get; set; }
    public bool DarkMiasma { get; set; }
    public bool Atmosphere { get; set; }
    public bool SoftShadows { get; set; }
    public WorldMapStyle WorldMap { get; set; } = WorldMapStyle.RealWorld;
    /// <summary>The places' names on the Real world and Parchment maps.</summary>
    public MapNamesMode MapNames { get; set; } = MapNamesMode.Parchment;
    /// <summary>The other mode 7 scenes (the title's Triforce, the ending...) drawn at 4x.</summary>
    public bool ZoomEffects { get; set; }
    public bool NoSpriteLimit { get; set; }
    public bool WideCamera { get; set; } = true;
}

/// <summary>How far the sound effects go to the left and right speaker: as the game does, less, not at all.</summary>
public enum EffectSidesMode { Original, Softer, Off }

public enum MsuMode { Off, Msu, Deluxe, Opuz, DeluxeOpuz }

public sealed class AudioSettings
{
    public bool Enabled { get; set; } = true;
    /// <summary>The whole sound's volume, 0-100 %.</summary>
    public int Volume { get; set; } = 100;
    public int Frequency { get; set; } = 44100;
    public int Channels { get; set; } = 2;
    public int Samples { get; set; } = 2048;
    public bool Music { get; set; } = true;
    public bool SoundEffects { get; set; } = true;
    public EffectSidesMode EffectSides { get; set; }
    public MsuMode Msu { get; set; }
    public string MsuPath { get; set; } = "";
    /// <summary>The MSU music's volume, 0-100 %.</summary>
    public int MsuVolume { get; set; } = 100;
    public bool ResumeMsu { get; set; }
}

public sealed class ControlSettings
{
    /// <summary>The 12 SNES buttons on the keyboard (Up, Down, Left, Right, Select, Start, A, B, X, Y, L, R), by key name; "" the defaults.</summary>
    public string Keyboard { get; set; } = "";
    /// <summary>The pause menu's key, or up to four keys held together ("A & B"); "" the default.</summary>
    public string KeyboardMenu { get; set; } = "";
    /// <summary>The 12 SNES buttons on a controller, by input name; "" the defaults.</summary>
    public string Gamepad { get; set; } = "";
    public string GamepadMenu { get; set; } = "";
    /// <summary>What marks a moment for a bug report on the keyboard, held together ("M"; "none": nothing).</summary>
    public string KeyboardMark { get; set; } = "";
    /// <summary>The same on a controller.</summary>
    public string GamepadMark { get; set; } = "";
    /// <summary>What saves and goes back to the game files, held together ("L & R & ..."); "" the SNES's L, R, Start and Select, "none" nothing.</summary>
    public string KeyboardSaveQuit { get; set; } = "";
    public string GamepadSaveQuit { get; set; } = "";
    /// <summary>Triforge's own shortcuts, one input or up to four held together ("A & B"); "" as they come, "none" nothing.
    /// Turbo (the key left of 1), a state saved and loaded (the player's own, apart from F1 to F10's), a picture of the screen (F11).</summary>
    public string KeyboardTurbo { get; set; } = "";
    public string GamepadTurbo { get; set; } = "";
    public string KeyboardSaveState { get; set; } = "";
    public string GamepadSaveState { get; set; } = "";
    public string KeyboardLoadState { get; set; } = "";
    public string GamepadLoadState { get; set; } = "";
    public string KeyboardScreenshot { get; set; } = "";
    public string GamepadScreenshot { get; set; } = "";
    /// <summary>What confirms and what goes back in the menus ("confirm, back"), where the player wants others than the game's A and B; "" theirs.</summary>
    public string KeyboardInMenus { get; set; } = "";
    public string GamepadInMenus { get; set; } = "";
    /// <summary>The sticks' dead zone (0-1).</summary>
    public float Deadzone { get; set; } = 0.3f;
    /// <summary>The left stick moves as the cross does.</summary>
    public bool StickAsDpad { get; set; } = true;
    /// <summary>The controller shakes when a mod asks (the game itself never does).</summary>
    public bool Vibration { get; set; } = true;
    /// <summary>1 the SNES's speed, 2 twice as fast.</summary>
    public int GameSpeed { get; set; } = 1;
    public bool TurboKey { get; set; } = true;
    /// <summary>2, 4 or 8 times the normal speed while the turbo key is held.</summary>
    public int TurboSpeed { get; set; } = 4;
}

public enum TouchButtons { Auto, Always, Never }

/// <summary>The buttons drawn over the game on a touch screen (a phone, a tablet).</summary>
public sealed class TouchSettings
{
    /// <summary>When they show: Auto, while no controller is connected.</summary>
    public TouchButtons Buttons { get; set; }
    /// <summary>10 (barely seen) to 100 (solid).</summary>
    public int Opacity { get; set; } = 40;
    /// <summary>In percent of the usual size: 70 to 130.</summary>
    public int Size { get; set; } = 100;
    /// <summary>The cross goes under the thumb wherever it lands on the left of the screen.</summary>
    public bool FollowThumb { get; set; }
    public bool Vibration { get; set; }
    /// <summary>A button more: the game at the turbo speed.</summary>
    public bool FastForward { get; set; }
    /// <summary>The groups the player moved ("Cross 3,-10; Menu 0,5": hundredths of the screen's height); "" the usual places.</summary>
    public string Layout { get; set; } = "";
    /// <summary>The same with the screen held upright (hundredths of the buttons' own height there).</summary>
    public string LayoutUpright { get; set; } = "";
}

public sealed class SystemSettings
{
    /// <summary>The game saved when it closes and resumed at the next start.</summary>
    public bool Autosave { get; set; }
    /// <summary>A button skips the opening story and the title (it plays before a game file is chosen).</summary>
    public bool SkipIntro { get; set; }
    /// <summary>The full-screen flashes softened (as the Virtual Console releases).</summary>
    public bool DimFlashes { get; set; }
    /// <summary>The texts' language (a language of the assets), "" the game's.</summary>
    public string Language { get; set; } = "";
    /// <summary>Link's look from a .zspr file, "" the game's.</summary>
    public string LinkGraphics { get; set; } = "";
    /// <summary>Link's hair as #RRGGBB (the Super Nintendo's 5 bits per channel), "" the game's own.</summary>
    public string LinkHairColor { get; set; } = "";
    /// <summary>The options show the debug menu (the debug mode, the bug logs).</summary>
    public bool DebugMenu { get; set; }
    /// <summary>The session is kept for a bug report (bug-log.jsonl, bug-log.tfreplay).</summary>
    public bool BugLog { get; set; } = true;
    /// <summary>The player was told how to report a bug.</summary>
    public bool BugReportsTold { get; set; }
    /// <summary>The debug mode: the mod makers' tools (Ctrl+I: the inspector); see <see cref="Settings.DebugMode"/>.</summary>
    public bool DebugMode { get; set; }
}

/// <summary>
/// The options of one game file (saves/fileN.json): how the game plays for that adventure. A new game file takes
/// <see cref="EngineSettings.NewGameDefaults"/>.
/// </summary>
public sealed class GameFileOptions
{
    public bool ItemsOnLR { get; set; }
    public bool LRCycleLimit { get; set; }
    /// <summary>The items put on L, R and X shown under the one on Y (with <see cref="ItemsOnLR"/>).</summary>
    public bool ShowLRItems { get; set; }
    public bool TurnWhileDashing { get; set; }
    public bool MirrorToDarkWorld { get; set; }
    public bool SwordCollectsItems { get; set; }
    public bool SwordBreaksPots { get; set; }
    public bool NoLowHealthBeep { get; set; }
    public bool MaxInYellow { get; set; }
    public bool MoreBombs { get; set; }
    public bool BigWallet { get; set; }
    public bool CarriedObjectsOnTop { get; set; }
    public bool MushroomOnce { get; set; }
    /// <summary>The open world (docs/dev/open-world.md): no screen transitions between the overworld's areas.</summary>
    public bool OpenWorld { get; set; }
    /// <summary>The pond of happiness takes 100 rupees at once, or as many as all the upgrades left cost.</summary>
    public bool PondBigGifts { get; set; }
    public bool BugFixes { get; set; }
    public bool GameChangingBugFixes { get; set; }
    public bool CancelBirdTravel { get; set; }
    /// <summary>The world map shows only the places Link has been to (Host/Rendering/WorldMapArt).</summary>
    public bool MapFog { get; set; }
    /// <summary>The achievements of the game file (Achievements/AchievementBook): unlocked as it is played.</summary>
    public bool Achievements { get; set; } = true;
    /// <summary>The items put on X, L and R in the item menu (<see cref="ItemChoice"/>); null: none ever.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int[] ItemsOnXLR { get; set; }
    /// <summary>The items' order in the item menu (<see cref="ItemChoice"/>); null: the game's own.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int[] ItemOrder { get; set; }

    public GameFileOptions Copy() => (GameFileOptions)MemberwiseClone();
}
