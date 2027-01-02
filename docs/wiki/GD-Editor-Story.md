# GD Editor: The Story

How to make one place of your game remember what happened in another: a guard who helps Link once he has met somebody, a bridge that stays repaired, a
quest over three maps. In the [GD Editor](GD-Editor) this is done with [events](GD-Editor-Events) and the marks they leave. The page **Story**, over the map,
lists those marks.

## Switches, variables and self switches

| Mark | What it is | Use it for |
|---|---|---|
| **Switch** | A named on/off mark, kept with the game file | "the elder was met", "the bridge is open" |
| **Variable** | A named number, kept with the game file | What is counted: relics found, friends made |
| **Self switch** | A switch that belongs to one event. Each event has four: A, B, C and D | What only this event has to remember: "this chest is empty" |

One event changes a mark with a command (**Control switches**, **Control variables**, **Control self switch**). Another event has a page that is at work only
when the mark is on (**Only if…**). That is the whole idea; every quest is made of it.

## Your first quest

A man in the forest has to be met. Then the guard in the village gives Link something, once.

1. Press **Story**, over the map. Type `Met the man` into **Name of the new switch…** and press **Add**.
2. Open the map of the forest. On the tab **Events** press **Events & items**, choose **Person**, and click a tile.
3. His window opens. Double-click the line with his text and change it. Press **Add command**, choose **Control switches**, choose `Met the man` and **ON**.
   Press **Done**.
4. Open the map of the village and put the guard there in the same way. His first page says: "I talk only to friends of the man in the forest."
5. In the guard's window press **Copy page**, then **Paste page**. Page 2 looks as page 1. Under **Only if…** tick **Switch** and choose `Met the man`.
   Change its text: "You know him? Take this." Then add **Give an item**, and after it **Control self switch**: A, **ON**.
6. Press **Paste page** again for page 3. Under **Only if…** tick **Self switch** A. Its text: "Good luck!"
7. Press **Done**, then **F9** on the map. Go to the guard, then to the man, then to the guard again, twice.

The game always takes the **last** page whose conditions hold. That is why the newest state of an event is its last page.

## The Story page

| Part | What it shows |
|---|---|
| **Switches**, **Variables** | All of them, with a number and a name. Type a name and press **Add** for a new one. **Edit all names…** opens the whole list |
| **Common events** | [The lists of commands](#common-events) every event can call. **Edit common events…** opens them |
| **All events** | Every event of every map, with its pages and their conditions. **Edit event** opens it, **Find on map** goes to it |

**Find by name, number or map…** searches. **Where used**, at a switch or a variable, lists each event that changes it or waits for it. This is the
quickest way to find why a door does not open.

Name every switch. "0007" says nothing in a month.

**Tools › Switches...** and **Tools › Variables...** open the same lists. Wherever a switch or a variable is asked for, a button shows its number and name
and opens the same selector.

The selector's last group, **The game's story**, holds the game's own switches and variables. They start at number
9001 and are the game file's own marks, not marks of your own: "Uncle left the house", "Uncle gave the sword",
"Zelda at the sanctuary", each pendant and crystal; the variables Chapter (the story's step), Pendants, Crystals,
Follower, Map marker, Starting point and Dungeon. Your events read and change them like the others; Pendants and
Crystals are counted and cannot be set.

## Common events

A *common event* is a list of commands kept once for the whole game. **Tools › Common events...** (or the database's
**Common events** page) lists them: **New**, **Delete**, and for the one chosen its **Name**, how it **Runs** and
its commands.

| Runs | Meaning |
|---|---|
| **Only when a command calls it** | An event runs it with **Call common event**; an item of your own can run it too |
| **Autorun while the switch is on (Link held)** | It runs by itself while the switch chosen is on |
| **Parallel process while the switch is on** | It runs by itself beside the game while the switch chosen is on |
| **When a scene of the game's story happens** | It runs when the scene chosen happens |

**From template** makes one that is ready and can be changed: **Healing fountain**, **Save shrine**, **Treasure reward**, **Earthquake**, **Magic refill**,
**Timed challenge start**, **Timed challenge finish**, **Victory reward**. Then an event of a map runs it with **Call common event**.

Use one when the same thing happens in several places. A healing fountain on five maps is then changed once.

## The real game's story as events

In a project begun with **Edit a copy**, the story of A Link to the Past is not hidden in the game's code: each
of its scenes is an event, or a common event, whose trigger is **When a scene of the game's story happens**. The
game's characters play the scene as in the game; the event's commands write what the story records at that moment
(switches, the story's step, a pendant given). Change the commands and the story changes.

Two lines appear only in those events and are not offered by **Add command**:

| Line | Meaning | A double click |
|---|---|---|
| **The game's words** | A person of the scene says one of the game's own messages. Delete the line and the person no longer says it | Opens the database's **Texts** page at that message |
| **The game's gift** | What a person of the scene gives, as the game gives it | Opens the database at that person |

**Back to the game's**, under the scene's choice, puts the scene's commands back as the game writes it.

The story's *gates* (when the Master Sword can be taken, when the castle's barrier opens, when Ganon's Tower opens,
Link's form in the Dark World) are set in the database's **Story** page: see
[Database](GD-Editor-Database#story).

## When a quest does not go on

| What you see | Look at |
|---|---|
| The person always says the first text | Is the switch turned on? See **Where used** on the **Story** page. Does the right page ask for the same switch? |
| The person never says the middle text | The conditions of a later page hold as well: the last one is taken |
| A chest can be opened again and again | Its first page has to turn a self switch on, its second page has to ask for it |
| Link cannot move | An **Autorun** page goes on for ever: one of its commands has to change what the page asks for |
| It worked once, and in the next test not | A test starts a new game each time, with every switch off: see [Testing and sharing](GD-Editor-Testing-and-Sharing#test-play) |

A game made of events alone, written in code, is described in [A complete game](A-Complete-Game).
