# Sound

`Game.Sound` ([GameSound](GameSound)) plays the game's sound effects and music, replaces them with files, plays the
mod's own sounds and loops, and lets a mod process chosen sounds itself.

## The game's sounds

```csharp
Game.Sound.PlayEffect(SoundEffect.Secret);            // the little tune of a secret found
Game.Sound.PlayMusic(MusicTrack.DarkWorld);
Game.Sound.PlayAmbient(AmbientSound.HeavyRain);       // the game sets its own again at each change of place
Game.Sound.FadeOutMusic();
```

[SoundEffect](SoundEffect), [MusicTrack](MusicTrack) and [AmbientSound](AmbientSound) name every sound of the game.

## Your files

Sound files go in the mod's `Content` folder.

```csharp
Game.Sound.PlayEffectFile(context, "Content/click.ogg");
Game.Sound.PlayEffectFile(context, "Content/click.ogg", pan: -0.5f, volume: 0.6f);   // to the left, softer
Game.Sound.PlayMusicFile(context, "Content/theme.ogg", loopSeconds: 4.2);            // loops back to 4.2 s
```

## Replacing the game's sounds

```csharp
Game.Sound.ReplaceEffect(context, SoundEffect.Secret, "Content/chime.ogg");
Game.Sound.ReplaceMusic(context, MusicTrack.Kakariko, "Content/village.ogg", loopSeconds: 0);
Game.Sound.ResetEffect(SoundEffect.Secret);           // the game's own again
Game.Sound.ResetMusic(MusicTrack.Kakariko);
```

A whole music pack (one file a track, as the MSU-1 packs) is given as a function from the track's number to its
file:

```csharp
string folder = context.PathOf("Content/pack");
Game.Sound.UseMusicPack(track => Path.Combine(folder, $"track-{track}.ogg"));
```

## Loops

A stream, crickets, the wind: `PlayLoop` plays without end, with a volume and a position that can change at any
time without a click, and `Stop` fades it out.

```csharp
var crickets = Game.Sound.PlayLoop(context, "Content/crickets.ogg", volume: 0);
Game.Events.Frame.Ended.Subscribe(e =>
{
    if (crickets != null)
        crickets.Volume = Game.Time.IsNight ? 0.5f : 0f;      // it rises and falls smoothly
});
```

## Send buses: your own effects

A mod can process chosen sounds of the game itself (reverb, echo, filters) without touching the original sound. It
opens a **bus**, sends sounds to it, and gives a function that receives the bus and writes the processed sound.

```csharp
var bus = Game.Sound.CreateBus(context, "echo");
if (bus != null)
{
    var delay = new float[bus.SampleRate];             // half a second, stereo
    int at = 0;
    bus.Effects = 0.6f;                                // every sound effect, at 60 %
    bus.SetEffect(SoundEffect.LowHealthBeep, 0);       // except the low health beep
    bus.Process = block =>
    {
        for (int i = 0; i < block.Frames * 2; i++)
        {
            float echoed = delay[at];
            delay[at] = block.Input[i] + echoed * 0.4f;
            block.Output[i] = echoed;                  // the processed sound alone
            at = (at + 1) % delay.Length;
        }
    };
}
```

- **What is sent**, each with a send level from 0 to 1 (nothing at first): the sound effects (`Effects`, or one by
  one with `SetEffect`), the ambient loops (`Ambients`, `SetAmbient`), the music (`Music`), and the mod's own files
  (`bus.PlayEffectFile`).
- **The function** receives one [SoundBusBlock](SoundBusBlock) a frame of the game: `Input` is the bus in
  interleaved stereo from -1 to 1, `Frames` its length; it writes the processed sound into `Output`, which is mixed
  with the game's at the level `Return`.
- It runs while the sound is being made: do sound only, quickly, with no allocation, touching nothing of the game,
  and keep nothing of the block after the call. A function that throws is logged and removed.
- Change the settings from the game's side (an event, a frame): the function reads them at the next block.
- There are 4 buses for all mods together: `CreateBus` gives null when none is left. `bus.Close()` gives one back.

## Good to know

- The original sound is never changed: with no mod, the game sounds as it always did.
- The player's options (music or effects off) apply to everything a mod plays.
- Never ship music or samples taken out of the game.
