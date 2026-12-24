# Texts

Every text can be read and changed: the messages of the game's text box (`Game.Texts`) and the texts of the
engine's own screens (`Game.Texts.Engine`: pause, options, key hints, the mods' pages, loading). Each one has its
original (`Original`), the text shown (`Text`, to change) and `Reset()`.

## The game's messages

A message of the game is reached by its name ([MessageId](MessageId), [TextRegistry](TextRegistry), [Message](Message)).

```csharp
var message = Game.Texts[MessageId.SignLostWoods];
context.Log(message.Original);                               // the game's text
message.Text = "Ah, [Name]! Take this.";                     // shown in its place, everywhere
message.SetText(() => $"You have {Game.Link.Rupees} rupees.");   // made each time it shows
message.Reset();                                             // the game's text again

foreach (var found in Game.Texts.Search("sword"))
    context.Log($"{found.Id:X3}: {found.Original}");
```

## Your own messages

```csharp
var hello = Game.Texts.Add("Hello [Name]! The bridge is to the east.");
hello.Show();                                                // opens the game's text box
Game.Texts.Show("One line, once.");                          // with no message kept
```

Texts are written as the game writes them, with commands in square brackets:

| Command | What it does |
|---|---|
| `[Name]` | The player's name. |
| `[2]`, `[3]` | Go to the second or third line. |
| `[Scroll]` | Scroll the box up one line. |
| `[Waitkey]` | Wait for a button. |
| `[Clear]` | Empty the box and go back to its first line. |
| `[Choose]`, `[Choose2]`, `[Choose3]` | The game's choices between lines. |
| `[A]`... | A button's picture. |

A text with no `[2]`, `[3]` or `[Scroll]` is cut into lines by itself. Accented letters are drawn from the game's
own letters.

## Asking a question

```csharp
Game.Texts.Ask("Open the gate?", new[] { "Yes", "No" }, answer =>
{
    if (answer == 0)
        Game.Sound.PlayEffect(SoundEffect.Secret);
});
```

## Changing a text as it shows

`Game.Events.Text.Showing` is raised before any message shows, the game's and the mods'. A handler may change the
text for this time, or skip the message.

```csharp
Game.Events.Text.Showing.Subscribe(e =>
{
    if (e.Message.Id == MessageId.SignLostWoods)
        e.Text += "[Scroll]Today only.";
});
Game.Events.Text.Closed.Subscribe(e => context.Log($"{e.Message.Name} closed, answer {e.Answer}"));
```

## The engine's texts

The texts of the engine's screens have a key (`pause.continue`, `options.VIDEO.Filter.label`, `hints.back`...) and
say where they show (`Where`).

```csharp
Game.Texts.Engine["pause.continue"].Text = "Back to the adventure";
foreach (var text in Game.Texts.Engine.Search("save"))
    context.Log($"{text.Key}: {text.Text} ({text.Where})");
Game.Texts.Engine.ResetAll();
```

A text with `{0}`, `{1}`... receives its parts as it shows: keep them in a changed text.

## A text as a picture

To write on the screen yourself, a line of text becomes a picture, in the game's letters.

```csharp
var label = Game.Texts.Picture("BONUS STAGE");
Game.Events.Frame.Ended.Subscribe(e =>
{
    if (Game.World.IsPlaying)
        Game.Graphics.DrawScreen(label, 0, 16, 200);
});
```

## Good to know

- The words drawn as pictures in the game (the item names of the menu, the title) are graphics, not texts:
  [Graphics](Graphics).
- On the Japanese versions of the game, the letters a mod adds to the font do not exist.
- Texts can be changed with no code: [Data files](Data-Files).
