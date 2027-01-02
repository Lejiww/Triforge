# GD Editor: Items of Your Own

How to make an item for Link in the [GD Editor](GD-Editor): a staff that shoots fire, a rake that cuts grass and gathers what falls out, a grappling hook, a flute that calls
a friend, or only a letter to carry. You put it together from ready parts. No code.

An item of your own shows in the game's item menu, on pages after the game's items, and is used with the **Y** button as they are (on the keyboard: the key **A**, unless you changed it).

## Your first item

1. Press **F8** and open **Items**. The page has two sides: **Inventory items**, your own, and **Game item settings**, [the game's](#the-games-own-items).
2. Press **+ New inventory item**.
3. Give it a name: letters A to Z and spaces, 16 at most.
4. Press **Appearance** and give it a picture ([below](#its-picture)).
5. Under **On use**, press **+ Add behavior** and choose **Restore health or magic**. Set **Restore hearts** to 3.
6. Set **Magic cost**: what each use takes, from 0 to 128 (the whole meter).
7. Press **Try whole item**. The game starts with the item in Link's hand, as it is now, saved or not. Press **Y**. **Enter** opens the item menu.
8. Press **Place in a chest**, then click a tile of the map. Link finds it there.

**Duplicate** makes a second item from this one. **Remove item** takes it away, as long as nothing uses it. An item with no behavior is fine, too: something to collect or to show to somebody.

## What it does when used

**+ Add behavior** adds one thing that happens when Link uses it. An item can have several: they all happen with the same press. Click a line under **On use** to change it or take it away.

**One main action.** An item has one of these three at most. **Change primary action…** swaps it for another.

| Behavior | What it does |
|---|---|
| **Cast a projectile, beam, cone or grapple** | Something leaves Link's hand: [see below](#casts-and-the-grappling-hook) |
| **Use a game action** | Shoot an arrow (no bow needed), place a bomb, the fire rod's shot, the ice rod's shot, a Somaria block, a blast in front of Link |
| **Run event commands** | The same commands as in an [event](GD-Editor-Events#the-command-list): a text, a switch, a transfer... **Write commands…** starts a new list, **Choose an existing event…** takes a [common event](GD-Editor-Story#common-events) you have |

**And any of these:**

| Behavior | What it does | Settings |
|---|---|---|
| **Swing a weapon** | Link strikes | **Motion**: slash, thrust, slam, spin or lash. **Reach**, **Power**. **Second strike** and **Finisher** add a second and a third blow to the same press, **Chain point** says how soon they follow. **Use inventory artwork for the weapon** puts your picture in his hand |
| **Deflect incoming shots** | The stroke strikes the enemies' shots out of the air | It comes with a slash when the item has no stroke yet |
| **Gather pickups** | Hearts, rupees and the like around Link come to him | **Radius** |
| **Work the terrain** | Does something to what is before Link | Cut grass or bushes, break pots, small rocks, big rocks or rock piles, drive pegs, open cracked walls, shake trees and shelves, activate switches, light or put out torches |
| **Restore health or magic** | As a potion | Hearts and magic |
| **Summon an ally** | A creature comes and fights for Link | [See below](#an-ally) |
| **Play release and impact visuals** | Only to look at: a burst at Link's hand, another where it hits, and a trail behind the weapon | Element, size, time |

Taking the stroke away takes **Deflect incoming shots** with it.

### Casts and the grappling hook

Under **Starting effect**, choose one that comes near to what you want. There are twelve: **Ember fan**, **Wind grappling hook**, **Ice barrier**, **Stonebreaker beam**, **Spore cloud**,
**Lightning bolt**, **Star halo**, **Seeking wisp**, **Viper volley**, **Returning crescent**, **Spiral bloom**, **Arcane barrage**. Then change it. **Expand cast editor…** gives more room.

| Setting | What it means |
|---|---|
| Form | **Projectile** (one shot), **Bullet spread** (a fan), **Radial ring** (all around), **Beam** (at once, its whole length), **Cone** (it grows), **Grappling hook** |
| Flight path | Straight, in a wave, in zigzag, in a curve, after the enemies, or back to Link |
| Range, speed, spread, shot interval | How far, how fast, how wide, and how long between two shots |
| Damage, on-hit status | What a hit takes, and whether it burns, freezes, slows, shocks or poisons, and how long. 0 damage for a tool that hurts nobody |
| On contact | What it does to the world: cut, break, light torches, press switches, reel in pickups, go through enemies, or make a block to push |
| Artwork | An animated element, a round bullet, or your own: a PNG strip of one to eight pictures of 16 × 16 |

**Cast preview** plays it. Drag the target about to see where it hits.

**The grappling hook** pulls Link to what the game's hookshot can hold, such as a chest or a post, and brings back loose things. **Extra damage** comes on top of the hookshot's own hit.

### An ally

1. **+ Add behavior** › **Summon an ally**.
2. Choose the creature: any enemy of the game, or [one of your own](GD-Editor-Enemies). Give it a name.
3. Choose what it can do: **Close strike**, **Heavy blow**, **Spark shot**, **Frost burst** or **Heal a friend**.
4. Set its health, its power, the time between two attacks and how high it floats.
5. Under **Dismiss ally**, choose when it leaves: **Use this item again**, or **Switch to another item**.

The ally follows Link through doors. For an item that also strikes or shoots, choose **Switch to another item**: otherwise the second blow sends the ally home.

## Its picture

**Appearance** has:

| Button | What it does |
|---|---|
| **Choose sprite…** | A picture of the game's items and characters, with a search |
| **Import PNG…** | Your own. It is made to fit into 16 × 16 pixels |
| **Edit pixels…** | The [Pixel Studio](GD-Editor-Enemies#the-pixel-studio) |
| **Use default** | The picture that goes with what the item does |

**Edit palette…** changes the colours of the item for this item alone: click a pixel or a colour, then choose another.

## Give it to Link

| Way | How |
|---|---|
| A chest | **Place in a chest**, then a click on the map. It keeps your database changes and puts an event there, with a second page for the empty chest |
| A person, a quest, a shop scene | The command **Give an own item** in an [event](GD-Editor-Events#link). It also takes the item away |
| A chest in a room | **Chest** among the [Dungeon objects](GD-Editor-Rooms#chests-pots-blocks-and-torches): choose an inventory item as its content |

To ask whether Link has it, use a switch: turn it on in the same event that gives the item.

## The game's own items

**Game item settings** changes what the game already has:

- the magic each item takes: the rods, the medallions, the powder, the canes, the lamp;
- the damage of each weapon, by kind of enemy;
- **What Link carries**: the most hearts, magic, rupees, bombs and arrows;
- **Items Link gets**: each item's name, its text, and the picture Link holds up.

**Put the game's back** undoes one of them.

## Good to know

- Test the whole item each time you add a part, not only the preview: two parts can get in each other's way.
- Changes in the database count when you press **OK**, and are written when you save (**Ctrl+S**).
- What an item *is* stays in one place. Change it here, and every chest and event that gives it gives the new one.
- A mod can go further in code: see [Weapons of your own](Weapons-of-Your-Own) and [What items do, from anything](What-Items-Do).
