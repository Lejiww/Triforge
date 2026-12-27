// The HD passes' data, made on the GPU from what the PPU drew (Host/Rendering/HdPrep.cs runs them, in this order,
// for each new picture; the Water, Lights, Atmosphere and Grade passes of Screen.fx read their results):
//   Lights: FireCells (fire colored pixels summed in 4 x 4 cells, those just off the picture with them: REACH cells
//           around it) -> CellBlur x4 (two box blurs, separable)
//           -> PoolBlur x4 (wider) -> LightMap (R glow, G light level in dark rooms / the flames' light in lit
//           ones, B contact shadows, A HUD / sprite layer / outdoors what is over Link).
//   Water:  WaterMask (water tiles' pixels) -> ShoreStep x16 (the shore tiles' pixels that show water, reached from
//           the water through the colors seen often on it) -> WaterBehind (the water going on behind a sprite, the
//           HUD) -> EdgeRows, DistColumns, TintRows -> WaterInfo
//           (R mask, G shore fade, B distance from the shore), WaterTint (the water's own color around), and
//           WaterReflection (the characters mirrored under their feet).
// Every input is read texel by texel (point sampling at texel centers): the results are the CPU's of before
// (Presentation.Hd's maps), to the byte.

#if OPENGL
#define PS_SHADERMODEL ps_3_0
#define VS_SHADERMODEL vs_3_0
#else
#define PS_SHADERMODEL ps_4_0_level_9_3
#define VS_SHADERMODEL vs_4_0_level_9_3
#endif

float4x4 MatrixTransform;
float2 OutSize;   // the target being drawn, in texels

struct QuadInput { float4 Position : POSITION0; float4 Color : COLOR0; float2 Uv : TEXCOORD0; };
struct QuadOutput { float4 Position : SV_POSITION; float4 Color : COLOR0; float2 Uv : TEXCOORD0; };
QuadOutput QuadVS(QuadInput v)
{
    QuadOutput o;
    o.Position = mul(v.Position, MatrixTransform);
    o.Color = v.Color;
    o.Uv = v.Uv;
    return o;
}

// The texel drawn (integer coordinates).
float2 Here(QuadOutput i) { return floor(i.Uv * OutSize); }

// ---------------------------------------------------------------- Inputs

// The picture as the PPU drew it (PictureScale times the picture's size: the HD world map draws it 4x).
Texture2D PictureTexture;
sampler2D PictureSampler : register(s0) = sampler_state { Texture = <PictureTexture>; };
float2 PictureTexSize;
float PictureScale;
float3 Picture(float2 p) { return tex2Dlod(PictureSampler, float4((p * PictureScale + 0.5) / PictureTexSize, 0, 0)).rgb; }

// What drew each pixel (Ppu.enhInfo, the PPU's line buffers' width): R = layer (0-3 BG, 4 OBJ, 5 backdrop, 6 OBJ of the
// palettes 0-3, 7 a mod's picture, 15 nothing),
// G = priority level. CaptureColumn = the column of the picture's x 0.
Texture2D CaptureTexture;
sampler2D CaptureSampler : register(s1) = sampler_state { Texture = <CaptureTexture>; };
// The sprite layer alone (Ppu.enhObj): its color, alpha 1 where a sprite drew.
Texture2D ObjTexture;
sampler2D ObjSampler : register(s2) = sampler_state { Texture = <ObjTexture>; };
float2 CaptureTexSize;
float CaptureColumn;
float4 Capture(float2 p) { return tex2Dlod(CaptureSampler, float4((p + float2(CaptureColumn, 0) + 0.5) / CaptureTexSize, 0, 0)); }
float LayerAt(float2 p) { return floor(Capture(p).r * 255.0 + 0.5); }
float LevelAt(float2 p) { return floor(Capture(p).g * 255.0 + 0.5); }
float4 ObjAt(float2 p) { return tex2Dlod(ObjSampler, float4((p + float2(CaptureColumn, 0) + 0.5) / CaptureTexSize, 0, 0)); }

// The world's 8 x 8 tiles around the picture (HdScene.Tiles): R = water (1/255 shallow, 2/255 deep), G = a chest.
Texture2D TileTexture;
sampler2D TileSampler : register(s3) = sampler_state { Texture = <TileTexture>; };
float2 TileOrigin;    // world tile of texel 0
float2 TileTexSize;
float4 TileAt(float2 world)
{
    float2 t = floor(world / 8.0) - TileOrigin;
    if (t.x < 0 || t.y < 0 || t.x >= TileTexSize.x || t.y >= TileTexSize.y)
        return float4(0, 0, 0, 0);
    return tex2Dlod(TileSampler, float4((t + 0.5) / TileTexSize, 0, 0));
}

// Each picture row's world position (HdScene.Rows: BG2's scroll per line, as the PPU drew it): x of column 0, y.
Texture2D RowTexture;
sampler2D RowSampler : register(s4) = sampler_state { Texture = <RowTexture>; };
float RowCount;
float2 RowAt(float y) { return tex2Dlod(RowSampler, float4((y + 0.5) / RowCount, 0.5, 0, 0)).rg; }

float2 PictureSize;   // the picture in Super Nintendo pixels (256 + the side space, 224 or 240)
float2 WorldLeftTop;  // world position of the picture's top-left pixel
float Indoors;   // in a room (the water is read on the room's tiles)
float WaterOnBg1;   // in a room, the water drawn on BG1 rather than BG2 (HdScene.WaterOnBg1)
float Chests;    // Link is inside: the chests' tiles give no light

// The previous pass's results, read at a texel (point sampled).
Texture2D Work0;
sampler2D Work0Sampler : register(s5) = sampler_state { Texture = <Work0>; };
Texture2D Work1;
sampler2D Work1Sampler : register(s6) = sampler_state { Texture = <Work1>; };
float2 Work0Size, Work1Size;
float4 W0(float2 p) { return tex2Dlod(Work0Sampler, float4((p + 0.5) / Work0Size, 0, 0)); }
float4 W1(float2 p) { return tex2Dlod(Work1Sampler, float4((p + 0.5) / Work1Size, 0, 0)); }

bool Inside(float2 p, float2 size) { return p.x >= 0 && p.y >= 0 && p.x < size.x && p.y < size.y; }

// A byte value stored exactly (the CPU's maps truncated their floats to bytes).
float Byte(float v) { return floor(v * 255.0) / 255.0; }
// The integer part of a quotient of whole numbers (the GPU's division may fall a hair short of a whole result; a
// quotient that is not whole is at least 1/625 past it here).
float Quot(float a, float b) { return floor(a / b + 0.0001); }

// ---------------------------------------------------------------- Lights

#define CELL 4.0
// The cells kept past each edge of the picture: a flame's light goes that far (FiresBeyond.kReach).
#define REACH 22.0

// Fire, gold and orange: strong red, some green, almost no blue (sand and skin have more blue). Not the HUD, not a
// sprite, not a chest or a pot (their gold gives no light). A cell with such a flame counts its warm orange too (a
// lamp's glass around its fire: never alone, wood and brick have that orange without a flame).
bool FlameColor(float3 k) { return k.r >= 166 && k.g * 10 >= k.r * 3 && k.g * 100 <= k.r * 92 && k.b * 10 <= k.r * 4; }
bool WarmColor(float3 k) { return k.r >= 150 && k.g * 100 >= k.r * 45 && k.g * 100 <= k.r * 85 && k.b * 100 <= k.r * 55; }

float InWorld;   // the picture shows the world (a room or the overworld): elsewhere (title, file select, menus) no flame

// Work0: the flames past the picture's edges (FiresBeyond.Cells), which its pixels do not show.
float4 FireCellsPS(QuadOutput input) : COLOR
{
    if (InWorld < 0.5)
        return float4(0, 0, 0, 1);
    float beyond = W0(Here(input)).r;
    float2 cell = Here(input) - REACH;
    if (cell.x < 0 || cell.y < 0 || cell.x * CELL >= PictureSize.x || cell.y * CELL >= PictureSize.y)
        return float4(beyond, 0, 0, 1);
    float flame = 0, warm = 0;
    for (int dy = 0; dy < 4; dy++)
        for (int dx = 0; dx < 4; dx++)
        {
            float2 p = cell * CELL + float2(dx, dy);
            if (p.x >= PictureSize.x || p.y >= PictureSize.y || LayerAt(p) == 2 || LayerAt(p) == 4 || LayerAt(p) == 7)
                continue;   // the HUD, the sprites (an enemy flashing as it is hit, Link's hair, a soldier: not a flame), the
                            // mods' pictures (a bird's orange feet, a butterfly: not a flame either)
            float3 c = Picture(p);
            // (in whole bytes: the same decision as on any GPU or CPU, ties included)
            float3 k = floor(c * 255.0 + 0.5);
            bool f = FlameColor(k);
            if (!f && !WarmColor(k))
                continue;
            if (Chests > 0.5 && TileAt(WorldLeftTop + p - float2(0, 1)).g > 0.5)
                continue;
            if (f)
                flame += c.r * 0.6 + c.g * 0.4;
            else
                warm += (c.r * 0.6 + c.g * 0.4) * 0.35;
        }
    float sum = flame > 0 ? flame + warm : 0;
    return float4(min(sum / (CELL * CELL) * 3.0 + beyond, 1.0), 0, 0, 1);
}

// The flames' cells of this frame (Work0) with those kept from the frames before (Work1, the view's move CellShift
// cells ago): SmoothRate of the new.
float2 CellShift;
float SmoothRate;
float4 CellSmoothPS(QuadOutput input) : COLOR
{
    float2 c = Here(input);
    float now = W0(c).r;
    float2 q = c + CellShift;
    float before = Inside(q, Work1Size) ? W1(q).r : now;
    return float4(lerp(before, now, SmoothRate), 0, 0, 1);
}

// Box blur of the cells (radius 3) along BlurDir, averaged over the cells inside.
float2 BlurDir;
float4 CellBlurPS(QuadOutput input) : COLOR
{
    float2 p = Here(input);
    float sum = 0, n = 0;
    for (int d = -3; d <= 3; d++)
    {
        float2 q = p + BlurDir * d;
        if (!Inside(q, Work0Size))
            continue;
        sum += W0(q).r;
        n += 1;
    }
    return float4(sum / n, 0, 0, 1);
}

float TorchGain;   // how much a flame's blurred cells light around it (HdPrep.cs)

// The lamp's light (the game's lantern): a cone from Link toward where he faces, R long (0: no lamp, no light),
// and a little light at his feet. 0-1.
float LampCone(float2 d, float2 face, float R)
{
    if (R <= 0.0)
        return 0.0;
    float dist = length(d);
    float fall = 1.0 - smoothstep(R * 0.35, R, dist);
    float ang = dist < 1.0 ? 1.0 : smoothstep(0.45, 0.80, dot(d, face) / dist);   // some 35-60 degrees wide
    float feet = 1.0 - smoothstep(4.0, 14.0, dist);
    return saturate(max(fall * ang, feet * 0.6));
}


// Light in dark rooms: ambient (higher with each lit torch) + the lantern around Link (LightPos), stretched where
// he faces (LightFace), with a slight flicker. Contact shadows: soft ovals under the characters that have no shadow of
// their own (Shadows: x, y of the oval's middle, the character's level, 1; ShadowCount of them, the rest 0: an
// entry is used only with its w at 1, whatever the compiler makes of the loop's bound), on what is not a sprite and not
// drawn over the character.
float DarkRoom;
float2 LightPos, LightFace;
float4 LightParams;   // r1, r2, i1, ambient
float Flicker;
// The mods' lights in a dark room (Api's Lights): x, y of the middle, the radius, the strength; the rest unused (radius 0).
#define MAX_ROOM_LIGHTS 8
float4 RoomLights[MAX_ROOM_LIGHTS];
// The house's windows by day (HdScene.Windows): x, y where the light comes in, its way (dx, dy); WindowCount of them,
// the rest unused (w 0). SunLight: the sun's light, 0 night .. 1 day.
#define MAX_WINDOWS 12
float4 Windows[MAX_WINDOWS];
float WindowCount;
float SunLight;
// The house's stormy night (HdScene.StormNight): Storm 1, StormTime in seconds, StormFlash the lightning (0-1). By
// each window, on the floor, the moon's cold light with the shadow of its trellis, moving with the water that runs down
// the panes; a strike comes in the same way.
float Storm, StormTime, StormFlash;
float4 Glass[MAX_WINDOWS];   // x: the color of each window's glass, by its place in CGRAM (HdScene.Glass)

// The light that comes through the water running down a pane, at p on the floor: a net of bright threads that moves and
// closes up again, as at the bottom of a pool (0 to 1, about 0.4 in all).
float ThroughWater(float2 p, float t)
{
    float2 q = p * 0.115;
    q += float2(sin(q.y * 1.7 + t * 0.61), cos(q.x * 1.5 - t * 0.53)) * 0.55;
    q += float2(sin(q.y * 2.9 - t * 0.83 + 1.7), cos(q.x * 2.6 + t * 0.71 + 0.6)) * 0.34;
    float a = 1.0 - abs(sin(q.x * 2.3 + q.y * 0.9 + t * 0.35)), b = 1.0 - abs(sin(q.y * 2.5 - q.x * 1.1 - t * 0.29));
    return saturate(pow(max(a, b), 3.0) * 0.8 + a * b * 0.5);
}

// The daylight at p from the windows: a shaft from each, widening and fading into the room, and a soft glow at the
// window itself.
float Daylight(float2 p)
{
    float sum = 0;
    float water = Storm > 0.5 ? ThroughWater(p + WorldLeftTop, StormTime) : 0;
    for (int i = 0; i < MAX_WINDOWS; i++)
    {
        float4 w = Windows[i];
        // (an unused entry has no way: skipped; not the loop's bound, whatever the compiler makes of it)
        if (dot(w.zw, w.zw) > 0.5)
        {
            float2 v = p - w.xy;
            float along = dot(v, w.zw);
            float side = v.x * w.w - v.y * w.z;
            float in0 = max(along, 0);
            float halfW = 10.0 + in0 * 0.30;
            float shaft = along > -6 ? saturate(1.0 - abs(side) / halfW) : 0;
            shaft = smoothstep(0.0, 0.6, shaft) * exp(-in0 / (Storm > 0.5 ? lerp(52.0, 80.0, StormFlash) : 70.0));
            float glow = exp(-dot(v, v) / (2.0 * 15.0 * 15.0));
            if (Storm > 0.5)
            {
                // the window's trellis on the floor, faint in the moonlight, sharp in a strike: two ways of slanted bars, wider
                // as the light goes
                float bar = 7.0 * (1.0 + in0 * 0.030);
                float a = abs(frac((side + in0) / bar) - 0.5) * 2.0, b = abs(frac((side - in0) / bar) - 0.5) * 2.0;
                float open = smoothstep(0.05, 0.45, min(a, b));
                shaft *= lerp(1.0, 0.35 + 0.65 * open, 0.6 + 0.4 * StormFlash);
                // and the water on the glass: its bright threads across the light, sharper in a strike, melting far from it
                shaft *= lerp(1.0, 0.62 + (0.85 + 0.35 * StormFlash) * water, exp(-in0 / 75.0));
            }
            sum += shaft * 1.25 + glow * 0.6;
        }
    }
    return min(sum, 1.3) * SunLight;
}

// The panes of the windows in the stormy night: 0 off them; on one (behind where its light comes in: 7 to 16 pixels, 14
// each way), 1 to 4: the way to the room, left to right, right to left, down, up; 5 to 8 on their wood (where the picture has
// not the glass's color). The water on them is drawn at the screen's own size (Screen.fx's PaneLight).
float Pane(float2 p)
{
    float pane = 0;
    float color = floor(Capture(p).b * 255.0 + 0.5);
    for (int i = 0; i < MAX_WINDOWS; i++)
    {
        float4 w = Windows[i];
        float2 v = p + 0.5 - w.xy;
        float behind = -dot(v, w.zw), side = v.x * w.w - v.y * w.z;
        float on = dot(w.zw, w.zw) > 0.5 && behind > 7.0 && behind < 16.0 && abs(side) < 14.0 && Glass[i].x >= 0.0 ? 1.0 : 0.0;
        float wood = abs(color - Glass[i].x) < 0.5 ? 0.0 : 4.0;
        pane = max(pane, on * (wood + (w.z > 0.5 ? 1.0 : w.z < -0.5 ? 2.0 : w.w > 0.5 ? 3.0 : 4.0)));
    }
    return pane;
}

#define MAX_SHADOWS 16
float4 Shadows[MAX_SHADOWS];
float ShadowCount;

float Falloff(float d2) { return d2 >= 1 ? 0 : (1 - d2) * (1 - d2); }

float CellAt(float2 c) { return W0(c).r; }

float4 LightMapPS(QuadOutput input) : COLOR
{
    float2 p = Here(input);
    // the blurred cells, bilinear between the four around the pixel's center
    float2 cs = Work0Size;
    float2 cc = (p + 0.5) / CELL - 0.5 + REACH;
    float2 c0 = clamp(floor(cc), float2(0, 0), cs - 1);
    float2 c1 = min(c0 + 1, cs - 1);
    float2 t = clamp(cc - c0, 0, 1);
    float top = lerp(CellAt(c0), CellAt(float2(c1.x, c0.y)), t.x);
    float bottom = lerp(CellAt(float2(c0.x, c1.y)), CellAt(c1), t.x);
    float glow = lerp(top, bottom, t.y);
    // the flames' light around them (Work1: the glow blurred far wider), as bright as a flame's own cells
    float ptop = lerp(W1(c0).r, W1(float2(c1.x, c0.y)).r, t.x);
    float pbottom = lerp(W1(float2(c0.x, c1.y)).r, W1(c1).r, t.x);
    float pool = saturate(lerp(ptop, pbottom, t.y) * TorchGain) * Flicker;

    float light = saturate(pool);   // a lit room: the flames' light (a dark one: its light level, below)
    if (DarkRoom > 0.5)
    {
        float2 d = p - LightPos;
        // Link's light: his lamp's cone only (none without the lamp: LightParams.y 0)
        float lamp = LampCone(p - LightPos, LightFace, LightParams.y) * LightParams.z;
        // (up to 1.5 by a flame: its light warmer and brighter than the room's; G holds light / 1.5)
        float lit = 0;
        for (int k = 0; k < MAX_ROOM_LIGHTS; k++)
        {
            float4 l = RoomLights[k];
            if (l.z > 0.0)
                lit = max(lit, l.w * (1.0 - smoothstep(l.z * 0.30, l.z, length((p + 0.5 - l.xy) * float2(1.0, 1.15)))));
        }
        light = min(LightParams.w + max(lamp * Flicker, lit) + glow * 1.6, 1.0) + pool * 0.7 + Daylight(p) * 0.8;
        light = min(light, 1.5) / 1.5;
    }

    float layer = LayerAt(p);
    float shadow = 0;
    if (ShadowCount > 0 && ObjAt(p).a == 0)
    {
        float level = LevelAt(p);
        for (int i = 0; i < MAX_SHADOWS; i++)
        {
            if (i >= ShadowCount)
                break;
            float4 s = Shadows[i];
            if (s.w < 0.5 || level > s.z)
                continue;
            float2 d = (p + 0.5 - s.xy) / float2(9.0, 3.5);
            shadow = max(shadow, Falloff(dot(d, d)) * 0.55);
        }
    }
    float hud = layer == 2 ? 1.0 : layer == 4 ? 100.0 / 255.0 : 0.0;
    if (Indoors < 0.5 && layer == 1 && LevelAt(p) > 10)   // outdoors, what is drawn over Link (BG2's high priority: a roof,
        hud = 10.0 / 255.0;                               // a tree's top): his lamp is under it (Screen.fx's OverLink)
    if (Storm > 0.5 && hud == 0.0 && ObjAt(p).a == 0)
    {
        // a pane of the stormy night's windows: which way it goes down, in A (12, 20, 28, 36 / 255; its wood 44 to 68)
        float pane = Pane(p);
        if (pane > 0.5)
            hud = (4.0 + 8.0 * pane) / 255.0;
    }
    return float4(Byte(glow), Byte(light), Byte(shadow), hud);
}

// ---------------------------------------------------------------- Water

float2 DrawnColumns;   // the columns the PPU drew (past the room's or area's edge the side space stays black)

bool WaterLayer(float2 p)
{
    float layer = LayerAt(p);
    // the layer the water is drawn on (BG2, or BG1 in some rooms): the other's pixels over the water's tiles - a pool's
    // rim, a wall drawn over it - are not water
    return layer == 5 || (WaterOnBg1 > 0.5 ? layer == 0 : layer == 1);
}

bool CommonColor(float2 p);

// The water tiles' pixels: R = 1 deep, 150/255 shallow, 0 not water; G = 0 (the shore steps' distance). In a room, a
// tile at the water's edge holds the pool's rim too: only its pixels of a water color are water (the rim stays the
// game's).
float4 WaterMaskPS(QuadOutput input) : COLOR
{
    float2 p = Here(input);
    if (p.x < DrawnColumns.x || p.x >= DrawnColumns.y || !WaterLayer(p))
        return float4(0, 0, 0, 1);
    float2 row = RowAt(p.y);
    float2 w = float2(row.x + p.x, row.y);
    float water = floor(TileAt(w).r * 255.0 + 0.5);
    if (water != 0 && Indoors > 0.5)
    {
        bool edge = TileAt(w - float2(8, 0)).r == 0 || TileAt(w + float2(8, 0)).r == 0
                 || TileAt(w - float2(0, 8)).r == 0 || TileAt(w + float2(0, 8)).r == 0;
        if (edge && !CommonColor(p))
            water = 0;
    }
    return float4(water == 2 ? 1.0 : water == 1 ? 150.0 / 255.0 : 0.0, 0, 0, 1);
}

// One step of the shore tiles' walk: a pixel not yet water, on the background, of a color seen often on the water
// (WaterColors, WaterColorCount of them, RGB 0-255 and 1; the rest 0, never matched), next to a pixel reached at the step before, takes its mask.
// G counts the steps (1/255 each): the walk goes 16 pixels at most.
#define MAX_WATER_COLORS 32
float4 WaterColors[MAX_WATER_COLORS];
float WaterColorCount;
float Step;   // this step's number, 1 .. 16

bool CommonColor(float2 p)
{
    float3 c = floor(Picture(p) * 255.0 + 0.5);
    for (int i = 0; i < MAX_WATER_COLORS; i++)
    {
        if (i >= WaterColorCount)
            break;
        if (WaterColors[i].a > 0.5 && all(c == WaterColors[i].rgb))
            return true;
    }
    return false;
}

// The water past the picture's edges (HdScene.ShoreBeyond): how far the shore is from the first row (R, by column), the
// last one (G), the first column (B, by row) and the last one (A). The picture's edges are not a shore, and the shore
// just past them lights the water as when it is in sight: seen in the picture only, it came and went with the waves of
// its last row, and the water below with it.
Texture2D ShoreTexture;
sampler2D ShoreSampler : register(s2) = sampler_state { Texture = <ShoreTexture>; };   // (ObjTexture's place: no water pass reads the sprites)
float ShorePlaces;
float4 ShoreAt(float place) { return tex2Dlod(ShoreSampler, float4((place + 0.5) / ShorePlaces, 0.25, 0, 0)); }
// Its second row: how far straight out the water's tiles begin, where the water goes on to them (0: it does not; 64 more:
// shallow). The shore's water whose tiles are just past the edge is water still.
float4 TilesAt(float place) { return tex2Dlod(ShoreSampler, float4((place + 0.5) / ShorePlaces, 0.75, 0, 0)); }

float4 ShoreStepPS(QuadOutput input) : COLOR
{
    float2 p = Here(input);
    float4 here = W0(p);
    if (here.r > 0 || p.x < DrawnColumns.x || p.x >= DrawnColumns.y)
        return here;
    float best = 0;
    float before = (Step - 1) / 255.0;
    float2 n[4] = { float2(1, 0), float2(-1, 0), float2(0, 1), float2(0, -1) };
    for (int k = 0; k < 4; k++)
    {
        float2 q = p - n[k];
        if (!Inside(q, PictureSize))
        {
            float tiles = q.y < 0 ? TilesAt(q.x).r : q.y >= PictureSize.y ? TilesAt(q.x).g : q.x < 0 ? TilesAt(q.y).b : TilesAt(q.y).a;
            float depth = tiles > 64 ? 150.0 / 255.0 : 1.0;
            if (abs((tiles > 64 ? tiles - 64 : tiles) - Step) < 0.5)
                best = max(best, depth);
            continue;
        }
        float4 o = W0(q);
        if (o.r > 0 && abs(o.g - before) < 0.5 / 255.0)
            best = max(best, o.r);
    }
    if (best == 0 || !WaterLayer(p) || !CommonColor(p))
        return here;
    return float4(best, Step / 255.0, 0, 1);
}

// What passes in front of the water (a sprite, a mod's picture, the HUD, a text) is not a shore: with its pixels taken for
// one, the foam and the light water of the edge drew a halo around every leaf and every heart. R = the mask (the water
// seen), G = the water, seen or behind such a pixel: that of its tile, else (a shore tile: it may hide its water or its
// ground) that of the closest pixel of the background, so the shore's line goes on behind it. Work0 = the mask.
// Nor is a wave's crest drawn on the shore's tiles, a few pixels of its own color with water on every side: it moves, and
// the light water with it.
#define BEHIND 32
#define CREST 3
bool WaterTowards(float2 p, float2 way)
{
    for (int d = 1; d <= CREST; d++)
    {
        float2 q = p + way * d;
        if (Inside(q, PictureSize))
        {
            if (W0(q).r > 0)
                return true;
        }
        else if (way.x == 0 ? (q.y < 0 ? ShoreAt(q.x).r > -q.y : ShoreAt(q.x).g > q.y - PictureSize.y + 1)
                            : (q.x < 0 ? ShoreAt(q.y).b > -q.x : ShoreAt(q.y).a > q.x - PictureSize.x + 1))
            return true;
    }
    return false;
}

bool InFront(float2 p)
{
    float layer = LayerAt(p);
    return layer == 2 || layer == 4 || layer == 6 || layer == 7;
}

float4 WaterBehindPS(QuadOutput input) : COLOR
{
    float2 p = Here(input);
    float mask = W0(p).r;
    if (mask > 0 || p.x < DrawnColumns.x || p.x >= DrawnColumns.y)
        return float4(mask, mask, 0, 1);
    if (!InFront(p))
    {
        bool crest = WaterLayer(p) && WaterTowards(p, float2(1, 0)) && WaterTowards(p, float2(-1, 0))
                  && WaterTowards(p, float2(0, 1)) && WaterTowards(p, float2(0, -1));
        return float4(0, crest ? 1 : 0, 0, 1);
    }
    float2 row = RowAt(p.y);
    float2 w = float2(row.x + p.x, row.y);
    float water = floor(TileAt(w).r * 255.0 + 0.5);
    // (in a room, a tile at the water's edge holds the pool's rim too)
    bool edge = Indoors > 0.5 && (TileAt(w - float2(8, 0)).r == 0 || TileAt(w + float2(8, 0)).r == 0
                               || TileAt(w - float2(0, 8)).r == 0 || TileAt(w + float2(0, 8)).r == 0);
    if (water != 0 && !edge)
        return float4(0, water == 2 ? 1.0 : 150.0 / 255.0, 0, 1);
    float behind = 0;
    bool found = false;
    for (int d = 1; d <= BEHIND; d++)
    {
        float2 n[4] = { float2(d, 0), float2(-d, 0), float2(0, d), float2(0, -d) };
        for (int k = 0; k < 4; k++)
        {
            float2 q = p + n[k];
            if (q.x >= DrawnColumns.x && q.x < DrawnColumns.y && Inside(q, PictureSize) && !InFront(q))
            {
                behind = max(behind, W0(q).r);
                found = true;
            }
        }
        if (found)
            break;
    }
    return float4(0, behind, 0, 1);
}

// Shore fade, first half: how many water pixels in the row's 9 around (Work0 = the mask, its G: the water behind what
// passes in front of it too).
float4 EdgeRowsPS(QuadOutput input) : COLOR
{
    float2 p = Here(input);
    float4 shore = ShoreAt(p.y);
    float n = 0;
    for (int d = -4; d <= 4; d++)
    {
        float2 q = p + float2(d, 0);
        if (Inside(q, PictureSize) ? W0(q).g > 0 : q.x < 0 ? shore.b > -q.x : shore.a > q.x - PictureSize.x + 1)
            n += 1;
    }
    return float4(n, 0, 0, 1);
}

// Distance from the shore, first half: how far down or up the column the nearest pixel that is not water is (49:
// none within 48), past the picture's edges too.
#define DEEP 48
float4 DistColumnsPS(QuadOutput input) : COLOR
{
    float2 p = Here(input);
    if (W0(p).g == 0)
        return float4(0, 0, 0, 1);
    float best = DEEP + 1;
    for (int d = 1; d <= DEEP; d++)
    {
        float2 a = p + float2(0, d), b = p - float2(0, d);
        if ((Inside(a, PictureSize) && W0(a).g == 0) || (Inside(b, PictureSize) && W0(b).g == 0))
        {
            best = d;
            break;
        }
    }
    float4 shore = ShoreAt(p.x);
    best = min(best, min(p.y + shore.r, PictureSize.y - 1 - p.y + shore.g));
    return float4(best, 0, 0, 1);
}

// R mask, G shore fade (the water pixels of the 9 x 9 box), B distance from the shore: the city-block distance to the
// nearest pixel that is not water, which is the CPU's walk inside the water (the straight way there stays in the water).
// Work0 = the mask, Work1 = EdgeRows, Work2 = DistColumns. What passes in front of the water has the shore fade and the
// distance of the water behind it, its R at 0: the final pass smooths G and B from a pixel to the next.
Texture2D Work2;
sampler2D Work2Sampler : register(s7) = sampler_state { Texture = <Work2>; };
float2 Work2Size;
float4 W2(float2 p) { return tex2Dlod(Work2Sampler, float4((p + 0.5) / Work2Size, 0, 0)); }

float4 WaterInfoPS(QuadOutput input) : COLOR
{
    float2 p = Here(input);
    float4 here = W0(p);
    if (here.g == 0)
        return float4(0, 0, 0, 1);
    float n = 0;
    for (int d = -4; d <= 4; d++)
    {
        float2 q = p + float2(0, d);
        if (Inside(q, PictureSize))
            n += W1(q).r;
        else
        {
            // (a row past the picture's edge: its 9 pixels)
            for (int k = -4; k <= 4; k++)
            {
                float4 past = ShoreAt(clamp(p.x + k, 0, PictureSize.x - 1));
                if (q.y < 0 ? past.r > -q.y : past.g > q.y - PictureSize.y + 1)
                    n += 1;
            }
        }
    }
    float edge = clamp((n / 81.0 - 0.45) / 0.5, 0, 1);
    // the nearest pixel that is not water: |dx| + its column distance there
    float best = DEEP + 1;
    for (int dx = -DEEP; dx <= DEEP; dx++)
    {
        float2 q = p + float2(dx, 0);
        if (!Inside(q, PictureSize))
            continue;
        float v = W0(q).g == 0 ? 0 : W2(q).r;
        best = min(best, abs(dx) + v);
    }
    float4 shore = ShoreAt(p.y);
    best = min(best, min(p.x + shore.b, PictureSize.x - 1 - p.x + shore.a));
    // the CPU's walk: 1 at the shore (distance 1), up to DEEP; past it, DEEP
    float dist = min(best - 1, DEEP);
    return float4(here.r, Byte(edge), Quot(dist * 255.0, DEEP) / 255.0, 1);
}

// The water's color, first half: the row's 25 around, the water pixels' colors summed (Work0 = the mask): RGB sums
// (0-255 each) and A = count * 32 + shallow count.
float4 TintRowsPS(QuadOutput input) : COLOR
{
    float2 p = Here(input);
    float3 sum = 0;
    float n = 0, shallow = 0;
    for (int d = -12; d <= 12; d++)
    {
        float2 q = p + float2(d, 0);
        if (!Inside(q, PictureSize))
            continue;
        float m = W0(q).r;
        if (m == 0)
            continue;
        sum += floor(Picture(q) * 255.0 + 0.5);
        n += 1;
        if (m < 1)
            shallow += 1;
    }
    return float4(sum, n * 32 + shallow);
}

// The same for the Realistic water, the deep water's colors and the shallows' apart: only one of the two summed (TintDeep).
float TintDeep;
float4 DepthRowsPS(QuadOutput input) : COLOR
{
    float2 p = Here(input);
    float4 sum = 0;
    for (int d = -12; d <= 12; d++)
    {
        float2 q = p + float2(d, 0);
        if (!Inside(q, PictureSize))
            continue;
        float m = W0(q).r;
        if (m == 0 || (m == 1) != (TintDeep > 0.5))
            continue;
        sum += float4(Picture(q), 1) * (13 - abs(d));
    }
    return sum;
}
float4 DepthTintPS(QuadOutput input) : COLOR
{
    float2 p = Here(input);
    float4 sum = 0;
    for (int d = -12; d <= 12; d++)
    {
        float2 q = p + float2(0, d);
        if (Inside(q, PictureSize))
            sum += W0(q) * (13 - abs(d));
    }
    return sum / 28561.0;   // (A: how much of it there is around, 1 all of it; the colors times A)
}

// The water's color: the 25 x 25 box's water pixels averaged (Work0 = TintRows); A says how shallow the water is
// around: 1 deep all around ... 1/255 shallow all around, 0 no water near.
float4 WaterTintPS(QuadOutput input) : COLOR
{
    float2 p = Here(input);
    float3 sum = 0;
    float n = 0, shallow = 0;
    for (int d = -12; d <= 12; d++)
    {
        float2 q = p + float2(0, d);
        if (!Inside(q, PictureSize))
            continue;
        float4 r = W0(q);
        sum += r.rgb;
        float c = floor(r.a / 32.0);
        n += c;
        shallow += r.a - c * 32;
    }
    if (n < 0.5)
        return float4(0, 0, 0, 0);
    float a = 1 + Quot(254 * (n - shallow), n);
    return float4(float3(Quot(sum.r, n), Quot(sum.g, n), Quot(sum.b, n)) / 255.0, a / 255.0);
}

// The characters mirrored under their feet, over the water only (Work0 = WaterInfo): Mirrors[i] = left, right, feet
// row, height of the mirrored part (0 past MirrorCount: an empty box, nothing mirrored); the first one that mirrors a sprite pixel there wins, and a sprite pixel already
// mirrored by an earlier one (boxes overlap) is not mirrored again.
// MirrorGaps[i]: rows above the feet row that are not mirrored (a character floating over the water: its shadow on the
// water and the air under it); its body is mirrored from right under the feet row, the shadow not.
#define MAX_MIRRORS 18
float4 Mirrors[MAX_MIRRORS];
float MirrorGaps[MAX_MIRRORS];
float MirrorCount;

// The sprite pixel mirror i puts at p, if any (alpha 0: none).
float4 MirrorAt(int i, float2 p)
{
    float4 m = Mirrors[i];
    if (p.x < m.x || p.x >= m.y || p.y <= m.z || p.y > m.z + m.w || p.y >= PictureSize.y)
        return float4(0, 0, 0, 0);
    float r = p.y - m.z - 1, g = MirrorGaps[i];
    if (r >= m.w - g)
        return float4(0, 0, 0, 0);
    return ObjAt(float2(p.x, m.z - g - r));   // (a floating body: its shadow's rows skipped)
}

// Whether mirror j (before i) already took the sprite pixel at s (it mirrored it onto the water).
bool Taken(int j, float2 s)
{
    float4 m = Mirrors[j];
    float g = MirrorGaps[j];
    if (s.x < m.x || s.x >= m.y || s.y > m.z - g || s.y <= m.z - m.w)
        return false;
    float2 d = float2(s.x, 2 * m.z + 1 - g - s.y);
    return d.y < PictureSize.y && W0(d).r > 0;
}

float4 WaterReflectionPS(QuadOutput input) : COLOR
{
    float2 p = Here(input);
    if (MirrorCount == 0 || W0(p).r == 0)
        return float4(0, 0, 0, 0);
    // every mirror looked at, the first one (in order) that puts a sprite pixel here kept, unless an earlier one took
    // that pixel already (no early exit from the loops: unrolled with one, the second mirror was lost)
    float4 found = float4(0, 0, 0, 0);
    bool done = false;
    [unroll] for (int i = 0; i < MAX_MIRRORS; i++)
    {
        float4 m = Mirrors[i];
        float4 c = MirrorAt(i, p);
        bool use = !done && i < MirrorCount && c.a > 0;
        float2 s = float2(p.x, 2 * m.z + 1 - MirrorGaps[i] - p.y);
        bool taken = false;
        [unroll] for (int j = 0; j < MAX_MIRRORS; j++)
            taken = taken || (j < i && Taken(j, s));
        if (use && !taken)
        {
            float r = p.y - m.z - 1;
            found = float4(c.rgb, Quot(220 * (m.w - r), m.w) / 255.0);
            done = true;
        }
    }
    return found;
}

technique CellSmooth { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL CellSmoothPS(); } };
technique FireCells { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL FireCellsPS(); } };
technique CellBlur { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL CellBlurPS(); } };
technique LightMap { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL LightMapPS(); } };
technique WaterMask { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL WaterMaskPS(); } };
technique ShoreStep { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL ShoreStepPS(); } };
technique WaterBehind { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL WaterBehindPS(); } };
technique EdgeRows { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL EdgeRowsPS(); } };
technique DistColumns { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL DistColumnsPS(); } };
technique WaterInfo { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL WaterInfoPS(); } };
technique TintRows { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL TintRowsPS(); } };
technique WaterTint { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL WaterTintPS(); } };
technique DepthRows { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL DepthRowsPS(); } };
technique DepthTint { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL DepthTintPS(); } };
technique WaterReflection { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL WaterReflectionPS(); } };
