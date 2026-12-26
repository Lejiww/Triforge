using Triforge.ZeldaGame;

namespace Triforge.Engine.Settings;

/// <summary>
/// Which game file is played, seen after each game frame from the game's modules: the file select's load (module
/// 0x05 after the file select or the naming; a file just named is new) opens it, the title (module 0x00) closes it.
/// Its options then apply (<see cref="SettingsStore"/>).
/// </summary>
public static class GameFileWatch
{
    private static int s_module = -1, s_namedFile;

    public static void AfterFrame()
    {
        Watch();
        Play.ExploredPlaces.AfterFrame();
        ItemChoice.AfterFrame();
    }

    private static void Watch()
    {
        int module = Ram.main_module_index;
        if (module == s_module)
            return;
        if (s_module == 0x04)
            s_namedFile = Ram.srm_var1 >> 1;   // naming done: the file select shows the new file, played next
        if (module == 0x05 && s_module is >= 0 and <= 0x04)
        {
            int file = Ram.srm_var1 >> 1;
            bool isNew = s_module == 0x04 || file == s_namedFile;
            s_namedFile = 0;
            SettingsStore.OpenFile(file, isNew);
            Play.ExploredPlaces.Open(file, isNew);
        }
        else if (module == 0x00)
            SettingsStore.CloseFile();
        s_module = module;
    }

    /// <summary>What it has seen (a state kept in memory has it, <see cref="GameFileEvents"/>): the last module, the file just named.</summary>
    internal static (int Module, int Named) Seen
    {
        get => (s_module, s_namedFile);
        set => (s_module, s_namedFile) = value;
    }

    /// <summary>A state was loaded (save state, replay): the game file it holds is the one played.</summary>
    public static void StateLoaded()
    {
        s_module = Ram.main_module_index;
        int file = Ram.srm_var1 >> 1;
        if (s_module >= 0x05 && file is >= 1 and <= 3)
        {
            SettingsStore.OpenFile(file, false);
            Play.ExploredPlaces.StateLoaded(file);
        }
        ItemChoice.StateLoaded();
    }
}

/// <summary>
/// The game's events with the game files' options kept beside them: a file copied or erased on the file select
/// takes its options, achievements and places seen along; every event then goes on to <paramref name="inner"/>.
/// </summary>
public sealed class GameFileEvents : IGameEvents
{
    private readonly IGameEvents _inner;

    public GameFileEvents(IGameEvents inner) => _inner = inner;

    public void OnItemReceived(byte item) => _inner.OnItemReceived(item);
    public void OnSpriteKilled(int k) => _inner.OnSpriteKilled(k);
    public void OnTerrainBroken(int kind, int x, int y) => _inner.OnTerrainBroken(kind, x, y);
    public void OnGroundDug(int x, int y) => _inner.OnGroundDug(x, y);
    public void OnBonk() => _inner.OnBonk();

    public void OnStateLoaded(string file)
    {
        GameFileWatch.StateLoaded();
        Achievements.AchievementBook.StateLoaded();
        _inner.OnStateLoaded(file);
    }

    public void OnStateSaved(string file) => _inner.OnStateSaved(file);
    // A state kept in memory: the game file whose options apply and what GameFileWatch has seen, exactly (a save
    // state's file only tells the game file it holds), the layers above's part, then the places Link has been to.
    public byte[] CaptureState()
    {
        var ms = new System.IO.MemoryStream();
        var w = new System.IO.BinaryWriter(ms);
        w.Write((byte)1);
        w.Write(SettingsStore.CurrentFile);
        var (module, named) = GameFileWatch.Seen;
        w.Write(module);
        w.Write(named);
        byte[] inner = _inner.CaptureState();
        w.Write(inner?.Length ?? -1);
        if (inner != null)
            w.Write(inner);
        int[] places = Play.ExploredPlaces.All;
        w.Write((byte)places.Length);
        foreach (int p in places)
            w.Write((byte)p);
        w.Flush();
        return ms.ToArray();
    }

    public void OnStateRestored(byte[] part)
    {
        byte[] inner = null;
        if (part is { Length: > 0 } && part[0] == 1)
        {
            var r = new System.IO.BinaryReader(new System.IO.MemoryStream(part, 1, part.Length - 1));
            int file = r.ReadInt32();
            GameFileWatch.Seen = (r.ReadInt32(), r.ReadInt32());
            if (file is >= 1 and <= 3)
            {
                SettingsStore.OpenFile(file, false);
                Play.ExploredPlaces.StateLoaded(file);
            }
            else
                SettingsStore.CloseFile();
            int n = r.ReadInt32();
            inner = n < 0 ? null : r.ReadBytes(n);
            if (r.BaseStream.Position < r.BaseStream.Length)   // (a replay of before 1.0.5 has none)
                Play.ExploredPlaces.All = System.Array.ConvertAll(r.ReadBytes(r.ReadByte()), p => (int)p);
        }
        else
            GameFileWatch.StateLoaded();
        Achievements.AchievementBook.StateLoaded();
        _inner.OnStateRestored(inner);
    }

    public void OnFileWriting(bool before) => _inner.OnFileWriting(before);
    public void OnFileSaved(int file)
    {
        Achievements.AchievementBook.Flush();   // its time played written with it
        Play.ExploredPlaces.Save(file);
        _inner.OnFileSaved(file);
    }

    public void OnFileCopied(int from, int to)
    {
        SettingsStore.CopyFile(from, to);
        Achievements.AchievementBook.CopyFile(from, to);
        Play.ExploredPlaces.CopyFile(from, to);
        _inner.OnFileCopied(from, to);
    }

    public void OnFileErased(int file)
    {
        SettingsStore.EraseFile(file);
        Achievements.AchievementBook.EraseFile(file);
        Play.ExploredPlaces.EraseFile(file);
        _inner.OnFileErased(file);
    }

    public byte ChooseFileButtons(int file, byte buttons) => _inner.ChooseFileButtons(file, buttons);
    public void OnFileSelectLinkDrawn(int file, int oam) => _inner.OnFileSelectLinkDrawn(file, oam);
}
