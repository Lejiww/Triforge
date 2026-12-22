// The real world map (Effects: World map = Real world; Host/Rendering/WorldMapArt): the game's mode 7 plane drawn here
// instead of by the PPU, over the picture's own size on the screen. Seen slightly tilted, as through mode 7 with a
// perspective: the world where the plane shows it, its land carried on past its edges down to a shore, the sea around
// it, the game's sprites laid on the tilted plane where the game put them, and clouds drifting above it all, their
// shadows on the ground.

#if OPENGL
#define PS_SHADERMODEL ps_3_0
#define VS_SHADERMODEL vs_3_0
#else
#define PS_SHADERMODEL ps_4_0_level_9_3
#define VS_SHADERMODEL vs_4_0_level_9_3
#endif

// SpriteColors / SpriteMask: the PPU's picture at 4x (the sprites and the mods' plane tiles, alpha 1, else nothing).
// WorldMap: the sprites' colors and their mask (R), each through the chosen filter at this picture's size.
Texture2D SpriteTexture;
sampler2D SpriteSampler : register(s0) = sampler_state { Texture = <SpriteTexture>; };
Texture2D SpriteMaskTexture;
sampler2D SpriteMaskSampler : register(s3) = sampler_state { Texture = <SpriteMaskTexture>; };
Texture2D ShoreTexture;    // how much land is around each point of the world's texture (R), for the shallow sea
sampler2D ShoreSampler : register(s4) = sampler_state { Texture = <ShoreTexture>; };
Texture2D FogTexture;      // the world's 8 x 8 screens, R 1 where Link has been (the map's fog, FogOn)
sampler2D FogSampler : register(s5) = sampler_state { Texture = <FogTexture>; };
float FogOn;               // 1: the places Link has not been to are hidden
float MapZoom;             // the X map's camera: 0 the world's picture Link was in, 1 the map's own view (WorldMapZoom)
float StillMix;            // how much Link as the game drew him shows at his place (WorldMapZoom.StillMix; his picture,
                           // 64 x 64, is given in LabelTexture then)
float2 LinkAt;             // the middle of that picture, in the world's uv
float4 GameView;           // that picture's place in the world (uv): its left, top, width, height

// The little events (Host/Rendering/WorldMapEvents), in the plane's pixels and seconds:
float4 EventBirds, EventBirdsLook, EventBirdsMove;   // start x, y, heading, time; count, order, seed, size; speed, how long, turn, glide
float4 EventBoat, EventBoatLook;                     // x, y, way (1 east, -1 west), time; kind (0-2), speed, how long, size
float4 EventFish;                                    // x, y, -, time
float4 EventMonster, EventMonsterLook;               // x, y, way, time; how long risen, size, -, -
float EventNow;
static const float kFishTime = 1.6;
// The map's own pixel art (Content/Map/props.png, tools/map_art.py): cells of 48 x 40, their bottom middle the
// waterline: 0-2 the ships, 3-5 the sea serpent surfacing, risen, diving.
Texture2D PropsTexture;
sampler2D PropsSampler : register(s7) = sampler_state { Texture = <PropsTexture>; };

float CameraZoom;          // the player's view (WorldMapCamera): its zoom (1 the game's own view)...
float2 CameraPan;          // ...and its shift, in parts of the game's flat picture
float4 MarkBoxes[24];      // the game's marks (WorldMapArt.FindMarks): their boxes on the game's picture (uv)
float4 MarkShifts[24];     // how far each goes from there to its true place (uv, x and y)
float MarkCount;           // how many

// The player's view of the game's flat picture: zoomed and shifted (before the plane is read there).
float2 CameraView(float2 f) { return 0.5 + CameraPan + (f - 0.5) / CameraZoom; }

// How near the clouds' and the birds' layers are to the eye, 0 .. 1 (1: as far as the ground): the view comes down
// as it zooms in, below the birds past 10 times, below the clouds past 5.5 times; then they are gone.
float CloudNear() { return 1.0 - 0.18 * CameraZoom; }
float BirdNear() { return 1.0 - 0.10 * CameraZoom; }

Texture2D LabelTexture;    // the places' names over the world (WorldMapLabels): R the letters, G their outline
sampler2D LabelSampler : register(s6) = sampler_state { Texture = <LabelTexture>; };
float LabelsOn;

// The map's look a mod sets (Game.World.Map.Look: Living World's hour, season and weather), on the Real world map
// only: the night 0 .. 1, the cloud cover, a grey sky, rain, snow, autumn, a tint (rgb) and saturation (a).
float MapNight, MapClouds, MapOvercast, MapRain, MapSnow, MapAutumn;
float4 MapTint;
Texture2D WorldTexture;    // the world with the land past its edges, with its mipmaps (WorldMapArt); alpha 0: the sea
sampler2D WorldSampler : register(s1) = sampler_state { Texture = <WorldTexture>; };
Texture2D NoiseTexture;    // Presentation.Hd.EnhNoise: one 256 x 256 tile with a one-texel border, A = cloud density
sampler2D NoiseSampler : register(s2) = sampler_state { Texture = <NoiseTexture>; };

float3 Mode7;             // the plane's matrix a, b, c (1 = 256 on the SNES; d is a, as the PPU's 4x drawing has it)
float4 Mode7Origin;       // clipped H, clipped V, centre X, centre Y (Ppu.m7Frame)
float2 Mode7Perspective;  // the map's own perspective (its HDMA zooms): 1 / a at the first and the last line, 0 none
float2 PictureSize;   // the PPU's picture in SNES pixels (256 + its two sides, 224)
float SideSpace;      // one side's width (Ppu.extraLeftRight)
float Fade;           // the game's screen brightness (0 black .. 1)
float CloudTime;      // the clouds' clock (seconds, scaled by the wind)
float DarkWorld;      // 1: the Dark World's map
float WorldMargin;    // the land past the world's edges, a part of the texture's width on each side
float4x4 MatrixTransform;

struct VertexShaderOutput
{
    float4 Position : SV_POSITION;
    float4 Color : COLOR0;
    float2 TextureCoordinates : TEXCOORD0;
};
struct QuadInput
{
    float4 Position : POSITION0;
    float4 Color : COLOR0;
    float2 TextureCoordinates : TEXCOORD0;
};
VertexShaderOutput QuadVS(QuadInput v)
{
    VertexShaderOutput o;
    o.Position = mul(v.Position, MatrixTransform);
    o.Color = v.Color;
    o.TextureCoordinates = v.TextureCoordinates;
    return o;
}

float NoiseA(float2 p) { return tex2D(NoiseSampler, (frac(p) * 256.0 + 1.0) / 258.0).a; }

// The tilt, over the map's own perspective: the flat picture seen as a plane leaning back by kTilt, from kDistance
// picture heights, kZoom a little farther so the near edge still shows the whole picture's width almost.
static const float kTilt = 0.32;
static const float kDistance = 1.6;
static const float kZoom = 1.0;

// The screen's uv to the flat picture's uv; depth: how far that point is (1 at the screen's middle, more toward the top).
float2 Untilt(float2 uv, out float depth)
{
    float aspect = PictureSize.x / PictureSize.y;
    float2 s = float2((uv.x - 0.5) * aspect, 0.5 - uv.y) * kZoom;
    float tilt = kTilt;
    float c = cos(tilt), sn = sin(tilt);
    float y = s.y * kDistance / (kDistance * c - s.y * sn);
    depth = (kDistance + y * sn) / kDistance;
    return float2(s.x * depth / aspect + 0.5, 0.5 - y);
}

// The flat picture's uv to the mode 7 plane's pixels, as the PPU maps its lines at 4x (Ppu.DrawMode7Upsampled): with
// the map's perspective a is that of the line, between its first and last line's in 1 / a.
float2 PlaneAt(float2 f)
{
    float2 s = f * PictureSize - 0.125;   // the 4x sub-pixel's corner, as the PPU steps them
    float a = Mode7Perspective.x > 0.0 ? 1.0 / lerp(Mode7Perspective.x, Mode7Perspective.y, s.y / 223.0) : Mode7.x;
    float2 h = s + float2(-SideSpace - 0.5, 0.5) + Mode7Origin.xy;
    return float2(a * h.x + Mode7.y * h.y, Mode7.z * h.x + a * h.y) + Mode7Origin.zw;
}

// The map's view: the world's uv at the screen's uv, and the flat picture's point f there (the game's marks).
float2 MapWorld(float2 uv, out float depth, out float2 f)
{
    f = CameraView(Untilt(uv, depth));
    return (PlaneAt(f) - 128.0) / 256.0;
}

// The camera between the world's picture Link was in (MapZoom 0: that picture's own pixels, straight down) and the
// map's view (1): its scale changing in its logarithm, the middle moving with the scale (the camera pulled straight
// back), the map's tilt coming in. w1: the map's own view at uv.
float2 ZoomedWorld(float2 uv, float2 w1)
{
    if (MapZoom >= 0.9999)
        return w1;
    float d;
    float2 g;
    float2 c1 = MapWorld(float2(0.5, 0.5), d, g);
    float s1 = length(MapWorld(float2(0.5, 0.55), d, g) - MapWorld(float2(0.5, 0.45), d, g)) * 10.0;   // world uv a screen height
    float2 c0 = GameView.xy + GameView.zw * 0.5;
    float s0 = GameView.w;
    s1 = max(s1, s0 * 1.001);
    float z = exp(lerp(log(s0), log(s1), MapZoom));
    float k = (z - s0) / (s1 - s0);
    float2 n0 = (uv - 0.5) * GameView.zw / s0;
    float2 n1 = (w1 - c1) / s1;
    return lerp(c0, c1, k) + lerp(n0, n1, smoothstep(0.0, 1.0, MapZoom)) * z;
}

// Link as the game drew him, at his place on the map and at its scale (one of his pixels one of the world's): he
// gets smaller with everything else as the camera pulls back.
float3 WithStill(float3 c, float2 w, float2 uv)
{
    if (StillMix <= 0.0)
        return c;
    float2 s = (w - LinkAt) * 4096.0 + 32.0;                     // (the world: 4096 pixels across)
    if (s.x < 0.0 || s.y < 0.0 || s.x >= 64.0 || s.y >= 64.0)
        return c;
    float4 g = tex2D(LabelSampler, (floor(s) + 0.5) / 64.0);
    return lerp(c, g.rgb, StillMix * step(0.5, g.a));
}

// How much the map's own sky, marks and names show as the camera pulls back (none on the world's picture).
float SkyShows() { return smoothstep(0.25, 0.85, MapZoom); }
float MarksShow() { return smoothstep(0.85, 1.0, MapZoom); }

// How much of the world's point w (its uv) Link has seen: 1 the screens he has been to, 0 the others, the border
// between them ragged (p: the plane's pixels, for the noise). 1 everywhere without the fog.
float Explored(float2 w, float2 p)
{
    if (FogOn < 0.5)
        return 1.0;
    float2 jitter = (float2(NoiseA(p / 38.0 + 0.21), NoiseA(p / 38.0 + 0.67)) - 0.5) * 0.05
                  + (float2(NoiseA(p / 11.0 + 0.43), NoiseA(p / 11.0 + 0.89)) - 0.5) * 0.015;
    return smoothstep(0.38, 0.62, tex2D(FogSampler, saturate(w + jitter)).r);
}

// The places' names at the world's point w: x the letters, y their outline (0 without the names).
float2 Label(float2 w)
{
    if (LabelsOn < 0.5 || w.x < 0.0 || w.y < 0.0 || w.x > 1.0 || w.y > 1.0)
        return float2(0.0, 0.0);
    return tex2D(LabelSampler, w).rg;
}

// d turned into a thing's own frame (x ahead along its heading a, y to its side).
float2 Local(float2 d, float a) { float c = cos(a), s = sin(a); return float2(d.x * c + d.y * s, -d.x * s + d.y * c); }

// A bird seen from above (d in its frame, the plane's pixels): its body, its wings across, swept back, their span
// beating with flap. 0 .. 1.
float Bird(float2 d, float flap)
{
    float span = 1.25 * (0.45 + 0.55 * abs(cos(flap)));
    float body = 1.0 - smoothstep(0.8, 1.0, length(float2(d.x / 0.5, d.y / 0.16)));
    float along = abs(d.y) / span;
    float wing = (1.0 - smoothstep(0.95, 1.0, along))
               * (1.0 - smoothstep(0.12, 0.2, abs(d.x + 0.3 * abs(d.y)) / (1.0 - 0.55 * saturate(along))));
    return max(body, wing);
}

float Hash1(float n) { return frac(sin(n * 12.9898) * 43758.5453); }

// The flock at the plane's point q (the birds' own height), 0 .. 1: its birds (3 to 11) in a V, a line or a loose
// band, each a little out of its place, its own size and wingbeat, now and then gliding; the whole flock on a path
// that bends a little, from beyond one edge of the view to beyond another.
float Flock(float2 q)
{
    float t = EventNow - EventBirds.w;
    if (t < 0.0 || t > EventBirdsMove.y)
        return 0.0;
    float seed = EventBirdsLook.z, size = EventBirdsLook.w, speed = EventBirdsMove.x, turn = EventBirdsMove.z;
    float heading = EventBirds.z + turn * t;
    float2 lead = abs(turn) < 1e-4 ? EventBirds.xy + float2(cos(heading), sin(heading)) * speed * t
                : EventBirds.xy + speed / turn * float2(sin(heading) - sin(EventBirds.z), cos(EventBirds.z) - cos(heading));
    if (length(q - lead) > 40.0 * size)
        return 0.0;
    float2 d = Local(q - lead, heading);
    float spread = 3.2 + 2.2 * Hash1(seed + 0.9);   // how far apart they fly
    float b = 0.0;
    for (int i = 0; i < 11; i++)
    {
        if (i < EventBirdsLook.x)
        {
            float h1 = Hash1(seed + i * 7.31), h2 = Hash1(seed + i * 3.17 + 0.5);
            float k = floor((i + 1) / 2.0);
            float side = fmod(i, 2.0) < 0.5 ? 1.0 : -1.0;
            float2 at = EventBirdsLook.y < 0.5 ? float2(-k * 1.1, side * k) * spread                 // a V
                      : EventBirdsLook.y < 1.5 ? float2(-i * spread * 0.9, (h1 - 0.5) * 2.0)          // a line
                      : float2((h1 - 0.5) * 6.0, (h2 - 0.5) * 4.5) * spread;                          // a loose band
            at += (float2(h1, h2) - 0.5) * 1.6 * (sin(EventNow * (0.6 + h1) + h2 * 6.0) * 0.5 + 0.5);
            float s = 2.0 * size * (0.8 + 0.4 * h2);
            float glide = EventBirdsMove.w * step(0.3, sin(EventNow * (0.5 + 0.4 * h1) + h2 * 9.0));
            float flap = lerp(EventNow * (7.0 + 5.0 * h1) + h2 * 6.28, 0.0, glide);
            b = max(b, Bird((d - at) / s, flap));
        }
    }
    return b;
}

// A cell of the map's pixel art at local (its pixels: x right of its middle, y up from its waterline), the right
// way round for way (1) or mirrored (-1): its color and alpha.
float4 Prop(float cell, float2 local, float way)
{
    float x = floor(local.x * way) + 24.0, y = 39.0 - floor(local.y);
    if (x < 0.0 || x > 47.0 || y < 0.0 || y > 39.0)
        return float4(0.0, 0.0, 0.0, 0.0);
    return tex2Dlod(PropsSampler, float4((cell * 48.0 + x + 0.5) / 288.0, (y + 0.5) / 40.0, 0.0, 0.0));
}

// The ship out at sea at the plane's point p: its picture rocking a little on the waves, its wake behind it.
float4 Ship(float2 p)
{
    float t = EventNow - EventBoat.w;
    if (t < 0.0 || t > EventBoatLook.z)
        return float4(0.0, 0.0, 0.0, 0.0);
    float way = EventBoat.z;
    float2 at = float2(EventBoat.x + way * EventBoatLook.y * t, EventBoat.y + sin(EventNow * 1.7) * 0.12);
    float px = 0.25 * EventBoatLook.w;   // a pixel of its picture, in the plane's pixels
    float2 local = float2(p.x - at.x, at.y - p.y) / px;
    float4 ship = Prop(EventBoatLook.x, local, way);
    // its wake: two lines of foam spreading behind it on the water
    float back = -local.x * way - 18.0;
    float wake = (1.0 - smoothstep(0.6, 1.6, abs(abs(local.y + 0.5) - 0.18 * back))) * step(0.0, back) * (1.0 - saturate(back / 70.0))
               * (0.5 + 0.5 * NoiseA(p / 3.0 + EventNow * 0.2));
    float4 foam = float4(0.92, 0.96, 0.98, wake * 0.6);
    return ship.a > 0.5 ? ship : foam;
}

// The Dark World's sea serpent at the plane's point p: it surfaces, rises, looks about, dives.
float4 Serpent(float2 p)
{
    float t = EventNow - EventMonster.w, stay = EventMonsterLook.x;
    if (t < 0.0 || t > stay + 1.4)
        return float4(0.0, 0.0, 0.0, 0.0);
    float cell = t < 0.7 ? 3.0 : t < 0.7 + stay ? 4.0 : 5.0;
    float px = 0.25 * EventMonsterLook.y;
    float2 at = EventMonster.xy + float2(0.0, sin(EventNow * 2.1) * 0.1);
    return Prop(cell, float2(p.x - at.x, at.y - p.y) / px, EventMonster.z);
}

// The rings spreading on the water round the serpent while it is there, 0 .. 1.
float SerpentRings(float2 p)
{
    float t = EventNow - EventMonster.w, stay = EventMonsterLook.x;
    if (t < 0.0 || t > stay + 3.0)
        return 0.0;
    float r = length((p - EventMonster.xy) * float2(1.0, 2.2)) / EventMonsterLook.y;
    float k = frac(t * 0.6);
    return (1.0 - smoothstep(0.0, 0.5, abs(r - (2.0 + 9.0 * k)))) * (1.0 - k) * (1.0 - saturate((t - stay - 1.4) / 1.6));
}

// A fish leaping at the plane's point p: its ring spreading on the water (and the splash first).
float FishRing(float2 p)
{
    float t = EventNow - EventFish.w;
    if (t < 0.0 || t > kFishTime)
        return 0.0;
    float k = t / kFishTime, r = length(p - EventFish.xy);
    float ring = (1.0 - smoothstep(0.0, 0.22, abs(r - (0.3 + 2.6 * k)))) * (1.0 - k);
    float splash = (1.0 - smoothstep(0.0, 0.5, r)) * (1.0 - smoothstep(0.0, 0.2, k));
    return max(ring, splash);
}

// The sprites at the SNES's size: one texel of each of the PPU's 4 x 4 squares (all alike), as colors or as a mask.
float4 SpriteSnes(float2 uv) { return tex2D(SpriteSampler, (floor(uv * PictureSize) + 0.5) / PictureSize); }
float4 SpriteColorsPS(VertexShaderOutput input) : COLOR { return SpriteSnes(input.TextureCoordinates); }
// the mask: R all that lies over the plane, G the sprites alone (alpha 255; the mods' plane tiles are 254)
float4 SpriteMaskPS(VertexShaderOutput input) : COLOR { float a = SpriteSnes(input.TextureCoordinates).a; return float4(a, step(0.999, a), 0.0, 1.0); }

// The game's marks (and the mods' plane tiles) at the flat picture's point f: the tiles zoomed with the map, each mark
// at its own size whatever the zoom, round its own middle where the map puts it. rgb its color (faded), a its cover.
float4 Marks(float2 f)
{
    float inPic = step(0.0, f.x) * step(f.x, 1.0) * step(0.0, f.y) * step(f.y, 1.0);
    float2 m = tex2Dlod(SpriteMaskSampler, float4(f, 0.0, 0.0)).rg * inPic;
    float tile = saturate(m.x - m.y);
    float4 best = float4(tex2Dlod(SpriteSampler, float4(f, 0.0, 0.0)).rgb * tile / max(m.x, 1e-3), tile);
    for (int i = 0; i < 24; i++)
    {
        if (i < MarkCount)
        {
            float4 b = MarkBoxes[i];
            float2 c = (b.xy + b.zw) * 0.5;
            float2 g = c + (f - c - MarkShifts[i].xy) * CameraZoom;
            if (g.x >= b.x && g.y >= b.y && g.x <= b.z && g.y <= b.w)
            {
                float cover = saturate(tex2Dlod(SpriteMaskSampler, float4(g, 0.0, 0.0)).r);
                if (cover > best.a)
                    best = float4(tex2Dlod(SpriteSampler, float4(g, 0.0, 0.0)).rgb, cover);
            }
        }
    }
    return best;
}

// The clouds' layer, above the plane: how thick the cloud is at a point of it (plane pixels; 0 none, 1 its heart).
// Cumulus: big round masses (the noise's large scale, a quarter of the sky or so), their edges billowing in smaller
// puffs (the finer scales eat into them), drifting with the wind, slowly changing shape.
// A smooth noise that never repeats (value noise over a hash), 0 .. 1.
float HashP(float2 p)
{
    float3 p3 = frac(float3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}
float ValueNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(HashP(i), HashP(i + float2(1, 0)), u.x), lerp(HashP(i + float2(0, 1)), HashP(i + float2(1, 1)), u.x), u.y);
}

float CloudLayer(float2 q)
{
    float2 wind = float2(CloudTime * 0.0030, CloudTime * 0.0012);
    float2 x = q / 150.0 + wind;
    float2 r = float2(x.x * 0.80 - x.y * 0.60, x.x * 0.60 + x.y * 0.80) * 0.73 + 0.29;   // the tile turned and scaled
    float body = NoiseA(x) * 0.42 + NoiseA(r + float2(0.31, CloudTime * 0.0006)) * 0.28 + ValueNoise(x * 2.7 + 11.3) * 0.30;
    body = (body - 0.5) * 1.7 + 0.5;   // (three noises mixed are flatter than one: their contrast back)
    float puffs = NoiseA(x * 4.7 + 0.53) * 0.5 + ValueNoise(x * 9.1 + 5.7) * 0.5;
    // wide fronts: here more of them, there clear skies
    float front = ValueNoise(q / 420.0 + wind * 0.4 + 3.1) * 0.6 + ValueNoise(q / 170.0 + 7.7) * 0.4;
    float level = lerp(0.72, 0.36, MapClouds) + (front - 0.5) * 0.25;
    return smoothstep(0.0, 0.16, body - level + (puffs - 0.5) * 0.10);
}
// A cloud's color, lit from the top left: lit 0 its shadowed side, 1 its sunny one; thick: its middle.
float3 CloudColor(float lit, float thick)
{
    float3 sunny = lerp(float3(1.0, 0.99, 0.96), float3(0.80, 0.76, 0.86), DarkWorld);
    float3 shade = lerp(float3(0.58, 0.64, 0.78), float3(0.30, 0.26, 0.40), DarkWorld);
    sunny = lerp(sunny, float3(0.70, 0.72, 0.76), MapOvercast);   // a grey sky: no sun on them
    shade = lerp(shade, float3(0.38, 0.40, 0.46), MapOvercast);
    return lerp(shade, sunny, saturate(lit * 0.75 + thick * 0.35));
}

// The land as the season has it: the greens turned to autumn's colors, the ground white under the snow (not the
// water), the mod's tint and saturation.
float3 Season(float3 c, float landA)
{
    float lum = dot(c, float3(0.30, 0.59, 0.11));
    float green = saturate((c.g - max(c.r, c.b)) * 6.0) * landA;
    float water = saturate((c.b - max(c.r, c.g)) * 5.0);
    c = lerp(c, float3(c.g * 1.05, c.g * 0.62, c.b * 0.45), green * MapAutumn * 0.85);
    c = lerp(c, float3(0.90, 0.93, 0.98) * (0.70 + 0.40 * lum), MapSnow * 0.80 * landA * (1.0 - water));
    c = lerp(lum.xxx, c, MapTint.a) * MapTint.rgb;
    return c;
}

// ---- The game's HD water (Effects: HD water; Content/Shaders/Screen.fx WaterPSFull, its HD surface), the same
// waves, light, sky and foam, at the world's pixel wp (the map shows 16 of them a plane pixel).

float4 NoiseTex(float2 p) { return tex2Dlod(NoiseSampler, float4((frac(p) * 256.0 + 1.0) / 258.0, 0.0, 0.0)); }

// Slope of the water surface at a world position, about -1 .. 1 (Screen.fx WaveSlope), with the rain's rings.
float2 WaveSlope(float2 wp, float t)
{
    float2 n1 = NoiseTex((wp + float2(5.0, 2.0) * t) / 520.0).rg * 2.0 - 1.0;
    float2 q = float2(wp.x * 0.6 - wp.y * 0.8, wp.x * 0.8 + wp.y * 0.6);
    float2 g = NoiseTex((q - float2(4.0, -3.0) * t) / 330.0 + 0.5).rg * 2.0 - 1.0;
    float2 n2 = float2(g.x * 0.6 + g.y * 0.8, -g.x * 0.8 + g.y * 0.6);
    float2 n3 = NoiseTex((wp + float2(3.0, -6.0) * t) / 190.0 + 0.25).rg * 2.0 - 1.0;
    float2 n = n1 * 0.5 + n2 * 0.35 + n3 * 0.2;
    if (MapRain > 0.3)
    {
        float2 cellPos = wp / 14.0;
        float2 id = floor(cellPos);
        float phase = frac(t * 0.9 + HashP(id));
        float2 dv = frac(cellPos) - 0.5 - (float2(HashP(id + 3.1), HashP(id + 7.7)) - 0.5) * 0.5;
        float dist = length(dv);
        float k = (dist - phase * 0.5) * 10.0;
        n += dv / max(dist, 0.001) * sin(k * 4.0) * exp(-k * k) * (1.0 - phase) * 0.9;
    }
    return n;
}

// The HD surface's small waves (Screen.fx FineSlope).
float2 FineSlope(float2 wp, float t)
{
    float2 a = NoiseTex((wp + float2(9.0, 4.0) * t) / 96.0 + 0.13).rg * 2.0 - 1.0;
    float2 q = float2(wp.x * 0.8 + wp.y * 0.6, -wp.x * 0.6 + wp.y * 0.8);
    float2 b = NoiseTex((q - float2(7.0, -5.0) * t) / 54.0 + 0.71).rg * 2.0 - 1.0;
    b = float2(b.x * 0.8 - b.y * 0.6, b.x * 0.6 + b.y * 0.8);
    return a * 0.6 + b * 0.4;
}

// The water at the world's pixel wp: tint its own color (the game's water there), shore 0 at the shore .. 1 a few
// pixels in, dist 0 at the shore .. 1 at 48 pixels and more, clouds the clouds above it (mirrored).
float3 HdWater(float3 tint, float2 wp, float shore, float dist, float clouds)
{
    float t = EventNow;
    float2 n = WaveSlope(wp, t) * 0.6 + FineSlope(wp, t) * 0.55;
    tint = lerp(dot(tint, float3(0.30, 0.59, 0.11)).xxx, tint, 1.18);
    float deep = smoothstep(0.04, 0.7, dist);
    float3 water = lerp(tint * 1.06 + float3(0.01, 0.04, 0.03), tint * float3(0.48, 0.58, 0.72), deep);
    float lit = dot(n, float2(-0.6, -0.8));
    water *= 1.0 + lit * 0.12;
    // caustics: light focused by the waves on the bottom of shallow water
    float h1 = NoiseTex((wp + float2(6.0, 3.0) * t) / 230.0).b;
    float h2 = NoiseTex((wp - float2(4.0, -5.0) * t) / 190.0 + 0.5).b;
    water += pow(saturate(1.0 - abs(h1 - h2) * 5.0), 5.0) * 0.06 * shore * (1.0 - deep);
    // the sky and its clouds mirrored
    float3 sky = DarkWorld > 0.5 ? float3(0.56, 0.46, 0.62) : float3(0.56, 0.73, 0.98);
    float3 cloud = DarkWorld > 0.5 ? float3(0.80, 0.74, 0.82) : float3(0.97, 0.98, 1.0);
    sky = lerp(sky, float3(0.42, 0.45, 0.52), MapOvercast);
    cloud = lerp(cloud, float3(0.62, 0.65, 0.70), MapOvercast);
    float fresnel = 0.08 + 0.05 * saturate(length(n));
    float3 mirrored = lerp(sky, cloud, clouds);
    water = lerp(water, mirrored, (fresnel * 0.5 + 0.13 * clouds) * (0.7 + 0.3 * shore));
    water += mirrored * saturate(lit) * 0.06 * shore;
    // the sun's glints: tiny sparkles on the small waves and a broad sheen, none under a cloud
    float3 normal = normalize(float3(n * 0.9, 1.0));
    float3 h = normalize(normalize(float3(-0.45, -0.55, 0.70)) + float3(0.0, 0.0, 1.0));
    float sun = (1.0 - clouds * 0.95) * (1.0 - MapOvercast) * (1.0 - MapNight);
    float spec = pow(saturate(dot(normal, h)), 700.0) * 1.3 * smoothstep(0.55, 0.8, NoiseTex((wp - float2(5.0, 3.0) * t) / 60.0 + 0.4).b)
               + pow(saturate(dot(normal, h)), 16.0) * 0.05;
    water += float3(1.0, 0.97, 0.88) * spec * 0.45 * shore * sun;
    // foam lapping on the shore
    float px = dist * 48.0;
    float band = 1.0 - smoothstep(1.0, 6.0, px);
    float swell = 0.5 + 0.5 * sin(px * 1.25 - t * 2.1 + NoiseTex(wp / 80.0 + t * 0.02).b * 6.0);
    float breakup = smoothstep(0.42, 0.72, NoiseTex((wp + float2(2.0, 1.0) * t) / 26.0 + 0.3).b);
    float foam = band * (0.45 + 0.55 * swell) * breakup + (1.0 - smoothstep(0.5, 2.5, px)) * 0.45;
    water = lerp(water, MapRain > 0.3 ? float3(0.55, 0.60, 0.70) : float3(0.93, 0.97, 1.0), saturate(foam) * 0.45);
    return saturate(water);
}

// The game's water among the world's pixels (rivers, lakes, moats): blue, or in the Dark World its teal green.
float GameWater(float3 c)
{
    float blue = saturate((c.b - max(c.r, c.g)) * 5.0);
    float teal = DarkWorld * saturate((min(c.g, c.b) - c.r - 0.08) * 5.0);
    return max(blue, teal);
}

// The night over the map: dim and blue, darker with a grey sky.
float3 Night(float3 c)
{
    float3 dark = lerp(float3(0.20, 0.24, 0.40), float3(0.18, 0.14, 0.28), DarkWorld) * (1.0 - 0.3 * MapOvercast);
    return c * lerp(float3(1.0, 1.0, 1.0), dark, MapNight);
}

// The world's picture at its uv t, its pixels kept square however close the view (sharp bilinear: only the seam
// between two of them blended, over a screen pixel), smooth with its mipmaps when far.
float4 WorldAt(float2 t)
{
    const float n = 5120.0;   // the texture's size (WorldMapArt.TextureSize)
    float2 tex = t * n;
    float2 perPixel = max(fwidth(tex), 1e-4);   // the world's pixels a screen pixel
    float2 base = floor(tex - 0.5) + 0.5;
    float2 f = saturate((tex - base - 0.5) / perPixel + 0.5);
    return tex2Dgrad(WorldSampler, (base + f) / n, ddx(t), ddy(t));
}

float4 WorldMapPS(VertexShaderOutput input) : COLOR
{
    float2 uv = input.TextureCoordinates;
    float depth;
    float2 f;
    float2 w = ZoomedWorld(uv, MapWorld(uv, depth, f));        // the world's uv
    float2 p = w * 256.0 + 128.0;                              // plane pixels
    float sky = SkyShows();
    float2 t = w * (1.0 - 2.0 * WorldMargin) + WorldMargin;    // the texture's uv

    // The ground: the land (with its shore), the sea where there is none, shallow and lighter near the shore, foam on it.
    float inTex = step(0.0, t.x) * step(t.x, 1.0) * step(0.0, t.y) * step(t.y, 1.0);
    float4 land = WorldAt(saturate(t)) * inTex;
    float nearShore = tex2D(ShoreSampler, saturate(t)).r * inTex;   // the land within ~100 pixels
    // The water, the game's HD water: the sea (its color the world's water's) and the game's lakes, rivers, moats.
    float2 wp = (p - 128.0) * 16.0;                  // the world's pixels
    float mirrored = CloudLayer(p + float2(5.0, 7.0));   // the clouds above, seen in it
    float seaDist = saturate(1.0 - nearShore * 2.2);
    float3 seaTint = lerp(float3(0.27, 0.44, 0.84), float3(0.16, 0.40, 0.30), DarkWorld);
    float3 sea = land.a < 0.999 ? HdWater(seaTint, wp, saturate(seaDist * 6.0 + 0.15), max(seaDist, 0.02), mirrored) : float3(0.0, 0.0, 0.0);
    float gameWater = GameWater(land.rgb) * land.a;
    float3 ground = land.rgb;
    if (gameWater > 0.0)
    {
        // as the game's HD surface: the water's own color averaged around (its tiles' pattern gone), how much water is
        // around (the shore near), the game's own shore pixels kept, fading into it
        float3 sum = float3(0.0, 0.0, 0.0);
        float found = 0.0;
        for (int k = 0; k < 12; k++)
        {
            float a = k * 0.5236, r = (k % 2 == 0 ? 10.0 : 22.0) / 5120.0;
            float3 s = tex2Dlod(WorldSampler, float4(saturate(t) + float2(cos(a), sin(a)) * r, 0.0, 0.0)).rgb;
            float isWater = GameWater(s);
            sum += s * isWater;
            found += isWater;
        }
        float3 tint = found > 0.5 ? sum / found : land.rgb;
        float around = found / 12.0;
        float3 hd = HdWater(tint, wp, saturate(around * 1.6 - 0.3), around * 0.6, mirrored);
        ground = lerp(ground, hd, gameWater * smoothstep(0.25, 0.75, around));
    }
    float3 c = Season(ground, land.a) + sea * (1.0 - land.a);
    // the little events on the water: a fish's ring (the game's water or the sea), a boat out at sea with its wake
    float water = max(gameWater, 1.0 - land.a);
    c = lerp(c, float3(0.85, 0.92, 0.98), FishRing(p) * water * 0.7);
    float4 ship = Ship(p);
    c = lerp(c, ship.rgb, ship.a);
    c = lerp(c, float3(0.62, 0.86, 0.72), SerpentRings(p) * (1.0 - land.a) * 0.6);
    float4 serpent = Serpent(p);
    c = lerp(c, serpent.rgb, serpent.a);
    c *= 1.0 - 0.22 * MapOvercast;   // a grey sky dims the land

    // The clouds' shadows: the clouds above a point a little toward the sun (up and left).
    float2 eye = PlaneAt(0.5 + CameraPan);   // the plane under the view's middle
    float shadow = CloudLayer(p + float2(-14.0, -20.0)) * sky;   // (the cloud up toward the sun from here)
    c *= lerp(float3(1.0, 1.0, 1.0), lerp(float3(0.56, 0.61, 0.74), float3(0.50, 0.46, 0.62), DarkWorld), shadow * 0.75);

    // The places Link has not been to: under a thick sea of clouds, billowing, slowly drifting.
    float seen = Explored(w, p);
    float fogCover = 0.0;
    float3 fogCloud = float3(1.0, 1.0, 1.0);
    if (seen < 0.999)
    {
        float2 fq = p / 64.0 + float2(CloudTime * 0.0015, CloudTime * 0.0006);
        float fn = NoiseA(fq) * 0.6 + NoiseA(fq * 2.3 + 0.37) * 0.28 + NoiseA(fq * 5.1 + 0.71) * 0.12;
        float fl = NoiseA(fq + float2(-0.02, -0.03)) * 0.6 + NoiseA((fq + float2(-0.02, -0.03)) * 2.3 + 0.37) * 0.28
                 + NoiseA((fq + float2(-0.02, -0.03)) * 5.1 + 0.71) * 0.12;
        float cover = smoothstep(0.2, 0.55, (1.0 - seen) + (fn - 0.5) * 0.45);
        c *= 1.0 - smoothstep(0.0, 0.4, (1.0 - seen) + (fn - 0.5) * 0.45 - 0.15) * 0.35;   // their shadow at the edge
        fogCloud = CloudColor(saturate(0.6 + (fn - fl) * 6.0), fn);
        fogCover = cover;
        c = lerp(c, fogCloud, cover);
    }

    // The flock's shadow on the ground, down and right of it.
    c *= 1.0 - Flock(p + float2(-12.0, -17.0)) * 0.35 * sky;

    // Rain: a grey veil under the clouds.
    float veil = MapRain * (0.55 + 0.45 * NoiseA(p / 30.0 + float2(CloudTime * 0.02, CloudTime * 0.05)));
    c = lerp(c, float3(0.46, 0.50, 0.56), veil * 0.35);

    // Far is hazier.
    float haze = saturate((depth - 1.0) * 1.1) * 0.30 * MapZoom;
    c = lerp(c, lerp(float3(0.72, 0.82, 0.94), float3(0.42, 0.38, 0.52), DarkWorld), haze);

    // The night, and the doors' and windows' lights in it (none under the clouds of a place not seen yet).
    c = Night(c);

    // The places' names: small white labels, outlined (only those seen, with the fog).
    float2 lab = Label(w) * seen * MarksShow();
    c = lerp(c, float3(0.05, 0.04, 0.06), lab.y * 0.92);
    c = lerp(c, float3(1.0, 0.98, 0.92), lab.x);
    c *= Fade;

    // The game's sprites on the tilted plane (faded by the PPU already).
    float inPic = step(0.0, f.x) * step(f.x, 1.0) * step(0.0, f.y) * step(f.y, 1.0);
    float4 marks = Marks(f) * MarksShow();
    float mask = marks.a;
    c = c * (1.0 - mask) + marks.rgb;
    // the marks lie under the clouds too: those of the places not seen yet, seen through them a little
    c = lerp(c, Night(fogCloud) * Fade, fogCover * mask * 0.75);

    // The clouds: white where the sun is on them, grey blue in their folds, thin and see-through at their edges; a
    // little see-through everywhere, more over the game's marks, so they are seen under them (Link's is never lost).
    // Their relief: the thickness as a height, lit from the top left (its slope toward the sun and across).
    float cn = CloudNear();
    float2 q = eye + (p - eye) * max(cn, 0.02);
    float density = CloudLayer(q);
    float towardSun = CloudLayer(q + float2(-2.0, -2.8));
    float across = CloudLayer(q + float2(2.8, -2.0));
    float lit = saturate(0.62 + (density - towardSun) * 1.6 - abs(density - across) * 0.4);
    float3 cloud = CloudColor(lit, density);
    cloud = lerp(cloud, cloud * 0.9 + 0.1, (1.0 - density) * 0.6);   // the light through their thin edges
    cloud = lerp(cloud, float3(0.42, 0.45, 0.52), MapRain * 0.5);   // rain clouds: dark
    c = lerp(c, Night(cloud) * Fade, smoothstep(0.0, 0.5, density) * 0.82 * (1.0 - mask * 0.25) * smoothstep(0.0, 0.25, cn) * sky);

    // The flock, nearer the eye than the ground: white gulls or dark birds, seen over the clouds' thin parts.
    float bn = BirdNear();
    float flock = Flock(eye + (p - eye) * max(bn, 0.02)) * smoothstep(0.0, 0.25, bn);
    float3 bird = Hash1(EventBirdsLook.z + 3.0) < 0.4 ? float3(0.95, 0.95, 0.92) : float3(0.12, 0.11, 0.12);
    c = lerp(c, Night(bird) * Fade, flock * 0.92 * sky);

    return float4(WithStill(c, w, uv), 1.0);
}

// ---- Parchment (Effects: World map = Parchment): the same world inked on an old parchment lying on a wooden table, seen
// with the same tilt. The paper reaches a little past the world, its edges worn and browned; an ink frame around the
// world, a compass rose over its top left corner. No sky, no clouds: a lamp's light, darker toward the edges.

static const float kPaperMargin = 0.10;   // the paper past the world, a part of the world's width

// The paper's color at a point of it (the world's uv): stained and mottled, the grain of its fibres.
float3 PaperColor(float2 w)
{
    float stains = NoiseA(w * 3.1 + 0.2) * 0.6 + NoiseA(w * 7.3 + 0.6) * 0.4;
    float fibres = NoiseA(float2(w.x * 60.0, w.y * 9.0) + 0.4) * 0.5 + NoiseA(w * 41.0 + 0.8) * 0.5;
    float3 paper = lerp(float3(0.93, 0.85, 0.67), float3(0.80, 0.68, 0.48), smoothstep(0.35, 0.85, stains));
    return paper * (0.95 + fibres * 0.08);
}

// The compass rose's ink (0-1) at d from its centre, r its size: a star of four long points and four short ones,
// each half dark, in a double ring.
float CompassInk(float2 d, float r, float px)
{
    float len = length(d) / r, a = atan2(d.y, d.x);
    float main = 1.0 - abs(sin(2.0 * a));
    float minor = (1.0 - abs(cos(2.0 * a)));
    float edgeMain = pow(main, 3.0), edgeMinor = pow(minor, 3.0) * 0.6;
    float inMain = smoothstep(edgeMain + px, edgeMain - px, len);
    float inMinor = smoothstep(edgeMinor + px, edgeMinor - px, len);
    float halfDark = step(0.0, sin(4.0 * a));   // one side of each point dark
    float star = max(inMain * lerp(0.45, 1.0, halfDark), inMinor * lerp(1.0, 0.45, halfDark) * (1.0 - inMain));
    float ring = smoothstep(px * 1.5, 0.0, abs(len - 0.62)) + smoothstep(px * 1.5, 0.0, abs(len - 0.70)) * 0.7;
    float outline = smoothstep(px * 1.5, 0.0, abs(len - edgeMain)) * step(len, 1.0);
    return saturate(max(max(star * 0.85, ring * 0.8), outline));
}

float4 ParchmentPS(VertexShaderOutput input) : COLOR
{
    float2 uv = input.TextureCoordinates;
    float depth;
    float2 f;
    float2 w = ZoomedWorld(uv, MapWorld(uv, depth, f));        // the world's uv
    float2 p = w * 256.0 + 128.0;
    float2 t = w * (1.0 - 2.0 * WorldMargin) + WorldMargin;
    float px = max(fwidth(w.x), fwidth(w.y));                   // a screen pixel, in the world's uv

    // The table: dark wood, its grain running across.
    float2 g = float2(p.x / 140.0, p.y / 9.0);
    float grain = NoiseA(g + NoiseA(g * 0.3) * 0.6) * 0.7 + NoiseA(float2(p.x / 30.0, p.y / 2.5)) * 0.3;
    float3 table = lerp(float3(0.17, 0.09, 0.05), float3(0.36, 0.21, 0.11), grain);

    // The paper's edge: its border worn ragged, browned and darker toward it.
    float inPaper = min(min(w.x, 1.0 - w.x), min(w.y, 1.0 - w.y)) + kPaperMargin;   // > 0 on the paper
    inPaper += (NoiseA(w * 6.0 + 0.1) * 0.65 + NoiseA(w * 27.0 + 0.5) * 0.35 - 0.5) * 0.022;
    float paperA = smoothstep(-px, px, inPaper);
    float3 paper = PaperColor(w);
    paper = lerp(paper * float3(0.55, 0.36, 0.20), paper, smoothstep(0.0, 0.018, inPaper));   // the burnt rim
    paper *= lerp(0.80, 1.0, smoothstep(0.0, 0.08, inPaper));                                  // aged toward it

    // The world inked on it: the paper shows through, its colors softened toward sepia.
    float inWorld = step(0.0, w.x) * step(w.x, 1.0) * step(0.0, w.y) * step(w.y, 1.0);
    float3 land = WorldAt(saturate(t)).rgb;
    float lum = dot(land, float3(0.30, 0.59, 0.11));
    float3 inked = lerp(land, lum * float3(1.10, 0.95, 0.72), 0.30) * (paper / float3(0.93, 0.85, 0.67)) * 1.02;
    float3 c = lerp(paper, inked, inWorld * 0.97 * Explored(w, p));   // (the places not seen yet: not drawn)

    // The places' names, inked (only those seen, with the fog).
    float2 lab = Label(w) * Explored(w, p) * MarksShow();
    c = lerp(c, paper * 1.06, lab.y * 0.6);   // the paper bare round the letters: they read over the map's colors
    c = lerp(c, float3(0.14, 0.07, 0.03), lab.x * 0.97);

    // The ink frame around the world: a fine line, then a stronger one.
    float beyond = max(max(-w.x, w.x - 1.0), max(-w.y, w.y - 1.0));
    float3 ink = float3(0.22, 0.14, 0.09);
    float frame = smoothstep(px, 0.0, abs(beyond - 0.006) - 0.0012) * 0.8 + smoothstep(px, 0.0, abs(beyond - 0.016) - 0.0030);
    c = lerp(c, ink, saturate(frame) * step(0.0, beyond + 0.0005));

    // The compass rose in the paper's top left corner, on a pale disc, its north point red.
    float2 rc = float2(-0.035, -0.035);
    const float rr = 0.06;
    float dr = length(w - rc) / rr;
    c = lerp(c, paper * 1.1, (1.0 - smoothstep(0.96, 1.04, dr)) * 0.75);
    c = lerp(c, ink, (1.0 - smoothstep(0.0, px / rr * 1.6, abs(dr - 1.0))) * 0.9);
    float rose = CompassInk(w - rc, rr * 0.92, px / rr * 1.5);
    float north = step(abs(atan2(w.x - rc.x, -(w.y - rc.y))), 0.4) * step(dr, 1.0);
    c = lerp(c, lerp(float3(0.12, 0.07, 0.04), float3(0.72, 0.10, 0.06), north), rose);

    // The paper on the table, its shadow on the wood (down and right, the lamp up and left).
    float shadowIn = min(min(w.x - 0.012, 1.0 - w.x + 0.012), min(w.y - 0.018, 1.0 - w.y + 0.018)) + kPaperMargin;
    table *= lerp(1.0, 0.45, smoothstep(-0.025, 0.0, shadowIn));
    c = lerp(table, c, paperA);

    // The lamp's light: warm, darker toward the screen's edges.
    float2 v = uv - float2(0.45, 0.40);
    c *= lerp(1.05, 0.62, saturate(dot(v, v) * 1.6)) * float3(1.02, 0.99, 0.94);
    c *= Fade;

    // The game's sprites on the paper.
    float inPic = step(0.0, f.x) * step(f.x, 1.0) * step(0.0, f.y) * step(f.y, 1.0);
    float4 marks = Marks(f) * MarksShow();
    float mask = marks.a;
    c = c * (1.0 - mask) + marks.rgb;

    return float4(WithStill(c, w, uv), 1.0);
}

technique Parchment { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL ParchmentPS(); } };
technique SpriteColors { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL SpriteColorsPS(); } };
technique SpriteMask { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL SpriteMaskPS(); } };
technique WorldMap { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL WorldMapPS(); } };
