# GD Editor: Enemies and Bosses

How to make an enemy of your own in the [GD Editor](GD-Editor): its numbers, its special traits, its pictures, the way it
moves and its attacks. Bosses, people and traps are made the same way, with fewer settings.

An enemy can be changed in three places. Choose the one you need:

| You want to change | Do it here |
|---|---|
| The game's own enemy, wherever it stands | Database (**F8**), **Enemies**: choose it and change it |
| A new kind of enemy, beside the game's | Database, **Enemies**: **Duplicate**, then change the copy |
| One enemy at one place | [Its event](#one-enemy-at-one-place): **How it fights here…** |

## Make an enemy of your own

1. Press **F8** and open **Enemies**.
2. Choose an enemy of the game that does nearly what you want, and press **Duplicate**. (Or press **New in Enemy Studio**, and choose one under
   "It behaves like...".)
3. The copy opens on the tab **Enemy Studio**. Give it a name in the field at the top.
4. Change its hit points, its speed, its size, and give it a [trait](#traits) or two.
5. Press **OK**.
6. On a map, open the tab **Events**, press **Enemies**, choose yours by its name and click the map.
7. Press **F9** to try it, then **Ctrl+S** to save.

The game's own enemy stays as it was. What you change on your copy later changes everywhere you have put it. For another version, press **Duplicate**
again. **Remove** takes it away: where it stood, the game's enemy it was made from comes back.

**Bosses**, **People** and **Traps** have **New...** and **Duplicate** too. Their copies have no tab **Enemy Studio**; their numbers are on
**Stats** and **Drops**.

### The tabs

| Tab | What it is for |
|---|---|
| **Enemy Studio** | An enemy of your own: everything in one place, with the game's enemy and yours side by side |
| **Attacks** | Enemies and bosses: [their attacks](#attacks-of-your-own) and [how they move](#how-it-moves) |
| **Look** | [Pictures, colours and animations](#how-it-looks) |
| **Stats** | Life, speed, size, the damage of its touch, and which weapons hurt it |
| **Drops** | What it leaves when beaten |
| **Where** | A character of the game: the maps the game puts it on |
| **Says** | A person of the game: what it says and gives |

### The numbers

| Setting | What it does |
|---|---|
| **Hit points** | 0 to 255. The tab **Stats** also has a box for an enemy that is never hurt |
| **Speed (%)** | 25 to 250. 100 is the speed the game gives it. It changes how fast it walks |
| **Size (%)** | 25 to 400. The picture and the place where it is hit grow together |
| **Contact** | How much its touch hurts Link, in hearts |
| **Prize pack** | What it leaves when beaten. The pictures show the eight things the pack gives in turn |

**Reset stats and drops** puts the game's numbers back and keeps the name, the colours and the animations.

### Behave like another enemy

**Native behavior** gives your enemy the steps and attacks of another enemy, and leaves its pictures as they are: a soldier that
moves as a Stalfos, for example. **Original native AI** is its own way. Bosses are not in the list.

### Traits

A trait is a special gift. An enemy can have several.

| Trait | What it does |
|---|---|
| **Flying** | Hovers over water and pits. Walls still stop it |
| **Charging** | Rushes at Link when it is in line with him |
| **Shielded** | Blocks hits from the front until the hammer breaks the shield |
| **Huge** | Twice the size, two and a half times the life, a harder touch, slower |
| **Tiny** | Half the size, half the life, half the harm, quick |
| **Elite** | Golden: three times the life, twice the harm, quicker, and it leaves something better |
| **Fire** | Spits fireballs, and its touch burns Link. Fire does nothing to it, ice hurts it twice as much |
| **Ice** | Its touch slows Link, and the sword does half. Fire and the hammer hurt it twice as much |
| **Magic** | Teleports when it is hurt, and takes magic when it touches Link |
| **Draining** | Takes magic when it touches Link |
| **Thieving** | Takes ten rupees when it touches Link |
| **Summoning** | Calls up to three Keese |
| **Splitting** | Falls into two small ones when beaten |
| **Bursting** | Explodes when beaten, and hurts Link when he is near |

**Huge** takes the place of **Tiny**, and the other way round. Traits work on top of the numbers: a **Huge** enemy has more life than the number you typed.
**Clear traits** takes them all away. Try one at a time first.

### Entity material

**Entity material** changes how the picture is drawn, without changing the picture: how solid it is, its hue, saturation, contrast and brightness, and an effect (**Pulse light**,
**Spectral blue**, **White silhouette**) with its strength. It works on the game's pictures and on yours. **Reset material** takes it away.

**Optional pixel shader** is for those who like formulas: you type the colour of each pixel from **r**, **g**, **b** and **time**. The editor says when it cannot read what you typed.

## How it looks

Open the tab **Look**.

| You want | Do this |
|---|---|
| The same pictures in other colours | **Adjust palette...** (below) |
| To paint on the game's picture | Click the picture: it opens in the [Pixel Studio](#the-pixel-studio) |
| Pictures of your own from a sheet | **Import sprite sheet…** ([below](#import-a-sprite-sheet)) |
| Pictures of your own, drawn here | **Make its own look**, then **Paint it in the Pixel Studio** |

> **Note:** A picture of the game painted over changes for every sprite that shows the same tiles. A look of its own does not touch the others.

**Adjust palette...** has two ways. **Adjust colours** moves all colours with four sliders: hue, saturation, contrast, brightness. **Fuzzy replace** swaps one
colour, and those like it, for another: click a colour, choose the new one. You see before and after. **Apply** keeps it, **Reset** starts again. Pictures
you brought in yourself keep their own colours.

### Import a sprite sheet

A *sprite sheet* is one PNG picture that holds many pictures of a character. You choose the pictures in the editor; the sheet does not have to be cut first.

1. On the tab **Look**, press **Import sprite sheet…** and choose the PNG.
2. Set **Frame width** and **Frame height** to the size of one picture. When there is a border or a space between the pictures, set the offsets and the gaps.
   When the pictures have different sizes, choose **Draw frame rectangles** under **Selection** and drag around each one.
3. Click the pictures in the order they play. A drag takes several. A right click takes one out. **Animation preview** plays them.
4. Give the animation a name (**Walk**, **Attack**...) and a speed.
5. Under **When the enemy shows it**, choose:
   - **Use for every pose**: always;
   - **Use for selected poses**: only when the game shows the pictures you click below, such as the steps to the left;
   - **Add animation only**: not yet. You give it a place later, or an event plays it.
6. For a second animation, press **Add animation**, choose other pictures and another name.
7. Press **Apply animations**. It is one step to undo.

- The colours of your picture stay as they are, and can be more than 15. A pixel is either seen or not: half-transparent pixels become one or the other.
- One picture is 128 × 128 at most, an animation has 256 pictures at most, and a sheet is at most 8192 pixels a side and 16 million pixels in all.
- The editor does not guess which picture is which. Walk in all four directions in a test, and see that each one is right.
- When the character jumps about while it walks, its pictures do not stand at the same place in their frames. Draw them with the feet at the same
  height, or change **Sprite's place in it** on the tab **Look**.

### Its own look, picture by picture

On the tab **Look** of a character with its own look:

| Part | What it does |
|---|---|
| **Picture size**, **Sprite's place in it** | The size of all its pictures, and where the game's sprite stands inside them |
| **Its pictures** | **New**, **Copy**, **Delete**; **Import pictures...** takes a PNG of pictures side by side; **Save as picture...** writes them all out |
| **Animations** | Each has a name and its steps: a picture and its time, in 60ths of a second. **Add the picture chosen** puts one at the end |
| **Shown when the game shows** | For each picture of the game: which of your animations is seen in its place. **Any other picture** is for the rest |
| **Back to the game's look** | Takes the own look away |

### The Pixel Studio

The editor's own program to paint pixels. It opens with a click on a picture, or with **Paint it**.

| Tool | Key |
|---|---|
| Pencil (right button: takes a colour) | B |
| Eraser | E |
| Fill | G |
| Pick a colour | I |
| Undo / redo | Ctrl+Z / Ctrl+Y |

The pictures are in the row below; **+ new** adds one, a right click copies or deletes. The character plays at the top right while you paint. **the picture before, faint** shows the last
step under the one you draw, **draw mirrored** paints both halves at once. An own look takes any colour; a picture of the game takes the colours it has.
**Import a picture (PNG)...** and **Save as picture...** let you paint in another program.

## How it moves

On the tab **Attacks**, **How it moves** gives an enemy another way to walk. Its pictures and the attacks of the game stay.

| Choice | What it does |
|---|---|
| **As the game made it** | Its own steps |
| **Runs straight at Link** | The quickest way to him |
| **Comes from his side** | Goes round to his side or his back |
| **Circles around him** | Stays at a distance and goes around him |
| **Keeps its distance** | Steps back when he is near, comes when he is far |
| **Keeps its distance, in line with him** | The same, and lines up with him: for those that shoot only up, down, left and right |
| **Runs away** | Until it is far enough |
| **Hides behind something** | Looks for a place near it where Link cannot see it |
| **Stands still** | It can still attack |
| **Stands and looks around** | It can still attack |
| **Wanders about its place** | Not farther from where it began than you say |
| **Finds a way around walls to him** | Around walls, pits and water |

**Speed**, **Distance** and **Sees Link** set the rest. Link walks 5.6 tiles in a second.

When an enemy with attacks of your own stands still, its plan holds it in place. Press **Let it walk while it attacks**.

## Attacks of your own

An enemy or a boss can have an *attack plan*: attacks it does one after the other, again and again. Open its card, tab **Attacks**, and press **Give it attacks…**.

The **attack planner** opens:

| Part | What it is for |
|---|---|
| Cards at the left | **Attacks**: ready-made ones, each shown as it looks; a click puts one into the plan. **Plans**: whole fights; a click takes the place of yours, the plus puts it behind. **Mine**: what you kept with the star, and the plans of the other enemies of the project |
| The picture | The enemy, Link and the attack. Pull the points to set how far it reaches, its direction, how wide it is and where its shots start. Pull Link, or let him walk, run or dodge by himself |
| The numbers at the right | **This attack** and **The whole plan**, in tiles, seconds and hearts. You can type `0.5 s`, `3 tiles`, `1½` or `20 frames`. What is seldom needed is under **More** |
| **What comes when** | The timeline. Each block is an attack: striped its warning, bright when it hurts, pale the rest after it |

**Your first plan:** open **Plans**, click **Sword combo**, and press the play button. Then click a block in the timeline and change one thing at a time: **Warning** to give Link more
time, **Rest after** to let him strike back. Press **Try it in the game**.

The ready-made attacks:

| Group | Cards |
|---|---|
| **Strikes** | **Sword slash**, **Thrust**, **Lunge**, **Ground slam**, **Bite**, **Claws** |
| **Shots** | **Single shots**, **Fan of fire**, **Two fans**; all around: **Ring**, **Ring with a gap**, **Spiral**, **Cross**; **Circling shield**; those that turn or come back: **Homing flame**, **Late homing**, **Boomerang**, **Zigzag**; **Game's fireball**, which a good shield stops |
| **Moves** | **Rush at Link**, **Go to his side**, **Circle him**, **Back off**, **Sidestep**, **Fake step**, **Dash ahead** |
| **Pause** | **Rest**: the time for Link to strike |

The ready-made plans: **Spiral of shots**, **Fan and ring**, **Sword combo**, **Boss mix**, **Guard with a shield**, **Beast**, **Sorcerer**, **Duelist**, **Archer**, **Mage**, **Hit and run**.

**In the timeline** pull a block to change the order, with Ctrl to copy it, and pull its white edges to change how long its parts are. Space plays. The arrows choose a block,
Ctrl+arrows move it, Shift+arrows make it longer, Ctrl+D doubles it, O switches it off, Delete removes it. Ctrl+Z takes back any step.

**Another fight as it gets hurt.** **Add a stage** cuts the bar **Enemy's health** in two, for example at 50 %. Each stage has its own row of attacks. Pull the mark between
two stages to move it, pull a block into another row to give it to that stage. An attack that has begun goes to its end.

**Does it work?** The planner tries every attack and tells under the picture what is wrong: no time to react, no way to dodge, never reaches Link, a stage that never
begins. Most have a button that puts it right. The corner of the picture counts a minute of the fight: how often Link is hit and how long three hearts last, in green, blue or
red mail. **Where it hurts** colors the ground that is not safe.

**Try it in the game** starts the game with this enemy alone before Link. Beaten, it comes back; when Link is beaten, he gets his hearts back. A boss is fought in its own room.

- **The enemy stops its own moves**, under **The whole plan**: off, it walks and fights as always and the plan comes on top. On, only the plan moves it. A lunge needs it on.
- **Reaches Link from the air**: for an enemy that flies. Without it, its attacks pass over Link while it is up.
- **Nothing hurts the enemy meanwhile** and **A better mail helps Link** are under **More**.
- The planner shows no walls. Triforge's shots fly over them, the game's own shots stop at them.
- An enemy has 512 shots in the air at most, a map 2,048. The game's own shots are fewer: all of them share 16 places.

### One plan for many enemies

A *shared plan* is changed once and changes for all who have it.

1. On the tab **Attacks**, unfold **Shared plans** and press **New shared plan…**. This enemy has it now.
2. Open another enemy. Under **Where its attacks come from** choose **A shared plan of this project**, then which one.
3. **Change the shared plan…** changes it for all. **Change them for this one only…** makes a copy for this enemy.

A shared plan that an enemy or an event still has cannot be deleted.

**Where its attacks come from** has more choices: **No plan: it attacks only as the game made it**, and **A plan of its own**. A copy of an enemy has the attacks of the one it was made from, until
you give it others.

## One enemy at one place

An event can hold an enemy that fights in another way than everywhere else, or not at all.

1. In the tab **Events**, press **+ New event** and choose **Enemy encounter**, then click the map.
2. Its window opens. Press **How it fights here…**.
3. Choose **Which one**: an enemy of the game or one of yours.
4. Choose where its attacks come from, and how it moves, as above. **A plan for this place alone** belongs to this event only.

- For one that does nothing to Link, turn off **It lives and fights, as an enemy of the game**.
- Each page of the event has its own settings. An enemy can be peaceful on page 1 and fight on page 2, once a switch is on.

### Change a fight while it goes on

Commands of an event can change an enemy in the middle of the fight: see [Enemy actions](GD-Editor-Events#enemy-actions).
Some things to do with them and a **Conditional branch** on **An enemy's health at most**:

- a boss speaks when half its health is gone, then begins another plan;
- it calls two helpers with **Spawn an enemy or variant**;
- it turns red, then explodes when beaten.

## When something looks wrong

| What you see | Look at |
|---|---|
| It never attacks | Is the plan chosen under **Where its attacks come from**? Does the planner say something under the picture? |
| It stands still | The plan holds it: **Let it walk while it attacks**. A lunge has to go out of the plan first |
| Its size or colours are not yours | Is it your copy that stands on the map, or the game's enemy? Put yours again from **Events › Enemies** |
| Other enemies changed too | You painted the game's own picture, or changed the game's enemy and not a copy |
| Your new animation is never seen | It was added with **Add animation only**: choose it under **Shown when the game shows** |
| Nothing changed in the game | Close the game and press **F9** again: a running test keeps what it began with |

A mod can make enemies with a mind of their own, in code: see [New enemies and bosses](New-Enemies-and-Bosses).
