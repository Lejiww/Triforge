"""Generates src/Triforge.Api/Ids/SpriteIds.g.cs and AncillaIds.g.cs: the game's sprite types (0x00-0xF2) and ancilla
types (0x01-0x43: what Link's items and the scenes put in the world) by name and kind, for the modding API. The tables
below are the source: one line per type, "id kind Name" (sprite kinds: Enemy Boss Npc Pickup Prop Hazard Projectile
Effect; ancilla kinds: Weapon Spell Prop Effect). Run from the repo root: python tools/scripts/gen_api_ids.py"""
import os

TABLE = """
00 Enemy Raven
01 Enemy Vulture
02 Enemy StalfosHead
03 Effect Unused03
04 Prop PullSwitch
05 Prop PullSwitchUnused05
06 Prop PullSwitchTrap
07 Prop PullSwitchUnused07
08 Enemy Octorok
09 Boss Moldorm
0A Enemy OctorokFourWay
0B Npc Cucco
0C Projectile OctorokRock
0D Enemy Buzzblob
0E Enemy Snapdragon
0F Enemy Octoballoon
10 Enemy OctoballoonBaby
11 Enemy Hinox
12 Enemy Moblin
13 Enemy MiniHelmasaur
14 Prop ThievesTownGrate
15 Hazard AntiFairy
16 Npc Elder
17 Enemy BushHoarder
18 Enemy MiniMoldorm
19 Enemy Poe
1A Npc Smithy
1B Projectile Arrow
1C Prop MovingStatue
1D Prop FluteQuest
1E Prop CrystalSwitch
1F Npc SickKid
20 Enemy Sluggula
21 Prop WaterSwitch
22 Enemy Ropa
23 Enemy RedBari
24 Enemy BlueBari
25 Npc TalkingTree
26 Enemy HardhatBeetle
27 Enemy Deadrock
28 Npc DarkWorldStoryteller
29 Npc KakarikoAdult
2A Npc SweepingLady
2B Npc Hobo
2C Npc Lumberjacks
2D Prop TelepathicTile
2E Npc FluteKid
2F Npc MazeGameLady
30 Npc MazeGameGuy
31 Npc FortuneTeller
32 Npc QuarrelingBrothers
33 Prop RupeePull
34 Npc YoungSnitchLady
35 Npc Innkeeper
36 Npc Witch
37 Prop Waterfall
38 Prop EyeStatue
39 Npc Locksmith
3A Npc MagicBat
3B Pickup DashItem
3C Npc TroughBoy
3D Npc OldSnitchLady
3E Enemy RockHoarder
3F Npc TutorialGuard
40 Prop AgahnimBarrier
41 Enemy BlueSwordSoldier
42 Enemy GreenSwordSoldier
43 Enemy RedSpearSoldier
44 Enemy AssaultSoldier
45 Enemy GreenSpearSoldier
46 Enemy BlueArcher
47 Enemy GreenBushArcher
48 Enemy RedJavelinSoldier
49 Enemy RedBushJavelinSoldier
4A Enemy BombSoldier
4B Enemy GreenKnifeSoldier
4C Enemy Geldman
4D Enemy Toppo
4E Enemy Popo
4F Enemy Popo2
50 Projectile Cannonball
51 Enemy ArmosStatue
52 Npc KingZora
53 Boss ArmosKnight
54 Boss Lanmolas
55 Enemy FireballZora
56 Enemy WalkingZora
57 Prop DesertStatue
58 Enemy Crab
59 Npc LostWoodsBird
5A Npc LostWoodsSquirrel
5B Hazard SparkClockwise
5C Hazard SparkCounterClockwise
5D Hazard RollerDownFirst
5E Hazard RollerUpFirst
5F Hazard RollerRightFirst
60 Hazard RollerLeftFirst
61 Hazard Beamos
62 Prop MasterSword
63 Hazard DebirandoPit
64 Enemy Debirando
65 Npc ArcheryGameGuy
66 Hazard WallCannonLeft
67 Hazard WallCannonRight
68 Hazard WallCannonTop
69 Hazard WallCannonBottom
6A Enemy BallAndChainTrooper
6B Enemy CannonTrooper
6C Prop MirrorPortal
6D Enemy Rat
6E Enemy Rope
6F Enemy Keese
70 Projectile HelmasaurFireball
71 Enemy Leever
72 Prop FairyPond
73 Npc UncleAndPriest
74 Npc RunningMan
75 Npc BottleVendor
76 Npc Zelda
77 Hazard AntiFairy2
78 Npc ElderWife
79 Enemy Bee
7A Boss Agahnim
7B Projectile AgahnimBalls
7C Enemy GreenStalfos
7D Hazard BigSpike
7E Hazard FireBarClockwise
7F Hazard FireBarCounterClockwise
80 Enemy Firesnake
81 Enemy Hover
82 Hazard AntiFairyCircle
83 Enemy GreenEyegore
84 Enemy RedEyegore
85 Enemy YellowStalfos
86 Enemy Kodongo
87 Projectile KodongoFire
88 Boss Mothula
89 Projectile MothulaBeam
8A Hazard SpikeBlock
8B Enemy Gibdo
8C Boss Arrghus
8D Boss Arrghi
8E Enemy Terrorpin
8F Enemy Blob
90 Enemy Wallmaster
91 Enemy StalfosKnight
92 Boss HelmasaurKing
93 Hazard Bumper
94 Enemy Pirogusu
95 Hazard LaserEyeLeft
96 Hazard LaserEyeRight
97 Hazard LaserEyeTop
98 Hazard LaserEyeBottom
99 Enemy Pengator
9A Enemy Kyameron
9B Enemy Wizzrobe
9C Enemy Zoro
9D Enemy Babasu
9E Npc HauntedGroveOstrich
9F Npc HauntedGroveRabbit
A0 Npc HauntedGroveBird
A1 Enemy Freezor
A2 Boss Kholdstare
A3 Boss KholdstareShell
A4 Projectile FallingIce
A5 Enemy BlueZazak
A6 Enemy RedZazak
A7 Enemy Stalfos
A8 Enemy GreenZirro
A9 Enemy BlueZirro
AA Enemy Pikit
AB Npc CrystalMaiden
AC Pickup Apple
AD Npc LostOldMan
AE Prop PipeDown
AF Prop PipeUp
B0 Prop PipeRight
B1 Prop PipeLeft
B2 Npc GoodBee
B3 Prop PedestalPlaque
B4 Npc PurpleChest
B5 Npc BombShopGuy
B6 Npc Kiki
B7 Npc BlindMaiden
B8 Npc DialogueTester
B9 Npc BullyAndPinkBall
BA Prop Whirlpool
BB Npc Shopkeeper
BC Npc Drunkard
BD Boss Vitreous
BE Boss VitreousEye
BF Projectile VitreousLightning
C0 Npc Catfish
C1 Effect CutsceneAgahnim
C2 Hazard Boulder
C3 Enemy Gibo
C4 Enemy Thief
C5 Hazard Medusa
C6 Hazard FourWayShooter
C7 Enemy Pokey
C8 Npc BigFairy
C9 Enemy Tektite
CA Enemy ChainChomp
CB Boss TrinexxRockHead
CC Boss TrinexxFireHead
CD Boss TrinexxIceHead
CE Boss Blind
CF Enemy Swamola
D0 Enemy Lynel
D1 Projectile BunnyBeam
D2 Npc FloppingFish
D3 Enemy Stal
D4 Hazard Landmine
D5 Npc DiggingGameGuy
D6 Boss Ganon
D7 Boss GanonInvincible
D8 Pickup Heart
D9 Pickup GreenRupee
DA Pickup BlueRupee
DB Pickup RedRupee
DC Pickup Bomb1
DD Pickup Bombs4
DE Pickup Bombs8
DF Pickup SmallMagic
E0 Pickup FullMagic
E1 Pickup Arrows5
E2 Pickup Arrows10
E3 Pickup Fairy
E4 Pickup SmallKey
E5 Pickup BigKey
E6 Pickup FighterShield
E7 Pickup Mushroom
E8 Prop FakeMasterSword
E9 Npc PotionShop
EA Pickup HeartContainer
EB Pickup HeartPiece
EC Projectile ThrownItem
ED Prop SomariaPlatform
EE Prop MovableMantle
EF Prop SomariaPlatform2
F0 Prop SomariaPlatform3
F1 Prop SomariaPlatform4
F2 Prop MedallionTablet
"""

ANCILLAS = """
01 Weapon SomariaBullet
02 Weapon FireRodShot
03 Effect Unused03
04 Effect BeamHit
05 Weapon Boomerang
06 Effect WallHit
07 Weapon Bomb
08 Effect DoorDebris
09 Weapon Arrow
0A Effect ArrowInTheWall
0B Weapon IceRodShot
0C Weapon SwordBeam
0D Effect SpinAttackFullChargeSpark
0E Effect BlastWallExplosion0E
0F Effect BlastWallExplosion0F
10 Effect BlastWallExplosion10
11 Effect IceRodWallHit
12 Effect BlastWallExplosion12
13 Effect IceRodSparkle
14 Effect Unused14
15 Effect JumpSplash
16 Effect HitStars
17 Effect ShovelDirt
18 Spell Ether
19 Spell Bombos
1A Weapon MagicPowder
1B Effect SwordWallHit
1C Spell Quake
1D Effect ScreenShake
1E Effect DashDust
1F Weapon Hookshot
20 Prop Blanket
21 Effect Snore
22 Effect ItemReceipt
23 Effect LinkPoof
24 Prop Gravestone
25 Effect Unused25
26 Effect SwordSwingSparkle
27 Prop Duck
28 Effect WishPondItem
29 Effect MilestoneItemReceipt
2A Effect SpinAttackSparkleA
2B Effect SpinAttackSparkleB
2C Weapon SomariaBlock
2D Effect SomariaBlockFizz
2E Weapon SomariaBlockFission
2F Weapon LampFlame
30 Effect ByrnaWindupSpark
31 Weapon ByrnaSpark
32 Effect BlastWallFireball
33 Effect BlastWallExplosion
34 Effect SkullWoodsFire
35 Effect MasterSwordReceipt
36 Prop Flute
37 Effect WeathervaneExplosion
38 Prop CutsceneDuck
39 Effect SomariaPlatformPoof
3A Weapon BigBombExplosion
3B Effect SwordUpSparkle
3C Effect SpinAttackChargeSparkle
3D Effect ItemSplash
3E Effect RisingCrystal
3F Effect BushPoof
40 Effect DwarfPoof
41 Effect WaterfallSplash
42 Effect HappinessPondRupees
43 Effect GanonsTowerCutscene
"""

KINDS = ["Enemy", "Boss", "Npc", "Pickup", "Prop", "Hazard", "Projectile", "Effect"]
rows = []
for line in TABLE.strip().splitlines():
    sid, kind, name = line.split()
    assert kind in KINDS, line
    rows.append((int(sid, 16), kind, name))
assert [r[0] for r in rows] == list(range(0xF3)), "the table must list 0x00-0xF2 in order"
assert len({r[2] for r in rows}) == len(rows), "names must be unique"

def words(name):
    out = ""
    for i, c in enumerate(name):
        if c.isupper() and i and (not name[i - 1].isupper() or (i + 1 < len(name) and name[i + 1].islower())):
            out += " "
        elif c.isdigit() and i and not name[i - 1].isdigit():
            out += " "
        out += c
    return out

o = ["// Generated by tools/scripts/gen_api_ids.py: do not edit by hand.", "namespace Triforge.Api;", ""]
o.append("/// <summary>Every sprite type of the game (0x00-0xF2) by name.</summary>")
o.append("public enum SpriteId")
o.append("{")
o += [f"    {n} = 0x{i:02X}," for i, k, n in rows]
o.append("}")
o.append("")
for kind in KINDS[:-1]:
    o.append(f"/// <summary>The game's sprite types of kind {kind} (the same values as <see cref=\"SpriteId\"/>).</summary>")
    o.append(f"public enum {kind}Id")
    o.append("{")
    o += [f"    {n} = 0x{i:02X}," for i, k, n in rows if k == kind]
    o.append("}")
    o.append("")
o.append("internal static class SpriteCatalog")
o.append("{")
o.append("    /// <summary>Each type's kind and name in words, by sprite id.</summary>")
o.append("    public static readonly (ActorKind Kind, string Name)[] Types =")
o.append("    {")
o += [f"        (ActorKind.{k}, \"{words(n)}\")," for i, k, n in rows]
o.append("    };")
o.append("}")

out = os.path.join(os.path.dirname(__file__), "..", "..", "src", "Triforge.Api", "Ids", "SpriteIds.g.cs")
os.makedirs(os.path.dirname(out), exist_ok=True)
with open(out, "w", encoding="utf-8", newline="\r\n") as f:
    f.write("\n".join(o) + "\n")
print(f"{len(rows)} sprite types -> {os.path.normpath(out)}")

ANCILLA_KINDS = ["Weapon", "Spell", "Prop", "Effect"]
arows = []
for line in ANCILLAS.strip().splitlines():
    aid, kind, name = line.split()
    assert kind in ANCILLA_KINDS, line
    arows.append((int(aid, 16), kind, name))
assert [r[0] for r in arows] == list(range(1, 0x44)), "the ancilla table must list 0x01-0x43 in order"
assert len({r[2] for r in arows}) == len(arows), "names must be unique"

o = ["// Generated by tools/scripts/gen_api_ids.py: do not edit by hand.", "namespace Triforge.Api;", ""]
o.append("/// <summary>Every ancilla type of the game (0x01-0x43: what Link's items and the scenes put in the world) by name.</summary>")
o.append("public enum AncillaId")
o.append("{")
o += [f"    {n} = 0x{i:02X}," for i, k, n in arows]
o.append("}")
o.append("")
o.append("internal static class AncillaCatalog")
o.append("{")
o.append("    /// <summary>Each type's kind and name in words, by ancilla id (0: none).</summary>")
o.append("    public static readonly (ActorKind Kind, string Name)[] Types =")
o.append("    {")
o.append("        (ActorKind.Effect, \"None\"),")
o += [f"        (ActorKind.{k}, \"{words(n)}\")," for i, k, n in arows]
o.append("    };")
o.append("}")
out = os.path.join(os.path.dirname(__file__), "..", "..", "src", "Triforge.Api", "Ids", "AncillaIds.g.cs")
with open(out, "w", encoding="utf-8", newline="\r\n") as f:
    f.write("\n".join(o) + "\n")
print(f"{len(arows)} ancilla types -> {os.path.normpath(out)}")
