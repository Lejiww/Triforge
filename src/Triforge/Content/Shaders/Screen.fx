// Post-processing of the game picture (options: Shader). One technique per effect; the game texture is drawn
// with SpriteBatch, so only pixel shaders are given (SpriteBatch keeps its own vertex shader).
//   SourceSize  = the picture in Super Nintendo pixels (scanlines, LCD grid follow those)
//   TextureSize = the texture in texels (bigger than SourceSize with the HD world map)
//   OutputSize  = the picture's size on screen in pixels

#if OPENGL
#define PS_SHADERMODEL ps_3_0
#define VS_SHADERMODEL vs_3_0
#else
#define PS_SHADERMODEL ps_4_0_level_9_3
#define VS_SHADERMODEL vs_4_0_level_9_3
#endif

Texture2D SpriteTexture;
sampler2D SpriteTextureSampler : register(s0) = sampler_state
{
    Texture = <SpriteTexture>;
};

float2 SourceSize;
float2 TextureSize;
float2 OutputSize;
float Filtered;   // 1 when the input already went through a Filter pass (picture-sized, smooth)

struct VertexShaderOutput
{
    float4 Position : SV_POSITION;
    float4 Color : COLOR0;
    float2 TextureCoordinates : TEXCOORD0;
};

// Sharp bilinear: each texel stays a solid square, only the one-screen-pixel seam between two texels is blended
// (no uneven pixel sizes at a fractional scale, no blur).
float3 SharpSample(float2 uv)
{
    float2 texel = uv * TextureSize;
    float2 scale = max(floor(OutputSize / TextureSize), float2(1.0, 1.0));
    float2 texelFloored = floor(texel);
    float2 s = frac(texel);
    float2 regionRange = 0.5 - 0.5 / scale;
    float2 centerDist = s - 0.5;
    float2 f = (centerDist - clamp(centerDist, -regionRange, regionRange)) * scale + 0.5;
    return tex2D(SpriteTextureSampler, (texelFloored + f) / TextureSize).rgb;
}

float4 SharpPS(VertexShaderOutput input) : COLOR
{
    return float4(SharpSample(input.TextureCoordinates), 1.0);
}

// Scanlines: each Super Nintendo line is lit in its middle and dark at its edges, brightened to keep the level.
float4 ScanlinesPS(VertexShaderOutput input) : COLOR
{
    float2 uv = input.TextureCoordinates;
    float3 c = SharpSample(uv);
    float y = frac(uv.y * SourceSize.y) - 0.5;
    float beam = exp(-y * y * 12.0);
    c *= lerp(0.45, 1.0, beam) * 1.2;
    return float4(c, 1.0);
}

// CRT: curved glass, Gaussian beam per line (wider on bright colors), aperture grille, soft glow, vignette.
float4 CrtPS(VertexShaderOutput input) : COLOR
{
    float2 uv = input.TextureCoordinates * 2.0 - 1.0;
    uv *= 1.0 + (uv.yx * uv.yx) * float2(0.030, 0.042);
    float2 border = abs(uv);
    if (border.x > 1.0 || border.y > 1.0)
        return float4(0.0, 0.0, 0.0, 1.0);
    uv = uv * 0.5 + 0.5;

    // Horizontal: smooth between Super Nintendo pixels; vertical: sample the line centre.
    float lineY = (floor(uv.y * SourceSize.y) + 0.5) / SourceSize.y;
    float3 c = tex2D(SpriteTextureSampler, float2(uv.x, lineY)).rgb;
    float3 next = tex2D(SpriteTextureSampler, float2(uv.x, lineY + 1.0 / SourceSize.y)).rgb;
    float3 prev = tex2D(SpriteTextureSampler, float2(uv.x, lineY - 1.0 / SourceSize.y)).rgb;
    c = pow(c, 2.2);
    next = pow(next, 2.2);
    prev = pow(prev, 2.2);

    float dy = frac(uv.y * SourceSize.y) - 0.5;
    float lum = dot(c, float3(0.299, 0.587, 0.114));
    float width = lerp(0.28, 0.42, lum);
    float3 col = c * exp(-dy * dy / (2.0 * width * width));
    col += next * exp(-(dy - 1.0) * (dy - 1.0) / (2.0 * width * width)) * 0.6;
    col += prev * exp(-(dy + 1.0) * (dy + 1.0) / (2.0 * width * width)) * 0.6;

    // Aperture grille over screen pixels (red, green, blue stripes).
    float stripe = fmod(floor(input.TextureCoordinates.x * OutputSize.x), 3.0);
    float3 mask = float3(0.75, 0.75, 0.75);
    if (stripe < 1.0) mask.r = 1.0;
    else if (stripe < 2.0) mask.g = 1.0;
    else mask.b = 1.0;
    col *= mask;

    // Glow and vignette.
    col += pow(c, 1.5) * 0.08;
    float2 v = uv * (1.0 - uv.yx);
    col *= pow(saturate(v.x * v.y * 15.0), 0.18);

    col = pow(col * 1.45, 1.0 / 2.2);
    return float4(saturate(col), 1.0);
}

// LCD: a thin dark grid between the Super Nintendo pixels and slightly softer colors, like a handheld screen.
// The lines are anti-aliased (coverage of the screen pixel) so they keep the same weight at any scale.
float4 LcdPS(VertexShaderOutput input) : COLOR
{
    float2 uv = input.TextureCoordinates;
    float2 cell = (floor(uv * SourceSize) + 0.5) / SourceSize;
    float3 c = tex2D(SpriteTextureSampler, Filtered > 0.5 ? uv : cell).rgb;   // keep a filter's detail
    float2 pixelsPerCell = OutputSize / SourceSize;
    float2 f = frac(uv * SourceSize) * pixelsPerCell;           // position inside the cell, in screen pixels
    float2 d = min(f, pixelsPerCell - f);                       // distance to the nearest cell edge
    float lineW = max(pixelsPerCell.x * 0.07, 0.5);             // half width of a grid line
    float2 cover = saturate(lineW + 0.5 - d);                   // how much of this screen pixel the line covers
    float grid = 1.0 - 0.3 * max(cover.x, cover.y);
    c = lerp(c, float3(0.85, 0.88, 0.80) * dot(c, float3(0.33, 0.34, 0.33)), 0.08);
    return float4(c * grid * 1.08, 1.0);
}

// ---------------------------------------------------------------- ZSNES style filters

// Plain bilinear interpolation (ZSNES "Interpolation").
float4 SmoothPS(VertexShaderOutput input) : COLOR
{
    return float4(tex2D(SpriteTextureSampler, input.TextureCoordinates).rgb, 1.0);
}

// Neighbour of the texel at base (texel centre), dx / dy in texels.
float3 Nb(float2 base, float dx, float dy)
{
    return tex2D(SpriteTextureSampler, (base + float2(dx, dy)) / TextureSize).rgb;
}

bool Eq(float3 a, float3 b) { return dot(abs(a - b), float3(1.0, 1.0, 1.0)) < 0.02; }
float3 Mix2(float3 a, float3 b) { return (a + b) * 0.5; }
float3 Mix4(float3 a, float3 b, float3 c, float3 d) { return (a + b + c + d) * 0.25; }

// The 2x2 output block a screen pixel falls in: base = texel centre, q = (0 or 1, 0 or 1).
void Quad(float2 uv, out float2 base, out float2 q)
{
    float2 t = uv * TextureSize;
    base = floor(t) + 0.5;
    q = step(0.5, frac(t));
}

float3 Pick(float2 q, float3 tl, float3 tr, float3 bl, float3 br)
{
    return q.y < 0.5 ? (q.x < 0.5 ? tl : tr) : (q.x < 0.5 ? bl : br);
}

// Eagle: a corner takes the diagonal neighbour's color when the three neighbours around that corner agree.
float4 EaglePS(VertexShaderOutput input) : COLOR
{
    float2 b, q;
    Quad(input.TextureCoordinates, b, q);
    float3 c = Nb(b, 0, 0);
    float3 n = Nb(b, 0, -1), s = Nb(b, 0, 1), w = Nb(b, -1, 0), e = Nb(b, 1, 0);
    float3 nw = Nb(b, -1, -1), ne = Nb(b, 1, -1), sw = Nb(b, -1, 1), se = Nb(b, 1, 1);
    float3 tl = Eq(n, w) && Eq(n, nw) ? nw : c;
    float3 tr = Eq(n, e) && Eq(n, ne) ? ne : c;
    float3 bl = Eq(s, w) && Eq(s, sw) ? sw : c;
    float3 br = Eq(s, e) && Eq(s, se) ? se : c;
    return float4(Pick(q, tl, tr, bl, br), 1.0);
}

// Scale2x (AdvMAME2x / EPX).
float4 Scale2xPS(VertexShaderOutput input) : COLOR
{
    float2 b, q;
    Quad(input.TextureCoordinates, b, q);
    float3 p = Nb(b, 0, 0), a = Nb(b, 0, -1), r = Nb(b, 1, 0), l = Nb(b, -1, 0), d = Nb(b, 0, 1);
    float3 tl = Eq(l, a) && !Eq(l, d) && !Eq(a, r) ? a : p;
    float3 tr = Eq(a, r) && !Eq(a, l) && !Eq(r, d) ? r : p;
    float3 bl = Eq(d, l) && !Eq(d, r) && !Eq(l, a) ? l : p;
    float3 br = Eq(r, d) && !Eq(r, a) && !Eq(d, l) ? d : p;
    return float4(Pick(q, tl, tr, bl, br), 1.0);
}

int Result(float3 a, float3 b, float3 c, float3 d)
{
    int x = 0, y = 0, r = 0;
    if (Eq(a, c)) x++; else if (Eq(b, c)) y++;
    if (Eq(a, d)) x++; else if (Eq(b, d)) y++;
    if (x <= 1) r++;
    if (y <= 1) r--;
    return r;
}

// 2xSaI (Kreed). Neighbourhood:   I E F J / G A B K / H C D L / M N O P   (A = this texel)
float4 SaiPS(VertexShaderOutput input) : COLOR
{
    float2 b, q;
    Quad(input.TextureCoordinates, b, q);
    float3 I = Nb(b, -1, -1), E = Nb(b, 0, -1), F = Nb(b, 1, -1), J = Nb(b, 2, -1);
    float3 G = Nb(b, -1, 0), A = Nb(b, 0, 0), B = Nb(b, 1, 0), K = Nb(b, 2, 0);
    float3 H = Nb(b, -1, 1), C = Nb(b, 0, 1), D = Nb(b, 1, 1), L = Nb(b, 2, 1);
    float3 M = Nb(b, -1, 2), N = Nb(b, 0, 2), O = Nb(b, 1, 2);
    float3 right, below, diag;
    if (Eq(A, D) && !Eq(B, C))
    {
        right = (Eq(A, E) && Eq(B, L)) || (Eq(A, C) && Eq(A, F) && !Eq(B, E) && Eq(B, J)) ? A : Mix2(A, B);
        below = (Eq(A, G) && Eq(C, O)) || (Eq(A, B) && Eq(A, H) && !Eq(G, C) && Eq(C, M)) ? A : Mix2(A, C);
        diag = A;
    }
    else if (Eq(B, C) && !Eq(A, D))
    {
        right = (Eq(B, F) && Eq(A, H)) || (Eq(B, E) && Eq(B, D) && !Eq(A, F) && Eq(A, I)) ? B : Mix2(A, B);
        below = (Eq(C, H) && Eq(A, F)) || (Eq(C, G) && Eq(C, D) && !Eq(A, H) && Eq(A, I)) ? C : Mix2(A, C);
        diag = B;
    }
    else if (Eq(A, D) && Eq(B, C))
    {
        if (Eq(A, B))
        {
            right = A; below = A; diag = A;
        }
        else
        {
            right = Mix2(A, B);
            below = Mix2(A, C);
            int r = Result(A, B, G, E) - Result(B, A, K, F) - Result(B, A, H, N) + Result(A, B, L, O);
            diag = r > 0 ? A : r < 0 ? B : Mix4(A, B, C, D);
        }
    }
    else
    {
        diag = Mix4(A, B, C, D);
        if (Eq(A, C) && Eq(A, F) && !Eq(B, E) && Eq(B, J)) right = A;
        else if (Eq(B, E) && Eq(B, D) && !Eq(A, F) && Eq(A, I)) right = B;
        else right = Mix2(A, B);
        if (Eq(A, B) && Eq(A, H) && !Eq(G, C) && Eq(C, M)) below = A;
        else if (Eq(C, G) && Eq(C, D) && !Eq(A, H) && Eq(A, I)) below = C;
        else below = Mix2(A, C);
    }
    return float4(Pick(q, A, right, below, diag), 1.0);
}

// Super 2xSaI and Super Eagle (Kreed) share this neighbourhood (5 = this texel):
//   B0 B1 B2 B3 /  4  5  6 S2 /  1  2  3 S1 / A0 A1 A2 A3
float4 Super2xSaiPS(VertexShaderOutput input) : COLOR
{
    float2 b, q;
    Quad(input.TextureCoordinates, b, q);
    float3 cB0 = Nb(b, -1, -1), cB1 = Nb(b, 0, -1), cB2 = Nb(b, 1, -1), cB3 = Nb(b, 2, -1);
    float3 c4 = Nb(b, -1, 0), c5 = Nb(b, 0, 0), c6 = Nb(b, 1, 0), cS2 = Nb(b, 2, 0);
    float3 c1 = Nb(b, -1, 1), c2 = Nb(b, 0, 1), c3 = Nb(b, 1, 1), cS1 = Nb(b, 2, 1);
    float3 cA0 = Nb(b, -1, 2), cA1 = Nb(b, 0, 2), cA2 = Nb(b, 1, 2), cA3 = Nb(b, 2, 2);
    float3 p1a, p1b, p2a, p2b;
    if (Eq(c2, c6) && !Eq(c5, c3))
        p2b = p1b = c2;
    else if (Eq(c5, c3) && !Eq(c2, c6))
        p2b = p1b = c5;
    else if (Eq(c5, c3) && Eq(c2, c6))
    {
        int r = Result(c6, c5, c1, cA1) + Result(c6, c5, c4, cB1) + Result(c6, c5, cA2, cS1) + Result(c6, c5, cB2, cS2);
        p2b = p1b = r > 0 ? c6 : r < 0 ? c5 : Mix2(c5, c6);
    }
    else
    {
        if (Eq(c6, c3) && Eq(c3, cA1) && !Eq(c2, cA2) && !Eq(c3, cA0)) p2b = Mix4(c3, c3, c3, c2);
        else if (Eq(c5, c2) && Eq(c2, cA2) && !Eq(cA1, c3) && !Eq(c2, cA3)) p2b = Mix4(c2, c2, c2, c3);
        else p2b = Mix2(c2, c3);
        if (Eq(c6, c3) && Eq(c6, cB1) && !Eq(c5, cB2) && !Eq(c6, cB0)) p1b = Mix4(c6, c6, c6, c5);
        else if (Eq(c5, c2) && Eq(c5, cB2) && !Eq(cB1, c6) && !Eq(c5, cB3)) p1b = Mix4(c6, c5, c5, c5);
        else p1b = Mix2(c5, c6);
    }
    if (Eq(c5, c3) && !Eq(c2, c6) && Eq(c4, c5) && !Eq(c5, cA2)) p2a = Mix2(c2, c5);
    else if (Eq(c5, c1) && Eq(c6, c5) && !Eq(c4, c2) && !Eq(c5, cA0)) p2a = Mix2(c2, c5);
    else p2a = c2;
    if (Eq(c2, c6) && !Eq(c5, c3) && Eq(c1, c2) && !Eq(c2, cB2)) p1a = Mix2(c2, c5);
    else if (Eq(c4, c2) && Eq(c3, c2) && !Eq(c1, c5) && !Eq(c2, cB0)) p1a = Mix2(c2, c5);
    else p1a = c5;
    return float4(Pick(q, p1a, p1b, p2a, p2b), 1.0);
}

float4 SuperEaglePS(VertexShaderOutput input) : COLOR
{
    float2 b, q;
    Quad(input.TextureCoordinates, b, q);
    float3 cB1 = Nb(b, 0, -1), cB2 = Nb(b, 1, -1);
    float3 c4 = Nb(b, -1, 0), c5 = Nb(b, 0, 0), c6 = Nb(b, 1, 0), cS2 = Nb(b, 2, 0);
    float3 c1 = Nb(b, -1, 1), c2 = Nb(b, 0, 1), c3 = Nb(b, 1, 1), cS1 = Nb(b, 2, 1);
    float3 cA1 = Nb(b, 0, 2), cA2 = Nb(b, 1, 2);
    float3 p1a, p1b, p2a, p2b;
    if (Eq(c2, c6) && !Eq(c5, c3))
    {
        p1b = p2a = c2;
        p1a = Eq(c1, c2) || Eq(c6, cB2) ? Mix4(c2, c2, c2, c5) : Mix2(c5, c6);
        p2b = Eq(c6, cS2) || Eq(c2, cA1) ? Mix4(c2, c2, c2, c3) : Mix2(c2, c3);
    }
    else if (Eq(c5, c3) && !Eq(c2, c6))
    {
        p2b = p1a = c5;
        p1b = Eq(cB1, c5) || Eq(c3, cS1) ? Mix4(c5, c5, c5, c6) : Mix2(c5, c6);
        p2a = Eq(c3, cA2) || Eq(c4, c5) ? Mix4(c5, c5, c5, c2) : Mix2(c2, c3);
    }
    else if (Eq(c5, c3) && Eq(c2, c6))
    {
        int r = Result(c6, c5, c1, cA1) + Result(c6, c5, c4, cB1) + Result(c6, c5, cA2, cS1) + Result(c6, c5, cB2, cS2);
        if (r > 0) { p1b = c2; p2a = c2; p1a = Mix2(c5, c6); p2b = p1a; }
        else if (r < 0) { p2b = c5; p1a = c5; p1b = Mix2(c5, c6); p2a = p1b; }
        else { p2b = c5; p1a = c5; p1b = c2; p2a = c2; }
    }
    else
    {
        p2b = Mix4(c3, c3, c3, Mix2(c2, c6));
        p1a = Mix4(c5, c5, c5, Mix2(c2, c6));
        p2a = Mix4(c2, c2, c2, Mix2(c5, c3));
        p1b = Mix4(c6, c6, c6, Mix2(c5, c3));
    }
    return float4(Pick(q, p1a, p1b, p2a, p2b), 1.0);
}

// ScaleHQ 2x (guest): edge-directed smoothing, close to the hq2x of ZSNES.
float4 HqPS(VertexShaderOutput input) : COLOR
{
    const float mx = 0.325, k = -0.250, maxW = 0.25, minW = -0.05, lumAdd = 0.25;
    const float3 dt = float3(1.0, 1.0, 1.0);
    float2 uv = input.TextureCoordinates;
    float2 o = 0.5 / TextureSize;
    float3 c00 = tex2D(SpriteTextureSampler, uv + float2(-o.x, -o.y)).rgb;
    float3 c10 = tex2D(SpriteTextureSampler, uv + float2(0, -o.y)).rgb;
    float3 c20 = tex2D(SpriteTextureSampler, uv + float2(o.x, -o.y)).rgb;
    float3 c01 = tex2D(SpriteTextureSampler, uv + float2(-o.x, 0)).rgb;
    float3 c11 = tex2D(SpriteTextureSampler, uv).rgb;
    float3 c21 = tex2D(SpriteTextureSampler, uv + float2(o.x, 0)).rgb;
    float3 c02 = tex2D(SpriteTextureSampler, uv + float2(-o.x, o.y)).rgb;
    float3 c12 = tex2D(SpriteTextureSampler, uv + float2(0, o.y)).rgb;
    float3 c22 = tex2D(SpriteTextureSampler, uv + float2(o.x, o.y)).rgb;

    float md1 = dot(abs(c00 - c22), dt);
    float md2 = dot(abs(c02 - c20), dt);
    float w1 = dot(abs(c22 - c11), dt) * md2;
    float w2 = dot(abs(c02 - c11), dt) * md1;
    float w3 = dot(abs(c00 - c11), dt) * md2;
    float w4 = dot(abs(c20 - c11), dt) * md1;
    float t1 = w1 + w3, t2 = w2 + w4;
    float ww = max(t1, t2) + 0.0001;
    c11 = (w1 * c00 + w2 * c20 + w3 * c22 + w4 * c02 + ww * c11) / (t1 + t2 + ww);

    float lc1 = k / (0.12 * dot(c10 + c12 + c11, dt) + lumAdd);
    float lc2 = k / (0.12 * dot(c01 + c21 + c11, dt) + lumAdd);
    w1 = clamp(lc1 * dot(abs(c11 - c10), dt) + mx, minW, maxW);
    w2 = clamp(lc2 * dot(abs(c11 - c21), dt) + mx, minW, maxW);
    w3 = clamp(lc1 * dot(abs(c11 - c12), dt) + mx, minW, maxW);
    w4 = clamp(lc2 * dot(abs(c11 - c01), dt) + mx, minW, maxW);
    return float4(w1 * c10 + w2 * c21 + w3 * c12 + w4 * c01 + (1.0 - w1 - w2 - w3 - w4) * c11, 1.0);
}

// NTSC: composite video look. Brightness (Y) stays sharp, color (I, Q) bleeds over a few pixels sideways, with a
// light dot crawl, like a Super Nintendo on a television through the composite cable.
float3 ToYiq(float3 c)
{
    return float3(dot(c, float3(0.299, 0.587, 0.114)), dot(c, float3(0.596, -0.274, -0.322)), dot(c, float3(0.211, -0.523, 0.312)));
}

float4 NtscPS(VertexShaderOutput input) : COLOR
{
    float2 uv = input.TextureCoordinates;
    float px = 1.0 / SourceSize.x;   // one Super Nintendo pixel, whatever the size of the input
    float2 iq = float2(0, 0);
    float total = 0.0;
    for (int i = -3; i <= 3; i++)
    {
        float wc = exp(-i * i / 4.5);
        iq += ToYiq(tex2D(SpriteTextureSampler, uv + float2(i * px, 0)).rgb).yz * wc;
        total += wc;
    }
    iq /= total;
    float y = ToYiq(tex2D(SpriteTextureSampler, uv).rgb).x * 0.8
            + (ToYiq(tex2D(SpriteTextureSampler, uv - float2(px, 0)).rgb).x
             + ToYiq(tex2D(SpriteTextureSampler, uv + float2(px, 0)).rgb).x) * 0.1;
    y += sin((floor(uv.x * SourceSize.x) + floor(uv.y * SourceSize.y)) * 3.14159 * 0.66) * 0.1 * length(iq);
    float3 rgb = float3(y + 0.956 * iq.x + 0.621 * iq.y,
                        y - 0.272 * iq.x - 0.647 * iq.y,
                        y - 1.106 * iq.x + 1.703 * iq.y);
    return float4(saturate(rgb), 1.0);
}

// ---------------------------------------------------------------- Enhancements

// Shared by the enhancement passes: NoiseTexture = one 256x256 tile (Presentation.Hd.EnhNoise) with a one-texel border,
// R, G = slope of the waves, B = their height, A = cloud density. Wrapped here so the filtering stays seamless.
Texture2D NoiseTexture;
sampler2D NoiseSampler : register(s2) = sampler_state { Texture = <NoiseTexture>; };
float4 NoiseTex(float2 p) { return tex2D(NoiseSampler, (frac(p) * 256.0 + 1.0) / 258.0); }
float Time;
float CloudTime;      // the clouds' own clock: Time scaled by the wind (Modding.Sky.Wind)
float CloudCover;     // a mod's cloud cover 0-1 (Modding.Sky.CloudCover), < 0: the engine's own
float2 WorldOrigin;   // world position of the picture's top-left pixel, in Super Nintendo pixels
float Outdoors, DarkWorld, Raining, RainFalls;   // RainFalls: the drops themselves (not under cover)

// A hash without sin (Dave Hoskins' hash12, MIT): sin of large world coordinates lost its precision on the GPU, two
// cells sharing an edge then drew different values there and the noises showed straight-edged rectangles (the lake mist).
float Hash(float2 p)
{
    p = p - floor(p / 4096.0) * 4096.0;
    float3 p3 = frac(float3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}
float Noise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y);
}
float Fbm(float2 p) { return Noise(p) * 0.55 + Noise(p * 2.1 + 3.7) * 0.3 + Noise(p * 4.3 + 7.1) * 0.15; }

// The rain hitting the ground (0-1 to add): in each world cell (12 x 10 pixels) a drop splashes now and then, each
// time somewhere else in it - a bright point, then a small ring spreading flat on the ground and fading.
// amount 0-1: how hard it rains (more cells splash).
float RainSplash(float2 wp, float t, float amount)
{
    float2 size = float2(12.0, 10.0);
    float2 cell = floor(wp / size);
    if (Hash(cell + 17.0) > 0.20 + 0.60 * amount)
        return 0.0;
    float period = 0.45 + Hash(cell + 3.0) * 0.45;
    float cycle = t / period + Hash(cell + 9.0);
    float k = frac(cycle) / 0.30;   // 0-1 while the splash lasts, then nothing until the next drop
    if (k > 1.0)
        return 0.0;
    float n = floor(cycle);
    float2 centre = (cell + 0.2 + 0.6 * float2(Hash(cell + n * 1.37 + 5.0), Hash(cell + n * 2.11 + 7.0))) * size;
    float d = length((wp - centre) * float2(1.0, 2.0));   // flat: half as tall as wide
    float r = 0.5 + k * 2.8;
    float ring = 1.0 - smoothstep(0.0, 0.8, abs(d - r));
    float spot = (1.0 - smoothstep(0.0, 1.0, d)) * (1.0 - smoothstep(0.0, 0.3, k));
    return max(ring * (1.0 - k), spot);
}

// Cloud density over a world position (Super Nintendo pixels): two layers drifting with the wind at different
// speeds, so the clouds slowly change shape. More of the sky is covered in the rain and in the Dark World. The
// shadows on the ground and the clouds mirrored in the water both come from here.
// CloudField: the noise (x) and the level where the clouds begin (y). A third, smaller layer frays their edges.
float2 CloudField(float2 wp)
{
    float2 p = wp - float2(7.0, 3.0) * CloudTime;
    float2 q = wp - float2(9.5, 2.0) * CloudTime;
    // The first layer gives the shapes (a few clouds per screen), the second one, slower to match, reshapes them.
    float a = NoiseTex(p / 560.0).a;
    float b = NoiseTex(float2(q.x * 0.8 - q.y * 0.6, q.x * 0.6 + q.y * 0.8) / 380.0 + 0.37).a;
    float e = NoiseTex((wp - float2(8.0, 2.5) * CloudTime) / 150.0 + 0.61).a;
    float n = a + (b - 0.5) * 0.3 + (e - 0.5) * 0.11;
    // a mod's cover: 0 a clear sky, no cloud at all; up to 0.9 more and more clouds; 1 overcast, no gap left (the
    // noise never goes below -0.25: the whole sky is cloud)
    float cover = CloudCover >= 0.0 ? (CloudCover < 0.001 ? 2.0 : CloudCover <= 0.9 ? lerp(0.78, 0.22, CloudCover)
                                                                                  : lerp(0.276, -0.25, (CloudCover - 0.9) * 10.0))
                                     : Raining > 0.5 ? 0.36 : DarkWorld > 0.5 ? 0.48 : 0.51;
    return float2(n, cover);
}
// Clouds with clear, frayed edges (shadows, mirrored clouds, the moon)...
float CloudDensity(float2 wp)
{
    float2 f = CloudField(wp);
    return smoothstep(f.y, f.y + 0.07, f.x);
}
// ...and their soft halo (the shadows' penumbra).
float CloudSoft(float2 wp)
{
    float2 f = CloudField(wp);
    return smoothstep(f.y - 0.08, f.y + 0.18, f.x);
}

// Water (the maps of Shaders/HdPrep.fx, at the picture's size): EnhTexture = the water's info (R: 1 deep water, 0.6
// shallow, 0 not water; G: shore fade, 0 at the shore, 1 a few pixels in; B: distance from the shore, 1 at 48 pixels or
// more), ReflectionTexture = the characters mirrored under their feet (alpha = strength), TintTexture = the water's
// own color around each pixel (the picture's water averaged wide: the HD surface's color, alpha 1 where known). Waves
// come from the noise tile, three layers moving in different directions, sampled per screen pixel so they stay
// smooth at any size.
Texture2D EnhTexture;
sampler2D EnhSampler : register(s1) = sampler_state { Texture = <EnhTexture>; };
Texture2D ReflectionTexture;
sampler2D ReflectionSampler : register(s3) = sampler_state { Texture = <ReflectionTexture>; };
Texture2D TintTexture;
sampler2D TintSampler : register(s4) = sampler_state { Texture = <TintTexture>; };
float4 Mask(float2 uv) { return tex2D(EnhSampler, uv); }
float4 Reflection(float2 uv) { return tex2D(ReflectionSampler, uv); }
float4 WaterTint(float2 uv) { return tex2D(TintSampler, uv); }
float ReflectionStrength, SkyStrength, GlintStrength, CausticStrength, SurfaceHd, FoamStrength, MistStrength;

// The input picture at uv: as it is when a filter already ran, else pixel squares (sharp bilinear keeps them
// square while the waves move them by fractions of a pixel).
// Fade = the game's screen brightness (0 black .. 1): the passes work on the picture at full brightness (the input
// divided by it) and give it back faded (*Pass below), so their light, mist, glints... fade to black with the game.
float Fade;

float3 BaseColor(float2 uv)
{
    return (Filtered > 0.5 ? tex2D(SpriteTextureSampler, uv).rgb : SharpSample(uv)) / max(Fade, 1.0 / 15.0);
}

// White = how far the game is taking the picture to white (the mirror's passage, a flash; 0 .. 1): what a pass adds leaves
// with the picture under it. Its result c at uv, over the picture it was given.
float White;
float4 PassColor(float3 c, float2 uv) { return float4(lerp(c, BaseColor(uv), White) * Fade, 1.0); }

// 1 while the game's spotlight closes on a door or opens past it: the black around it stays black, whatever light, rain or
// mist there is in the picture behind (Lights, Atmosphere and Grade).
float Spotlight;
bool PastSpotlight(float3 c) { return Spotlight > 0.5 && dot(c, float3(1.0, 1.0, 1.0)) < 0.012; }

// Water mask of the Super Nintendo pixel under uv (no blending: only water pixels are ever touched or pulled in).
float MaskAt(float2 uv)
{
    return Mask((floor(uv * SourceSize) + 0.5) / SourceSize).r;
}

// Slope of the water surface at a world position (x, y), about -1 .. 1.
float2 WaveSlope(float2 wp, float t)
{
    float2 n1 = NoiseTex((wp + float2(5.0, 2.0) * t) / 520.0).rg * 2.0 - 1.0;
    float2 q = float2(wp.x * 0.6 - wp.y * 0.8, wp.x * 0.8 + wp.y * 0.6);
    float2 g = NoiseTex((q - float2(4.0, -3.0) * t) / 330.0 + 0.5).rg * 2.0 - 1.0;
    float2 n2 = float2(g.x * 0.6 + g.y * 0.8, -g.x * 0.8 + g.y * 0.6);
    float2 n3 = NoiseTex((wp + float2(3.0, -6.0) * t) / 190.0 + 0.25).rg * 2.0 - 1.0;
    float2 n = n1 * 0.5 + n2 * 0.35 + n3 * 0.2;
    if (RainFalls > 0.5)   // rings from the drops (not under cover)
    {
        // Rain: rings spreading from a drop in each cell, one after another.
        float2 cellPos = wp / 14.0;
        float2 id = floor(cellPos);
        float phase = frac(t * 0.9 + Hash(id));
        float2 dv = frac(cellPos) - 0.5 - (float2(Hash(id + 3.1), Hash(id + 7.7)) - 0.5) * 0.5;
        float dist = length(dv);
        float k = (dist - phase * 0.5) * 10.0;
        n += dv / max(dist, 0.001) * sin(k * 4.0) * exp(-k * k) * (1.0 - phase) * 0.9;
    }
    return n;
}

// The HD surface's small waves (a few dozen pixels), over the big ones of WaveSlope: two layers crossing.
float2 FineSlope(float2 wp, float t)
{
    float2 a = NoiseTex((wp + float2(9.0, 4.0) * t) / 96.0 + 0.13).rg * 2.0 - 1.0;
    float2 q = float2(wp.x * 0.8 + wp.y * 0.6, -wp.x * 0.6 + wp.y * 0.8);
    float2 b = NoiseTex((q - float2(7.0, -5.0) * t) / 54.0 + 0.71).rg * 2.0 - 1.0;
    b = float2(b.x * 0.8 - b.y * 0.6, b.x * 0.6 + b.y * 0.8);
    return a * 0.6 + b * 0.4;
}

float NightLevel;   // the night (0 day, 1 night: a mod's darkness), for the moon on the water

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

// The moon behind the clouds. Moonlight (0-1) at a world position: where the clouds part.
float Moonlight(float2 wp)
{
    return 1.0 - CloudDensity(wp);
}

// The moon mirrored in the water: far away like the sky (it slides slower than the land), one per stretch of the
// world, broken up by the waves and the rain, dimmed when a cloud passes in front of it.
float MoonMirrored(float2 wp, float2 n)
{
    float2 sp = wp - WorldOrigin * 0.45 + n * 6.0;
    float2 cell = float2(560.0, 470.0);
    float2 id = floor(sp / cell);
    float2 d = sp - (id + 0.5) * cell;
    float r2 = dot(d * float2(1.0, 1.35), d * float2(1.0, 1.35));   // a little flattened, as on water
    float disc = smoothstep(110.0, 50.0, r2), halo = exp(-r2 / 1100.0);
    float veil = 1.0 - CloudDensity((id + 0.5) * cell + float2(Time * 2.0, 0.0)) * 0.4;   // a cloud before it
    return (disc * 0.70 + halo * 0.30) * veil;
}

float4 WaterPSFull(VertexShaderOutput input)
{
    float2 uv = input.TextureCoordinates;
    float3 baseColor = BaseColor(uv);
    float depth = MaskAt(uv);
    if (depth < 0.02)
        return float4(baseColor, 1.0);
    float shore = Mask(uv).g;

    float2 wp = uv * SourceSize + WorldOrigin;
    float t = Time;
    float2 n = WaveSlope(wp, t);

    float indoors = 1.0 - Outdoors;
    float3 water;
    float lit;
    float dist = Mask(uv).b;
    if (SurfaceHd > 0.5)
    {
        // The HD surface: the place's water color (the game's water smoothed, its tile pattern gone), lighter and
        // a little greener in the shallows, deeper and darker away from the shore, with fine waves over the big ones.
        float4 tint4 = WaterTint(uv);
        float3 tint = tint4.a > 0.002 ? tint4.rgb : baseColor;
        tint = lerp(dot(tint, float3(0.30, 0.59, 0.11)).xxx, tint, 1.18);   // the averaging greys it a little: color back
        // How shallow the water is around (smooth across the game's 8x8 tiles), 0 deep .. 1 shallow.
        float shallow = tint4.a > 0.002 ? saturate(1.0 - (tint4.a * 255.0 - 1.0) / 254.0) : (depth > 0.8 ? 0.0 : 1.0);
        n = n * 0.6 + FineSlope(wp, t) * 0.55;
        float deep = smoothstep(0.04, 0.7, dist) * (1.0 - 0.65 * shallow);
        float3 shallowC = tint * 1.06 + float3(0.01, 0.04, 0.03);
        float3 deepC = tint * float3(0.48, 0.58, 0.72);
        water = lerp(shallowC, deepC, deep);
        // Shallow water lets the bottom show through, bent by the waves.
        float2 uvr = uv + n * 1.4 * shore / SourceSize;
        float3 bottom = MaskAt(uvr) > 0.02 ? BaseColor(uvr) : baseColor;
        float clarity = lerp(0.18 * (1.0 - deep), 0.5, shallow);
        water = lerp(water, bottom * lerp(float3(1.0, 1.0, 1.0), tint * 1.5, 0.3), clarity);
        lit = dot(n, float2(-0.6, -0.8));
        water *= 1.0 + lit * (0.12 + 0.05 * indoors);
    }
    else
    {
        // Refraction: what lies in the water bends with the waves, never pulling in the shore or the HUD.
        float2 uvr = uv + n * (0.8 + 0.6 * indoors) * shore * (0.5 + 0.5 * depth) / SourceSize;
        water = MaskAt(uvr) > 0.02 ? BaseColor(uvr) : baseColor;

        // Relief of the waves, lit from the upper left like the rest of the game.
        lit = dot(n, float2(-0.6, -0.8));
        water *= 1.0 + lit * (0.09 + 0.06 * indoors) * shore;
    }

    // Caustics: light focused by the waves on the bottom of shallow water.
    if (CausticStrength > 0.0 && depth < 0.9)
    {
        float h1 = NoiseTex((wp + float2(6.0, 3.0) * t) / 230.0).b;
        float h2 = NoiseTex((wp - float2(4.0, -5.0) * t) / 190.0 + 0.5).b;
        water += pow(saturate(1.0 - abs(h1 - h2) * 5.0), 5.0) * 0.06 * shore * CausticStrength;
    }

    // The sky and the clouds mirrored: they lie far below the surface, so they slide past slower than the land
    // when the view scrolls, and the waves break them up.
    if (SkyStrength > 0.0)
    {
        // Indoors: the dim light of the room instead of the sky, no clouds.
        float d = CloudDensity(wp - WorldOrigin * 0.45 + n * 14.0) * Outdoors;
        // (the rain falls at night: a dark blue sky, grey-blue clouds)
        float3 sky = Raining > 0.5 ? float3(0.14, 0.18, 0.30) : DarkWorld > 0.5 ? float3(0.56, 0.46, 0.62) : float3(0.56, 0.73, 0.98);
        float3 cloud = Raining > 0.5 ? float3(0.30, 0.33, 0.42) : DarkWorld > 0.5 ? float3(0.80, 0.74, 0.82) : float3(0.97, 0.98, 1.0);
        float reach = 0.7 + 0.3 * shore;   // the sky is mirrored right up to the shore
        float fresnel = 0.08 + 0.05 * saturate(length(n));
        float3 mirrored = indoors > 0.5 ? float3(0.60, 0.64, 0.80) : lerp(sky, cloud, d);
        // (the HD surface: less of the plain sky, the clouds' clear shapes kept)
        float skyMix = SurfaceHd > 0.5 ? fresnel * 0.5 + 0.13 * d : fresnel + 0.16 * d;
        water = lerp(water, mirrored, skyMix * reach * SkyStrength);
        // Slopes turned toward the light catch more of the sky.
        water += mirrored * saturate(lit) * 0.06 * shore * SkyStrength;
        // a clear night: the moon mirrored in the water, dimmed by the clouds before it; none in the rain
        if (NightLevel > 0.0 && Raining < 0.5 && Outdoors > 0.5)
            water += float3(0.80, 0.86, 1.0) * MoonMirrored(wp, n) * reach * SkyStrength * NightLevel;
    }

    // Reflection of the characters, more broken up away from their feet.
    float far = 1.0 - Reflection(uv).a;
    float4 refl = Reflection(uv + n * (1.0 + 3.0 * far) / SourceSize);
    water = lerp(water, refl.rgb * 0.8 + water * 0.2, refl.a * 0.85 * ReflectionStrength * (0.5 + 0.5 * shore));

    // Sun glints on the slopes facing it, none under a cloud's shadow.
    if (GlintStrength > 0.0)
    {
        float3 normal = normalize(float3(n * 0.9, 1.0));
        float3 h = normalize(normalize(float3(-0.45, -0.55, 0.70)) + float3(0.0, 0.0, 1.0));
        float sun = (1.0 - CloudDensity(wp) * 0.95 * Outdoors) * (1.0 - Raining);
        // Only on the crests of the small waves: short soft sparkles instead of long lines of light.
        float crest = smoothstep(0.62, 0.85, NoiseTex((wp + float2(3.0, -6.0) * t) / 190.0 + 0.25).b);
        float spec = pow(saturate(dot(normal, h)), 60.0) * crest;
        if (SurfaceHd > 0.5)   // the HD surface: tiny sparkles on the small waves and a broad sheen
            spec = pow(saturate(dot(normal, h)), 700.0) * 1.3 * smoothstep(0.55, 0.8, NoiseTex((wp - float2(5.0, 3.0) * t) / 60.0 + 0.4).b)
                 + pow(saturate(dot(normal, h)), 16.0) * 0.05;
        water += float3(1.0, 0.97, 0.88) * spec * 0.45 * shore * sun * GlintStrength;
        // a clear night: pale glints of moonlight where the clouds part; none in the rain
        if (NightLevel > 0.0 && Raining < 0.5 && Outdoors > 0.5)
            water += float3(0.70, 0.80, 1.0) * spec * 0.30 * shore * Moonlight(wp) * GlintStrength * NightLevel;
    }

    // Lake mist: now and then a thin veil drifting low over the water (by day, outdoors).
    if (MistStrength > 0.0 && Outdoors > 0.5 && Raining < 0.5)
    {
        float m = Fbm(wp / 150.0 + float2(t * 0.012, t * 0.004)) + (Fbm(wp / 46.0 - float2(t * 0.03, -t * 0.01)) - 0.5) * 0.35;
        float veil = smoothstep(0.56, 0.86, m) * saturate(shore * 1.5);
        water = lerp(water, DarkWorld > 0.5 ? float3(0.78, 0.72, 0.84) : float3(0.90, 0.94, 0.97), veil * 0.30 * MistStrength);
    }

    if (SurfaceHd > 0.5)
    {
        // The game's own shore stays (its pixels fade into the HD water over a few pixels), then foam laps on it.
        water = lerp(baseColor, water, smoothstep(0.0, 0.6, shore));
        if (FoamStrength > 0.0)
        {
            float px = dist * 48.0;   // pixels from the shore
            float band = 1.0 - smoothstep(1.0, 6.0, px);
            float swell = 0.5 + 0.5 * sin(px * 1.25 - t * 2.1 + NoiseTex(wp / 80.0 + t * 0.02).b * 6.0);
            float breakup = smoothstep(0.42, 0.72, NoiseTex((wp + float2(2.0, 1.0) * t) / 26.0 + 0.3).b);
            float foam = band * (0.45 + 0.55 * swell) * breakup + (1.0 - smoothstep(0.5, 2.5, px)) * 0.45;
            float3 foamC = Raining > 0.5 ? float3(0.55, 0.60, 0.70) : float3(0.93, 0.97, 1.0);
            water = lerp(water, foamC, saturate(foam) * 0.45 * FoamStrength * (0.6 + 0.4 * Outdoors));
        }
    }
    // The game darkening the water itself (its colours faded: a crystal's coming, a dark room's black), the HD water
    // goes with it: none of its light on water the game shows black.
    float4 seen4 = WaterTint(uv);
    float3 seen = seen4.a > 0.002 ? seen4.rgb : baseColor;
    water = lerp(baseColor, water, saturate(dot(seen, float3(0.30, 0.59, 0.11)) * 6.0));
    return float4(saturate(water), 1.0);
}

// The Water pass is drawn by the host itself (not through SpriteBatch, which rebinds texture slot 0 after the
// effect is applied), so it has its own vertex shader.
float4x4 MatrixTransform;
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

float4 WaterPS(VertexShaderOutput input) : COLOR { return PassColor(WaterPSFull(input).rgb, input.TextureCoordinates); }

// ---- The Realistic style of the water (WaterStyle): waves of Blender's ocean, each travelling at its own speed, in an
// endless loop baked into Content/Water/waves.png (8 x 8 moments of 192 + a border texel around; R, G slope, B height, A the
// soft light they gather on the bottom), over the place's own colors. Where Link can walk (shallow) and where he swims (deep)
// keep their own colors, never mixed.
Texture2D WavesTexture;
sampler2D WavesSampler : register(s5) = sampler_state { Texture = <WavesTexture>; };
Texture2D DeepTexture;      // the deep water's color around (HdPrep's DepthTint), and the shallows'
sampler2D DeepSampler : register(s6) = sampler_state { Texture = <DeepTexture>; };
Texture2D ShallowTexture;
sampler2D ShallowSampler : register(s7) = sampler_state { Texture = <ShallowTexture>; };
#define MAX_RIPPLES 20
float4 Ripples[MAX_RIPPLES];   // the rings behind whatever moves in the water: where in the picture, age (0 .. 1), strength

float4 WaveMoment(float2 p, float f)
{
    float row = floor(f / 8.0);
    return tex2D(WavesSampler, (float2(f - row * 8.0, row) * 194.0 + 1.0 + frac(p) * 192.0) / 1552.0);
}
// xy the slope, z the height (both about -3 .. 3), w the light on the bottom (1 where the surface is flat); `t` in loops
float4 Waves(float2 p, float t)
{
    float f = frac(t) * 64.0, f0 = floor(f);
    float4 w = lerp(WaveMoment(p, f0), WaveMoment(p, f0 > 62.5 ? 0.0 : f0 + 1.0), f - f0);
    return float4((w.xyz * 2.0 - 1.0) * 3.2, w.w * 4.0);
}

static const float2 kAround[8] = { float2(1.2, 0.3), float2(-0.3, 1.2), float2(-1.2, -0.3), float2(0.3, -1.2),
    float2(1.7, 1.7), float2(-1.7, 1.7), float2(-1.7, -1.7), float2(1.7, -1.7) };

float4 WaterRealPS(VertexShaderOutput input) : COLOR
{
    float2 uv = input.TextureCoordinates;
    float3 baseColor = BaseColor(uv);
    if (MaskAt(uv) < 0.02)
        return float4(baseColor * Fade, 1.0);
    float4 info = Mask(uv);
    float shore = info.g, dist = info.b, t = Time, indoors = 1.0 - Outdoors;
    float2 px = 1.0 / SourceSize, at = uv * SourceSize, wp = at + WorldOrigin;

    // the surface: the same waves in two sizes and ways, so no repeat shows; calmer indoors, rougher in the rain
    float4 a = Waves(wp / 224.0, t / 6.4);
    float4 b = Waves(float2(wp.x * 0.8 + wp.y * 0.6, -wp.x * 0.6 + wp.y * 0.8) / 131.0 + 0.37, t / 5.2 + 0.4);
    b.xy = float2(b.x * 0.8 - b.y * 0.6, b.x * 0.6 + b.y * 0.8);
    float wind = lerp(1.0, 0.6, indoors) * (1.0 + 0.35 * Raining);
    float2 c = Waves(float2(wp.x * 0.6 - wp.y * 0.8, wp.x * 0.8 + wp.y * 0.6) / 67.0 + 0.71, t / 3.4).xy;
    c = float2(c.x * 0.6 + c.y * 0.8, -c.x * 0.8 + c.y * 0.6);
    float2 n = (a.xy * 0.32 + b.xy * 0.24 + c * 0.17) * wind;
    float height = (a.z * 0.6 + b.z * 0.4) * wind;
    if (RainFalls > 0.5)
        n += WaveSlope(wp, t) * 0.8;   // (the rings of the drops)
    // the rings behind Link and the creatures
    float2 wake = 0.0;
    for (int i = 0; i < MAX_RIPPLES; i++)
    {
        float4 r = Ripples[i];
        float2 d = at - r.xy;
        float len = max(length(d), 0.5), x = (len - 5.0 - r.z * 34.0) / 3.2;
        wake += d / len * sin(x * 2.0) * exp(-x * x * 0.6) * r.w * (1.0 - r.z) * (1.0 - r.z);
    }
    n += wake * 1.1;

    // the place's own colors, those of the deep and of the shallows apart, the tiles' pattern averaged away
    float4 deepT = tex2D(DeepSampler, uv), shallowT = tex2D(ShallowSampler, uv);
    float all = deepT.a + shallowT.a;
    float3 deepC = baseColor, shallowC = baseColor;
    if (deepT.a > 0.0004) deepC = saturate(deepT.rgb / deepT.a / max(Fade, 1.0 / 15.0));
    if (shallowT.a > 0.0004) shallowC = saturate(shallowT.rgb / shallowT.a / max(Fade, 1.0 / 15.0));
    if (deepT.a <= 0.0004) deepC = shallowC;
    if (shallowT.a <= 0.0004) shallowC = deepC;

    // How shallow here. The game's tiles say where he walks by squares of 8, its drawing has a rounder edge inside them:
    // within a few pixels of the squares' edge the drawing's color tells the side.
    float around = all > 0.0004 ? shallowT.a / all : 0.0;   // (1/2 on the squares' edge, smooth over 12 pixels each way)
    float3 way = shallowC - deepC;
    float apart = max(dot(way, way), 0.0002), k = 0.0, w = 0.001;
    for (int j = 0; j < 8; j++)
    {
        float2 q = uv + kAround[j] * px;
        if (MaskAt(q) > 0.02)
        {
            k += saturate(dot(BaseColor(q) - deepC, way) / apart);
            w += 1.0;
        }
    }
    k = smoothstep(0.20, 0.80, k / w) * smoothstep(0.32, 0.50, around);   // (a lighter line of the drawing out in the deep is none)
    k = 1.0 - (1.0 - k) * smoothstep(0.14, 0.42, 1.0 - around);
    float shallow = lerp(smoothstep(0.40, 0.60, around), k, smoothstep(0.0006, 0.004, apart));

    // deep: darker and bluer away from the shore, nothing seen under it. Shallow: light and clear, its bottom seen bent by
    // the waves.
    // (the distance as it is a few pixels around: taken at one place, each step of the shore's edge drew a line out to sea)
    for (int m = 0; m < 8; m++)
        dist += Mask(uv + kAround[m] * px * 3.0).b;
    dist /= 9.0;
    float3 deep = deepC * lerp(float3(0.90, 0.94, 1.0), float3(0.60, 0.71, 0.87), smoothstep(0.05, 0.75, dist));
    float2 uvr = uv + n * 1.6 * shore * px;
    float3 bottom = MaskAt(uvr) > 0.02 ? BaseColor(uvr) : baseColor;
    float3 clear = lerp(shallowC, bottom, 0.35) * float3(1.08, 1.11, 1.08) + float3(0.006, 0.020, 0.016);
    float3 water = lerp(deep, clear, shallow);

    // the waves' relief: the side toward the light mirrors the bright sky, the other one shows the water's own dark
    float lit = dot(n, float2(-0.6, -0.8));
    water *= 1.0 + lit * lerp(0.34, 0.20, shallow) + height * 0.05;

    // the light the waves gather on the bottom: wide soft patches, in the shallows only
    if (CausticStrength > 0.0)
    {
        float soft = clamp(a.w * 0.5 + b.w * 0.5 - 1.0, -0.6, 0.9);
        float sunny = lerp(1.0 - 0.7 * CloudDensity(wp) * Outdoors, 0.6, indoors) * (1.0 - 0.8 * Raining) * (1.0 - 0.7 * NightLevel);
        water += shallowC * soft * 0.26 * shallow * shore * sunny * CausticStrength;
    }

    // the sky and its clouds mirrored, broken up by the waves
    if (SkyStrength > 0.0)
    {
        float d = CloudDensity(wp - WorldOrigin * 0.45 + n * 26.0) * Outdoors;
        float3 sky = Raining > 0.5 ? float3(0.14, 0.18, 0.30) : DarkWorld > 0.5 ? float3(0.56, 0.46, 0.62) : float3(0.56, 0.73, 0.98);
        float3 cloud = Raining > 0.5 ? float3(0.30, 0.33, 0.42) : DarkWorld > 0.5 ? float3(0.80, 0.74, 0.82) : float3(0.97, 0.98, 1.0);
        float3 mirrored = indoors > 0.5 ? float3(0.60, 0.64, 0.80) : lerp(sky, cloud, d);
        float slope = saturate(0.05 + 0.16 * lit + 0.05 * dot(n, n));   // seen from above, water mirrors where it slopes
        water = lerp(water, mirrored, (slope + 0.09 * d) * (1.0 - 0.45 * shallow) * SkyStrength);
        if (NightLevel > 0.0 && Raining < 0.5 && Outdoors > 0.5)
            water += float3(0.80, 0.86, 1.0) * MoonMirrored(wp, n) * SkyStrength * NightLevel;
    }

    // the characters mirrored: clear at their feet, drawn out and broken by the waves farther, in the water's color
    float far = 1.0 - Reflection(uv).a;
    float4 refl = Reflection(uv + float2(n.x * (1.2 + 3.6 * far), n.y * (0.7 + 1.8 * far)) * px);
    water = lerp(water, refl.rgb * (0.62 + 0.5 * water) + water * 0.12, refl.a * 0.80 * ReflectionStrength * (0.5 + 0.5 * shore));

    // the sun on the slopes that face it: small sparkles that come and go
    if (GlintStrength > 0.0)
    {
        float facing = saturate(1.0 - length(n - float2(-0.62, -0.78)) / 0.34);
        float spec = facing * facing * (3.0 - 2.0 * facing);
        float sun = (1.0 - CloudDensity(wp) * 0.95 * Outdoors) * (1.0 - Raining) * (1.0 - NightLevel);
        water += float3(1.0, 0.97, 0.88) * spec * 0.42 * shore * sun * GlintStrength;
        if (NightLevel > 0.0 && Raining < 0.5 && Outdoors > 0.5)
            water += float3(0.70, 0.80, 1.0) * spec * 0.26 * shore * Moonlight(wp) * GlintStrength * NightLevel;
    }

    if (MistStrength > 0.0 && Outdoors > 0.5 && Raining < 0.5)
    {
        float mist = Fbm(wp / 150.0 + float2(t * 0.012, t * 0.004)) + (Fbm(wp / 46.0 - float2(t * 0.03, -t * 0.01)) - 0.5) * 0.35;
        float veil = smoothstep(0.60, 0.90, mist) * saturate(shore * 1.5);
        water = lerp(water, DarkWorld > 0.5 ? float3(0.78, 0.72, 0.84) : float3(0.90, 0.94, 0.97), veil * 0.24 * MistStrength);
    }

    // the game's own shore stays, its pixels melting into the water; foam laps on it with the swell, and a faint line of
    // light follows the edge of the shallows: where to walk, where to swim
    water = lerp(baseColor, water, smoothstep(0.0, 0.6, shore));
    water += (shallowC * 0.6 + 0.05) * 4.0 * shallow * (1.0 - shallow) * 0.12 * shore;
    if (FoamStrength > 0.0)
    {
        float from = dist * 48.0;
        float reach = 2.4 + height * 1.0 + sin(t * 1.3 + NoiseTex(wp / 90.0).b * 9.0) * 1.0;
        float foam = 1.0 - smoothstep(reach - 1.6, reach + 1.4, from);
        float3 foamC = Raining > 0.5 ? float3(0.55, 0.60, 0.70) : float3(0.93, 0.97, 1.0);
        water = lerp(water, foamC, foam * 0.42 * FoamStrength * (0.6 + 0.4 * Outdoors));
        water += foamC * saturate(length(wake) - 0.35) * 0.16 * FoamStrength * (1.0 - 0.6 * NightLevel);   // (the rings' crests)
    }

    // the game darkening the water itself: none of this light on water it shows black
    float4 seen4 = WaterTint(uv);
    water = lerp(baseColor, water, saturate(dot(seen4.a > 0.002 ? seen4.rgb : baseColor, float3(0.30, 0.59, 0.11)) * 6.0));
    return float4(lerp(saturate(water), baseColor, White) * Fade, 1.0);
}
technique WaterReal { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL WaterRealPS(); } };

technique Water { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL WaterPS(); } };

// Lights: EnhTexture is the light map at the picture's size (R = glow of fire, G = light level in dark rooms,
// A = HUD / text, never touched). DarkRoom = 1 when the room is dark (the PPU then drew it without the game's
// darkness, this pass darkens it smoothly instead).
float DarkRoom;
float GlowStrength;

float TorchLight;   // the Lights pass: the flames' light in a lit room (0 none)
float LightPower;   // the Lights pass: the player's Light strength (1: whole), of what a flame adds to a room in the dark
float StormNight;   // the Lights pass: a house during the stormy night (cold light: the moon, the lightning)
float Lightning;    // the lightning's light there now (0 .. about 1.5)

float StormTime;    // seconds, the game's (paused with it)

// The rain on a window's pane: how thick the water is at g (x along the window, y down the glass, in the game's pixels).
// Drops that wander down, wait and go again, each drawing its trail.
float PaneWater(float2 g, float t)
{
    float h = 0.0;
    for (int i = 0; i < 2; i++)
    {
        float lane = 6.4, x = g.x + 3.2 * i;
        float id = floor(x / lane);
        float r1 = Hash(float2(id * 1.7 + 19.0 * i, 3.1)), r2 = Hash(float2(id * 2.3 + 11.0 * i, 8.7));
        float dx = x - (id + 0.5) * lane - (Noise(float2(g.y * 0.13, id * 7.3 + 31.0 * i)) - 0.5) * lane * 0.55;
        float every = 26.0 + 18.0 * r1, size = 1.75 - 0.45 * i;
        float u = t * (7.0 + 7.0 * r2) / every + r1 * 9.0;
        u += 0.06 * sin(u * 12.566 + r2 * 6.0);
        float z = g.y / every - u;
        float ahead = (ceil(z) - z) * every;   // how far down the next drop is: this is its trail
        float y = ahead > every * 0.5 ? ahead - every : ahead;
        // round at its foot, drawn out above
        float2 d = float2(dx, y > 0.0 ? y * 0.36 : y * 0.8) / size;
        float dome = saturate(1.0 - dot(d, d));   // (rounded without a sharp rim: it would sparkle)
        h = max(h, dome * (1.7 - 0.7 * dome));
        float left = saturate(1.0 - ahead / 22.0);
        float w = dx / (size * 0.55 * (0.35 + 0.65 * left));
        dome = saturate(1.0 - w * w);
        h = max(h, dome * (1.6 - 0.6 * dome) * pow(max(left, 0.0001), 0.7) * 0.5);
    }
    return h;
}

// The light of the pane at g: the night sky through the sheet of water that slides down in long wavering streaks, the drops
// over it - a drop shows the sky upside down: bright at its foot, dark above, a glint on it -; in a strike the whole sky,
// the water's edges dark on it.
float3 PaneLight(float2 g, float t, float strike)
{
    float h = PaneWater(g, t);
    float2 slope = float2(PaneWater(g + float2(0.45, 0.0), t) - h, PaneWater(g + float2(0.0, 0.45), t) - h) / 0.45;
    float x = g.x + Noise(float2(g.y * 0.16 - t * 0.5, 3.0)) * 2.4;
    float film = Noise(float2(x * 0.62, g.y * 0.10 - t * 0.75)) * 0.6 + Noise(float2(x * 1.25 + 9.0, g.y * 0.17 - t * 1.35)) * 0.4;
    float glint = pow(saturate(dot(normalize(float3(-slope * 0.8, 1.0)), float3(0.41, 0.50, 0.76))), 26.0) * saturate(h * 2.5);
    float night = 0.16 + 0.30 * film + 0.24 * smoothstep(0.48, 0.82, film) + 0.10 * h + clamp(-slope.y * 0.42, -0.16, 0.55) + 0.55 * glint;
    float3 color = lerp(float3(0.22, 0.31, 0.52), float3(0.66, 0.80, 1.0), saturate(night * 1.15 - 0.22)) * max(night, 0.04);
    float lit = 1.05 + 0.45 * film - 0.45 * saturate(length(slope) * 0.9);
    return lerp(color, float3(0.52, 0.60, 0.72) * lit, saturate(strike));
}

float4 LightsPSFull(VertexShaderOutput input)
{
    float2 uv = input.TextureCoordinates;
    float3 c = BaseColor(uv);
    float4 L = tex2D(EnhSampler, uv);
    if (L.a > 0.5 || PastSpotlight(c))
        return float4(c, 1.0);
    if (DarkRoom > 0.5)
    {
        float light = L.g * 1.5;   // (HdPrep's LightMap: light / 1.5, above 1 by a flame)
        light = min(light, 1.0) + max(light - 1.0, 0.0) * LightPower;
        float3 tint = lerp(float3(0.50, 0.56, 0.85), float3(1.06, 0.98, 0.88), saturate(light * 1.3));
        if (StormNight > 0.5)
        {
            // a window's pane (HdPrep's Pane, read at its pixel: no blending with the wood's nor the characters'): the
            // night behind the glass and the rain on it
            float3 sky = 0;
            float pane = Mask((floor(uv * SourceSize) + 0.5) / SourceSize).a * 255.0;
            if (pane > 8.0 && pane < 72.0)
            {
                float2 wp = uv * SourceSize + WorldOrigin;
                // the glass goes down towards the room
                float wood = pane > 40.0 ? 1.0 : 0.0;
                pane -= 32.0 * wood;
                float2 g = pane < 16.0 ? float2(wp.y, wp.x) : pane < 24.0 ? float2(wp.y, -wp.x) : pane < 32.0 ? wp : float2(wp.x, -wp.y);
                sky = PaneLight(g + float2(0.0, 4096.0), StormTime, Lightning);
                // on the wood, only the drops' and the streaks' shine as they pass
                if (wood > 0.5)
                    sky = max(sky - float3(0.20, 0.26, 0.40), 0.0) * 0.75 * (1.0 - saturate(Lightning)) + 0.10 * saturate(Lightning);
            }
            // no sun nor fire: the colors fade as they do at night, and more in a strike's white light
            c = lerp(c, dot(c, float3(0.299, 0.587, 0.114)) * float3(0.92, 0.98, 1.12), 0.28 + 0.22 * saturate(Lightning));
            // the stormy night: a deep blue dark, the light at the windows grey-blue, the lightning blue-white
            tint = lerp(float3(0.42, 0.50, 0.82), float3(0.68, 0.86, 1.20), saturate(light * 1.2));
            tint = lerp(tint, float3(0.80, 0.91, 1.16), saturate(Lightning));
            // above 1: the lightning pouring in by the windows (no flame burns there), a harsh blue-white
            tint = lerp(tint, float3(0.84, 0.97, 1.20), saturate((light - 1.0) * 2.0));
            c += sky / max(light * tint, 0.001);
        }
        else
            tint = lerp(tint, float3(1.12, 0.96, 0.78), saturate(light - 1.0) * 2.0);   // a flame's light: warm
        c = c * light * tint;
    }
    else
        c *= 1.0 + float3(0.55, 0.36, 0.16) * L.g * TorchLight;   // a lit room: the flames' warm light on what is around them
    c += float3(1.0, 0.62, 0.28) * L.r * GlowStrength;
    return float4(saturate(c), 1.0);
}

float4 LightsPS(VertexShaderOutput input) : COLOR { return PassColor(LightsPSFull(input).rgb, input.TextureCoordinates); }

technique Lights { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL LightsPS(); } };

// Atmosphere: same map as Lights (B = soft contact shadows, A = HUD). Cloud shadows drift over the overworld, mist
// in the Lost Woods, fine rain during the storm, a colder grade in the Dark World. All pinned to the world.
float LostWoods, CloudStrength, CloudShadowStrength, ShadowStrength, MiasmaStrength;
float MistShows;   // 0: a mod hides the woods' mist (Game.Graphics.Sky.HideMist), 1: as ever
// Where the rain or the woods' mist ends beside a neighbour area (the open world), as the game's overlay there does: per
// direction, how much a world pixel adds and its start; both 0 and 1: everywhere.
float4 WeatherEdge;   // x, y: the growth a pixel east, south; z, w: the values at the world's corner

float WeatherAt(float2 wp)
{
    float2 e = saturate(wp * WeatherEdge.xy + WeatherEdge.zw);
    e = e * e * (3.0 - 2.0 * e);
    return e.x * e.y;
}

// Dark World miasma, sparks: soft points of light rising slowly and swaying, each fading in and out. Two layers
// of cells (one spark at most per cell), pinned to the world. Returns their light.
float Sparks(float2 wp, float t)
{
    float light = 0.0;
    for (int i = 0; i < 2; i++)
    {
        float size = 26.0 + i * 15.0;
        float2 p = wp + float2(sin(t * 0.3 + i * 2.0) * 5.0, t * (8.0 + i * 5.0));
        float2 id = floor(p / size);
        float h = Hash(id + i * 17.0);
        float2 centre = 0.2 + 0.6 * float2(Hash(id + 1.3), Hash(id + 2.7));
        centre.x += sin(t * 1.3 + h * 20.0) * 0.07;
        float2 d = (frac(p / size) - centre) * size;   // Super Nintendo pixels from the spark
        float life = saturate(sin(t * 0.7 + h * 30.0) * 1.4 - 0.2);
        light += (exp(-dot(d, d) / 1.2) + exp(-dot(d, d) / 9.0) * 0.35) * life * step(0.6, h);   // core and halo
    }
    return light;
}

float4 AtmospherePSFull(VertexShaderOutput input)
{
    float2 uv = input.TextureCoordinates;
    float3 c = BaseColor(uv);
    float4 L = tex2D(EnhSampler, uv);
    if (L.a > 0.5 || PastSpotlight(c))
        return float4(c, 1.0);
    float2 wp = uv * SourceSize + WorldOrigin;
    float t = Time;
    float weather = WeatherAt(wp), rain = Raining * weather;

    c *= 1.0 - L.b * ShadowStrength;

    // Cloud shadows: soft, a little blue, the same clouds as those mirrored in the water. In the rain it is night:
    // no sun to cast them; the moon shines through where the clouds part, pale patches drifting over the ground.
    if (Outdoors > 0.5 && CloudShadowStrength > 0.0)
    {
        // in the rain a cold night under its clouds: no moonlight comes through
        float3 night = lerp(c, c * float3(0.80, 0.84, 1.0), CloudShadowStrength);
        // else a clear shadow with a soft edge, a little blue; the ground in the sun a touch warmer
        float sh = saturate(CloudDensity(wp) * 0.78 + CloudSoft(wp) * 0.22);
        // Under the Lost Woods' trees no cloud's shape is seen: the light only goes down as a mod's sky gets covered.
        sh = lerp(sh, smoothstep(0.5, 1.0, CloudCover), LostWoods * weather) * CloudShadowStrength;
        c *= lerp(lerp(float3(1.0, 1.0, 1.0), float3(1.025, 1.015, 0.985), CloudShadowStrength), float3(0.64, 0.68, 0.80), sh);
        c = lerp(c, night, rain);
    }

    // Dark World miasma: a purple haze creeping over the ground, sparks of dark magic floating up.
    if (Outdoors > 0.5 && DarkWorld > 0.5 && MiasmaStrength > 0.0)
    {
        float haze = Fbm(wp / 90.0 + float2(t * 0.030, -t * 0.012));
        haze = smoothstep(0.38, 0.80, haze + (Fbm(wp / 37.0 - float2(t * 0.05, t * 0.02)) - 0.5) * 0.25);
        c = lerp(c, float3(0.32, 0.14, 0.42), haze * 0.34 * MiasmaStrength);
        c += float3(0.85, 0.42, 1.0) * Sparks(wp, t) * 0.5 * MiasmaStrength;
    }

    if (Outdoors > 0.5 && CloudStrength > 0.0)
    {
        if (LostWoods > 0.0)
        {
            float mist = Fbm(wp / 80.0 + float2(t * 0.05, -t * 0.02));
            c = lerp(c, float3(0.86, 0.92, 0.86), smoothstep(0.40, 0.90, mist) * 0.22 * CloudStrength * LostWoods * weather * MistShows);
        }
        if (RainFalls > 0.5)   // the drops, their splashes (not under cover)
        {
            float2 sp = uv * OutputSize;
            float2 q = float2(sp.x + sp.y * 0.25, sp.y);
            float lane = floor(q.x / 5.0);
            float speed = 900.0 + Hash(float2(lane, 1.0)) * 400.0;
            float pos = (q.y - t * speed) / 140.0 + Hash(float2(lane, 7.0));   // falling: the pattern moves down the screen
            float drop = step(0.86, Hash(float2(lane, floor(pos))));
            float streak = drop * step(frac(pos), 0.18) * step(frac(q.x / 5.0), 0.22);
            c = c * (1.0 - 0.07 * weather) + streak * 0.10 * CloudStrength * weather;
            if (L.a < 0.2)   // the ground, not the characters: drops splash
                c += RainSplash(wp, t, 0.8) * float3(0.55, 0.60, 0.68) * 0.45 * CloudStrength * weather;
        }
        if (DarkWorld > 0.5)
        {
            float lum = dot(c, float3(0.299, 0.587, 0.114));
            c = lerp(c, lum * float3(0.86, 0.86, 1.06), 0.16 * CloudStrength);
        }
    }
    return float4(saturate(c), 1.0);
}

// Grade: a mod's color grade and sky over the game's picture (Modding.ScreenGrade / Sky), the HUD left as it is
// (EnhTexture = the Lights map, A = HUD). Seasons on the greens and the earth, saturation and tint, fog banks, the
// night with Link's light, rain or snow falling in HD, lightning.
float3 GradeTint, GradeFogColor;
float StormCold;   // the story's stormy night: how much of its colors a strike's light takes away (0: a mod's night)
float GradeSaturation, GradeDarkness, GradeLightRadius, GradeLightWarmth, GradeFog, GradeAutumn, GradeSnow;
float2 GradeLightPos;   // Link in picture pixels
float2 GradeLightFace;  // where Link faces (unit: the lamp's cone)
// The mods' lights in the world (Modding.WorldLights, HdLayers fills them): x, y in picture pixels, radius, strength
// (0: none); their color, and how far their flicker takes their edge now (1: their radius).
#define MAX_LIGHTS 15
float4 GradeLights[MAX_LIGHTS];
float4 GradeLightTints[MAX_LIGHTS];
// The night's light, what NightLights draws: RGB = its color (over NightTintMax), A = how much it lights. A small picture,
// twice the Super Nintendo's size: a light is soft, and each pixel of the screen only reads it. (Worked out for each of
// them, the lights made a tablet's night three times as long to draw as its day: 20 pictures a second.)
Texture2D NightTexture;
sampler2D NightSampler : register(s3) = sampler_state { Texture = <NightTexture>; };
float NightTintMax;
float FallKind, FallAmount, WindScale, FlashLevel;
float4 Rainbow;   // its circle's centre (picture pixels), radius, strength (0: none)

// A rainbow's colors across its band, k 0 (inside: violet) .. 1 (outside: red).
float3 RainbowColor(float k)
{
    float h = (1.0 - k) * 0.80;   // hue: 0 red .. 0.8 violet
    float3 c = saturate(abs(frac(h + float3(0.0, 2.0 / 3.0, 1.0 / 3.0)) * 6.0 - 3.0) - 1.0);
    return lerp(float3(1.0, 1.0, 1.0), c, 0.78);   // the light's own softness: never a pure, painted color
}

// The rainbow over the color c at sp: light added in soft bands (no outline anywhere), its feet fading out.
float3 RainbowOver(float3 c, float2 sp)
{
    float2 d2 = (sp - Rainbow.xy) / Rainbow.z;
    float d = length(d2);
    float up = saturate(-d2.y);                                // how high on the circle: its top 1, its feet 0
    float feet = smoothstep(0.12, 0.62, up);                    // fading into the haze low down
    float band = 0.085;                                         // the bow's width, of its radius
    float k = (d - (1.0 - band)) / band;                        // across the bow: 0 inside .. 1 outside
    float main = smoothstep(-0.18, 0.12, k) * (1.0 - smoothstep(0.88, 1.18, k));
    float3 light = RainbowColor(saturate(k)) * main;
    float k2 = (d - 1.22) / (band * 1.25);                      // the second bow, wider, fainter, its colors the other way
    float second = smoothstep(-0.2, 0.15, k2) * (1.0 - smoothstep(0.85, 1.2, k2)) * 0.32;
    light += RainbowColor(1.0 - saturate(k2)) * second;
    float inside = (1.0 - smoothstep(0.55, 1.0 - band, d)) * 0.10;   // the sky lighter under the bow
    float between = smoothstep(1.0, 1.04, d) * (1.0 - smoothstep(1.17, 1.22, d)) * 0.06;   // Alexander's darker band
    float a = Rainbow.w * feet;
    c = 1.0 - (1.0 - c) * (1.0 - saturate(light * 0.42 * a));   // screen blend: light, never darker
    c += inside * a * float3(0.9, 0.95, 1.0) * (1.0 - c);
    c *= 1.0 - between * a;
    return c;
}

// How much of what is at sp is drawn over Link, a roof or a tree's top (HdPrep's LightMap, 10 / 255 in A): read at the
// four pixels around, the sampler would blend a character's edge (100 / 255) into the same number.
float OverLinkAt(float2 p) { float a = Mask((p + 0.5) / SourceSize).a * 255.0; return a > 6.0 && a < 14.0 ? 1.0 : 0.0; }
float OverLink(float2 sp)
{
    float2 p = floor(sp - 0.5), f = sp - 0.5 - p;
    return lerp(lerp(OverLinkAt(p), OverLinkAt(p + float2(1.0, 0.0)), f.x),
                lerp(OverLinkAt(p + float2(0.0, 1.0)), OverLinkAt(p + float2(1.0, 1.0)), f.x), f.y);
}

// How much of what is at sp hides Link: what reaches from there down to where he stands (the roof he is behind, the tree at his
// side). What ends above him he stands before (the arch of a gate, the tree he faces): his lamp lights it as the rest.
float HidesLink(float2 sp)
{
    float over = OverLink(sp);
    float down = GradeLightPos.y - sp.y;
    for (int i = 1; i <= 4; i++)
    {
        float2 p = floor(float2(sp.x, sp.y + max(down, 0.0) * i / 4.0));   // (a crown is narrower at its foot: 6 pixels around)
        over = min(over, max(OverLinkAt(p), max(OverLinkAt(p - float2(6.0, 0.0)), OverLinkAt(p + float2(6.0, 0.0)))));
    }
    return over;
}

// The night's light at a point of the picture: around Link the warm light he carries (his lamp's cone only: GradeLightRadius 0
// without the lamp), and the mods' lights in the world, each its color (where they meet: their light added, their colors mixed).
float4 NightLightsPS(VertexShaderOutput input) : COLOR
{
    float2 sp = input.TextureCoordinates * SourceSize;
    float lightA = LampCone((sp - GradeLightPos) * float2(1.0, 1.15), GradeLightFace, GradeLightRadius);
    lightA *= 1.0 - HidesLink(sp);   // (he holds it low: it does not light the roof he is behind)
    float3 tint = lerp(float3(1.0, 1.0, 1.0), float3(1.10, 0.93, 0.72), GradeLightWarmth) * lightA;
    float weight = lightA, unlit = 1.0 - lightA;
    for (int i = 0; i < MAX_LIGHTS; i++)
    {
        float4 l = GradeLights[i];
        float4 lt = GradeLightTints[i];
        float ld = length((sp - l.xy) * float2(1.0, 1.15));
        float la = l.z > 0.0 ? l.w * (1.0 - smoothstep(l.z * 0.30, l.z * lt.a, ld)) : 0.0;
        tint += lt.rgb * la;
        weight += la;
        unlit *= 1.0 - la;
    }
    tint = weight > 0.0 ? tint / weight : float3(1.0, 1.0, 1.0);
    return float4(tint / NightTintMax, 1.0 - unlit);
}

technique NightLights { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL NightLightsPS(); } };

float4 GradePSFull(VertexShaderOutput input)
{
    float2 uv = input.TextureCoordinates;
    float3 c = BaseColor(uv);
    float layerA = tex2D(EnhSampler, uv).a;
    if (layerA > 0.5 || PastSpotlight(c))
        return float4(c, 1.0);
    float scenery = layerA > 0.2 ? 0.0 : 1.0;   // not a character: the seasons change it
    float2 sp = uv * SourceSize;
    float2 wp = sp + WorldOrigin;
    float t = Time;
    float lum = dot(c, float3(0.299, 0.587, 0.114));

    // Seasons: the greens (green leads) turn to autumn's yellows and reds in patches; snow whitens greens and earth.
    float green = saturate((c.g - max(c.r, c.b)) * 5.0) * scenery;
    if (GradeAutumn > 0.0)
    {
        float h = Noise(wp / 40.0);
        float3 leaf = lerp(float3(0.96, 0.66, 0.22), float3(0.82, 0.34, 0.15), h) * (0.50 + lum * 0.95);
        c = lerp(c, leaf, green * GradeAutumn * 0.85);
    }
    if (GradeSnow > 0.0)
    {
        float earth = saturate((c.r - c.b) * 3.0) * saturate(1.0 - abs(c.r * 0.8 - c.g) * 4.0);
        float ground = max(green, earth * 0.8 * scenery);
        float3 snow = float3(0.90, 0.94, 1.0) * (0.70 + 0.30 * saturate(lum * 1.6));
        c = lerp(c, snow, ground * GradeSnow * (0.80 + 0.20 * Noise(wp / 9.0)));
    }
    lum = dot(c, float3(0.299, 0.587, 0.114));
    c = lerp(lum.xxx, c, GradeSaturation) * GradeTint;

    // Fog, in banks drifting with the wind.
    if (GradeFog > 0.0)
    {
        float bank = 0.55 + 0.45 * Fbm(wp / 110.0 + float2(CloudTime * 0.02, CloudTime * 0.006));
        c = lerp(c, GradeFogColor, saturate(GradeFog * bank));
    }

    // The night: a dim moonlit blue, less color; its lights, flickering a little (NightLights).
    if (GradeDarkness > 0.0)
    {
        float4 lights = tex2Dlod(NightSampler, float4(uv, 0.0, 0.0));
        float lightA = lights.a;
        float3 tint = lights.rgb * NightTintMax;
        lum = dot(c, float3(0.299, 0.587, 0.114));
        float3 night = lerp(lum.xxx, c, 0.45) * float3(0.40, 0.48, 0.76);
        night *= exp(-0.7 * max(GradeDarkness - 1.0, 0.0));   // past 1: a deeper night (2: half as bright, 5: nearly black)
        // (what a strike lifts the night to: not the day's green, the lightning's cold white)
        float3 dark = lerp(lerp(c, lum * float3(0.82, 0.94, 1.22), StormCold), night, saturate(GradeDarkness));
        c = lerp(dark, c * tint, lightA * saturate(GradeDarkness * 1.5));
    }

    if (Rainbow.w > 0.0 && scenery > 0.5)
        c = RainbowOver(c, sp);

    // Rain or snow, drawn at the screen's own size, slanted by the wind.
    if (FallAmount > 0.0)
    {
        float2 op = uv * OutputSize;
        if (FallKind < 1.5)
        {
            float2 q = float2(op.x - op.y * 0.22 * WindScale, op.y);   // (slanted with the wind: falling to its side)
            float lane = floor(q.x / 4.0);
            float speed = 950.0 + Hash(float2(lane, 1.0)) * 450.0;
            float pos = (q.y - t * speed) / 120.0 + Hash(float2(lane, 7.0));   // falling: the pattern moves down the screen
            float drop = step(1.0 - 0.20 * FallAmount, Hash(float2(lane, floor(pos))));
            float streak = drop * step(frac(pos), 0.20) * step(frac(q.x / 4.0), 0.25);
            c = c * (1.0 - 0.10 * FallAmount) + streak * 0.13;
            c += RainSplash(wp, t, FallAmount) * float3(0.55, 0.60, 0.68) * 0.45 * scenery;   // drops splash on the ground
        }
        else
        {
            // a gale (wind past 2.5: a blizzard): the flakes driven across, streaked, more of them, a white veil in gusts
            float gale = saturate((abs(WindScale) - 2.5) / 1.2);
            float way = WindScale >= 0.0 ? 1.0 : -1.0;
            float flakes = 0.0;
            for (int i = 0; i < 3; i++)
            {
                float size = (14.0 + i * 10.0) * (1.0 + 0.35 * gale);
                float2 p = op + float2(t * (12.0 + i * 8.0) * WindScale * (1.0 + 2.5 * gale) + sin(t * 0.8 + i) * 10.0, -t * (32.0 + i * 22.0));
                float2 id = floor(p / size);
                float h = Hash(id + i * 13.0);
                float2 centre = 0.2 + 0.6 * float2(Hash(id + 2.1), Hash(id + 5.3));
                centre.x += sin(t * 1.4 + h * 30.0) * 0.12;
                float2 q = (frac(p / size) - centre) * size;
                q.x /= 1.0 + 1.5 * gale;   // streaked along the wind
                float dd = length(q);
                float r = 1.3 + i * 0.9;
                flakes += smoothstep(r, r * 0.3, dd) * step(1.0 - (0.75 - 0.2 * gale) * FallAmount, h) * (0.55 + 0.2 * i);
            }
            c = lerp(c, float3(0.97, 0.98, 1.0), saturate(flakes));
            if (gale > 0.0)
            {
                float veil = Fbm(op / 190.0 + float2(-t * 1.6 * way, t * 0.25)) * 0.6 + Fbm(op / 70.0 + float2(-t * 3.1 * way, 0.0)) * 0.4;
                c = lerp(c, float3(0.90, 0.93, 0.98), saturate(gale * FallAmount * (0.08 + 0.26 * smoothstep(0.35, 0.8, veil))));
            }
        }
    }
    c += FlashLevel * float3(0.75, 0.80, 0.95);
    return float4(saturate(c), 1.0);
}

float4 GradePS(VertexShaderOutput input) : COLOR { return PassColor(GradePSFull(input).rgb, input.TextureCoordinates); }

technique Grade { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL GradePS(); } };

// What the mods draw into the game's picture (Game.Ui.Hud.AddUnder): UnderTexture, as large as the picture on the screen, its colors
// premultiplied. Over the world and the passes above; the HUD, the texts and the black round the spotlight stay as they are.
float UnderAmount;                 // 1: whole; less while the world's map pulls back from the place it was drawn over
Texture2D UnderTexture;
sampler2D UnderSampler : register(s3) = sampler_state { Texture = <UnderTexture>; };

float4 UnderPS(VertexShaderOutput input) : COLOR
{
    float2 uv = input.TextureCoordinates;
    float3 c = BaseColor(uv);
    float4 over = tex2D(UnderSampler, uv) * UnderAmount;
    if (tex2D(EnhSampler, uv).a > 0.5 || PastSpotlight(c))
        over = float4(0.0, 0.0, 0.0, 0.0);
    return PassColor(saturate(c * (1.0 - over.a) + over.rgb), uv);
}

technique Under { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL UnderPS(); } };

float4 AtmospherePS(VertexShaderOutput input) : COLOR { return PassColor(AtmospherePSFull(input).rgb, input.TextureCoordinates); }

technique Atmosphere { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL AtmospherePS(); } };
technique Sharp { pass P0 { PixelShader = compile PS_SHADERMODEL SharpPS(); } };
technique Scanlines { pass P0 { PixelShader = compile PS_SHADERMODEL ScanlinesPS(); } };
technique Crt { pass P0 { PixelShader = compile PS_SHADERMODEL CrtPS(); } };
technique Lcd { pass P0 { PixelShader = compile PS_SHADERMODEL LcdPS(); } };
technique Smooth { pass P0 { PixelShader = compile PS_SHADERMODEL SmoothPS(); } };
technique Eagle { pass P0 { PixelShader = compile PS_SHADERMODEL EaglePS(); } };
technique Scale2x { pass P0 { PixelShader = compile PS_SHADERMODEL Scale2xPS(); } };
technique Sai { pass P0 { PixelShader = compile PS_SHADERMODEL SaiPS(); } };
technique Super2xSai { pass P0 { PixelShader = compile PS_SHADERMODEL Super2xSaiPS(); } };
technique SuperEagle { pass P0 { PixelShader = compile PS_SHADERMODEL SuperEaglePS(); } };
technique Hq { pass P0 { PixelShader = compile PS_SHADERMODEL HqPS(); } };
technique Ntsc { pass P0 { PixelShader = compile PS_SHADERMODEL NtscPS(); } };

// ---------------------------------------------------------------- More filters

// Texel at integer texel coordinates (clamped to the picture).
float3 Tx(float2 t) { return tex2D(SpriteTextureSampler, (clamp(t, float2(0, 0), TextureSize - 1.0) + 0.5) / TextureSize).rgb; }

// Mitchell-Netravali cubic (B, C): Catmull-Rom (0, 1/2), Mitchell (1/3, 1/3), B-Spline (1, 0).
float Cubic(float x, float B, float C)
{
    x = abs(x);
    float x2 = x * x, x3 = x2 * x;
    float a = ((12.0 - 9.0 * B - 6.0 * C) * x3 + (-18.0 + 12.0 * B + 6.0 * C) * x2 + (6.0 - 2.0 * B)) / 6.0;
    float b = ((-B - 6.0 * C) * x3 + (6.0 * B + 30.0 * C) * x2 + (-12.0 * B - 48.0 * C) * x + (8.0 * B + 24.0 * C)) / 6.0;
    return x < 1.0 ? a : (x < 2.0 ? b : 0.0);
}

float3 CubicSample(float2 uv, float B, float C)
{
    float2 t = uv * TextureSize - 0.5;
    float2 i = floor(t), f = t - i;
    float3 col = float3(0, 0, 0);
    float total = 0.0;
    [unroll] for (int y = -1; y <= 2; y++)
        [unroll] for (int x = -1; x <= 2; x++)
        {
            float w = Cubic(x - f.x, B, C) * Cubic(y - f.y, B, C);
            col += Tx(i + float2(x, y)) * w;
            total += w;
        }
    return saturate(col / total);
}

float4 BicubicPS(VertexShaderOutput input) : COLOR { return float4(CubicSample(input.TextureCoordinates, 0.0, 0.75), 1.0); }
float4 CatmullRomPS(VertexShaderOutput input) : COLOR { return float4(CubicSample(input.TextureCoordinates, 0.0, 0.5), 1.0); }
float4 MitchellPS(VertexShaderOutput input) : COLOR { return float4(CubicSample(input.TextureCoordinates, 1.0 / 3.0, 1.0 / 3.0), 1.0); }
float4 BSplinePS(VertexShaderOutput input) : COLOR { return float4(CubicSample(input.TextureCoordinates, 1.0, 0.0), 1.0); }

// Lanczos (a = 3): six taps a side.
float Sinc(float x) { x = max(abs(x), 0.0001) * 3.14159265; return sin(x) / x; }
float Lanczos3W(float x) { return abs(x) < 3.0 ? Sinc(x) * Sinc(x / 3.0) : 0.0; }
float4 LanczosPS(VertexShaderOutput input) : COLOR
{
    float2 t = input.TextureCoordinates * TextureSize - 0.5;
    float2 i = floor(t), f = t - i;
    float3 col = float3(0, 0, 0);
    float total = 0.0;
    [unroll] for (int y = -2; y <= 3; y++)
        [unroll] for (int x = -2; x <= 3; x++)
        {
            float w = Lanczos3W(x - f.x) * Lanczos3W(y - f.y);
            col += Tx(i + float2(x, y)) * w;
            total += w;
        }
    return float4(saturate(col / total), 1.0);
}

// Scale3x (AdvMAME3x): each texel a 3 x 3 block, its corners and edges from the neighbours' agreement.
float4 Scale3xPS(VertexShaderOutput input) : COLOR
{
    float2 t = input.TextureCoordinates * TextureSize;
    float2 b = floor(t);
    float2 q = floor(frac(t) * 3.0);
    float3 A = Tx(b + float2(-1, -1)), B = Tx(b + float2(0, -1)), C = Tx(b + float2(1, -1));
    float3 D = Tx(b + float2(-1, 0)), E = Tx(b), F = Tx(b + float2(1, 0));
    float3 G = Tx(b + float2(-1, 1)), H = Tx(b + float2(0, 1)), I = Tx(b + float2(1, 1));
    float3 r = E;
    bool db = Eq(D, B), bf = Eq(B, F), dh = Eq(D, H), hf = Eq(H, F);
    if (q.y < 0.5)
    {
        if (q.x < 0.5) r = db && !bf && !dh ? D : E;
        else if (q.x < 1.5) r = (db && !bf && !dh && !Eq(E, C)) || (bf && !db && !hf && !Eq(E, A)) ? B : E;
        else r = bf && !db && !hf ? F : E;
    }
    else if (q.y < 1.5)
    {
        if (q.x < 0.5) r = (db && !bf && !dh && !Eq(E, G)) || (dh && !db && !hf && !Eq(E, A)) ? D : E;
        else if (q.x > 1.5) r = (bf && !db && !hf && !Eq(E, I)) || (hf && !dh && !bf && !Eq(E, C)) ? F : E;
    }
    else
    {
        if (q.x < 0.5) r = dh && !db && !hf ? D : E;
        else if (q.x < 1.5) r = (dh && !db && !hf && !Eq(E, I)) || (hf && !dh && !bf && !Eq(E, G)) ? H : E;
        else r = hf && !dh && !bf ? F : E;
    }
    return float4(r, 1.0);
}

// xBRZ, worked out at the screen's own scale (any size: x2 ... x6 and past): each texel's four corners rounded where
// the colours across them say an edge goes through (the xBR family's weighted distances over a 4 x 4 window), a
// diagonal, a shallow or a steep line, anti-aliased over one screen pixel.
float Dist(float3 a, float3 b)
{
    float3 d = a - b;
    float y = dot(d, float3(0.299, 0.587, 0.114));
    float cb = 0.564 * (d.b - y), cr = 0.713 * (d.r - y);
    return sqrt(y * y * 4.0 + cb * cb + cr * cr);
}

// One corner (rotated so it is the bottom right one): E the texel, F right, H below, I diagonal; B above, D left,
// C up-right, G down-left; F4 two right, I4 right of I, H5 two below, I5 below I. p: the screen pixel in the
// texel, -0.5 .. 0.5, rotated the same. Returns the corner's colour and its coverage.
float4 XbrzCorner(float3 E, float3 F, float3 H, float3 I, float3 B, float3 D, float3 C, float3 G,
                  float3 F4, float3 I4, float3 H5, float3 I5, float2 p, float aa)
{
    float wd1 = Dist(E, C) + Dist(E, G) + Dist(I, F4) + Dist(I, H5) + 4.0 * Dist(H, F);
    float wd2 = Dist(H, D) + Dist(H, I5) + Dist(F, I4) + Dist(F, B) + 4.0 * Dist(E, I);
    bool edge = wd1 * 1.1 < wd2 && Dist(E, F) > 0.02 && Dist(E, H) > 0.02;
    float3 col = Dist(E, F) <= Dist(E, H) ? F : H;
    bool shallow = Dist(F, G) * 2.0 <= Dist(H, C) && Dist(E, G) > 0.02;   // the line runs along x
    bool steep = Dist(H, C) * 2.0 <= Dist(F, G) && Dist(E, C) > 0.02;     // ... along y
    float d = p.x + p.y - 0.5;                                            // the diagonal through the edges' middles
    if (shallow) d = max(d, (p.x + 2.0 * p.y - 1.0) / 2.236);
    if (steep) d = max(d, (2.0 * p.x + p.y - 1.0) / 2.236);
    return float4(col, edge ? smoothstep(-aa, aa, d) : 0.0);
}

float4 XbrzPS(VertexShaderOutput input) : COLOR
{
    float2 t = input.TextureCoordinates * TextureSize;
    float2 b = floor(t);
    float2 p = frac(t) - 0.5;
    float aa = 0.5 * TextureSize.x / OutputSize.x;   // half a screen pixel, in texels
    float3 A1 = Tx(b + float2(-1, -2)), B1 = Tx(b + float2(0, -2)), C1 = Tx(b + float2(1, -2));
    float3 A0 = Tx(b + float2(-2, -1)), A = Tx(b + float2(-1, -1)), Bc = Tx(b + float2(0, -1)), C = Tx(b + float2(1, -1)), C4 = Tx(b + float2(2, -1));
    float3 D0 = Tx(b + float2(-2, 0)), D = Tx(b + float2(-1, 0)), E = Tx(b), F = Tx(b + float2(1, 0)), F4 = Tx(b + float2(2, 0));
    float3 G0 = Tx(b + float2(-2, 1)), G = Tx(b + float2(-1, 1)), H = Tx(b + float2(0, 1)), I = Tx(b + float2(1, 1)), I4 = Tx(b + float2(2, 1));
    float3 G5 = Tx(b + float2(-1, 2)), H5 = Tx(b + float2(0, 2)), I5 = Tx(b + float2(1, 2));
    // bottom right, bottom left, top left, top right (each rotated to the bottom right)
    float4 br = XbrzCorner(E, F, H, I, Bc, D, C, G, F4, I4, H5, I5, p, aa);
    float4 bl = XbrzCorner(E, H, D, G, F, Bc, I, A, H5, G5, D0, G0, float2(p.y, -p.x), aa);
    float4 tl = XbrzCorner(E, D, Bc, A, H, F, G, C, D0, A0, B1, A1, -p, aa);
    float4 tr = XbrzCorner(E, Bc, F, C, D, H, A, I, B1, C1, F4, C4, float2(-p.y, p.x), aa);
    float3 c = E;
    c = lerp(c, br.rgb, br.a);
    c = lerp(c, bl.rgb, bl.a);
    c = lerp(c, tl.rgb, tl.a);
    c = lerp(c, tr.rgb, tr.a);
    return float4(c, 1.0);
}

// Sharpened smooth: bilinear, then contrast-adaptive sharpening (as AMD's CAS / FSR's RCAS) over the screen pixels.
float4 CasPS(VertexShaderOutput input) : COLOR
{
    float2 uv = input.TextureCoordinates;
    float2 o = 1.0 / OutputSize;
    float3 c = tex2D(SpriteTextureSampler, uv).rgb;
    float3 n = tex2D(SpriteTextureSampler, uv + float2(0, -o.y)).rgb, s = tex2D(SpriteTextureSampler, uv + float2(0, o.y)).rgb;
    float3 w = tex2D(SpriteTextureSampler, uv + float2(-o.x, 0)).rgb, e = tex2D(SpriteTextureSampler, uv + float2(o.x, 0)).rgb;
    float3 mn = min(c, min(min(n, s), min(w, e))), mx = max(c, max(max(n, s), max(w, e)));
    float3 amp = sqrt(saturate(min(mn, 1.0 - mx) / max(mx, 0.0001)));
    float3 wt = -amp / 5.0;
    return float4(saturate((c + (n + s + w + e) * wt) / (1.0 + 4.0 * wt)), 1.0);
}

// ---------------------------------------------------------------- More screen effects

// The picture under an effect: a filter's output as it is, else crisp pixels.
float3 Base(float2 uv) { return Filtered > 0.5 ? tex2D(SpriteTextureSampler, uv).rgb : SharpSample(uv); }

// A phosphor mask over the screen pixels: 0 aperture grille (stripes), 1 shadow mask (triads), 2 slot mask.
float3 PhosphorMask(float2 pos, float kind)
{
    float3 m = float3(0.7, 0.7, 0.7);
    float row = floor(pos.y);
    float x = fmod(floor(pos.x) + (kind > 0.5 && kind < 1.5 ? fmod(row, 2.0) * 1.5 : 0.0), 3.0);
    if (kind > 1.5 && fmod(floor(pos.x / 3.0) + floor(row / 2.0), 2.0) < 1.0 && fmod(row, 2.0) < 1.0) return float3(0.55, 0.55, 0.55);
    if (x < 1.0) m.r = 1.25; else if (x < 2.0) m.g = 1.25; else m.b = 1.25;
    return m;
}

float3 Scanline(float2 uv, float3 c)
{
    float y = frac(uv.y * SourceSize.y) - 0.5;
    float lum = dot(c, float3(0.299, 0.587, 0.114));
    return c * lerp(0.55, 1.0, exp(-y * y * lerp(14.0, 7.0, lum)));
}

float4 ApertureGrillePS(VertexShaderOutput input) : COLOR
{
    float2 uv = input.TextureCoordinates;
    float3 c = Scanline(uv, Base(uv));
    return float4(saturate(c * PhosphorMask(uv * OutputSize, 0.0) * 1.1), 1.0);
}
float4 ShadowMaskPS(VertexShaderOutput input) : COLOR
{
    float2 uv = input.TextureCoordinates;
    float3 c = Scanline(uv, Base(uv));
    return float4(saturate(c * PhosphorMask(uv * OutputSize, 1.0) * 1.15), 1.0);
}
float4 SlotMaskPS(VertexShaderOutput input) : COLOR
{
    float2 uv = input.TextureCoordinates;
    float3 c = Scanline(uv, Base(uv));
    return float4(saturate(c * PhosphorMask(uv * OutputSize, 2.0) * 1.2), 1.0);
}

// CRT in the manner of Timothy Lottes's: curved glass, a soft horizontal beam over the line's pixels, a hard
// Gaussian scanline, a shadow mask, a little glow, linear light.
float3 Lin(float3 c) { return c * c; }
float4 CrtLottesPS(VertexShaderOutput input) : COLOR
{
    float2 uv = input.TextureCoordinates * 2.0 - 1.0;
    uv *= 1.0 + (uv.yx * uv.yx) * float2(0.031, 0.041);
    if (abs(uv.x) > 1.0 || abs(uv.y) > 1.0) return float4(0, 0, 0, 1);
    uv = uv * 0.5 + 0.5;
    float2 t = uv * SourceSize - 0.5;
    float2 i = floor(t), f = t - i;
    float3 col = float3(0, 0, 0);
    [unroll] for (int y = -1; y <= 1; y++)
    {
        float3 beam = float3(0, 0, 0);
        float lw = 0.0;
        [unroll] for (int x = -1; x <= 2; x++)
        {
            float dx = x - f.x;
            float w = exp2(-6.0 * dx * dx);   // (Lottes' hardPix at its sharpest: -3 blurred a big screen)
            beam += Lin(tex2D(SpriteTextureSampler, (i + float2(x, y) + 0.5) / SourceSize).rgb) * w;
            lw += w;
        }
        float dy = y - f.y;
        col += beam / lw * exp2(-12.0 * dy * dy);
    }
    col *= PhosphorMask(input.TextureCoordinates * OutputSize, 1.0);
    float3 glow = Lin(tex2D(SpriteTextureSampler, uv).rgb) * 0.12;
    col = sqrt(saturate(col * 1.35 + glow));
    float2 v = uv * (1.0 - uv.yx);
    col *= pow(saturate(v.x * v.y * 18.0), 0.15);
    return float4(col, 1.0);
}

// Game Boy: four shades of green by brightness, a faint pixel grid.
float4 GameBoyPS(VertexShaderOutput input) : COLOR
{
    float2 uv = input.TextureCoordinates;
    float lum = dot(Base(uv), float3(0.299, 0.587, 0.114));
    float s = floor(saturate(pow(saturate(lum), 0.6) * 1.1) * 3.999);   // (the game's colours are dark: spread over the four shades)
    float3 c = s < 1.0 ? float3(0.06, 0.22, 0.06) : s < 2.0 ? float3(0.19, 0.38, 0.19) : s < 3.0 ? float3(0.55, 0.67, 0.06) : float3(0.61, 0.74, 0.06);
    float2 cell = frac(uv * SourceSize);
    float grid = (cell.x < 0.08 || cell.y < 0.08) ? 0.92 : 1.0;
    return float4(c * grid, 1.0);
}

// VHS: colour smeared sideways, soft picture, a band of noise rolling down, a little wobble.
float VhsHash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
float4 VhsPS(VertexShaderOutput input) : COLOR
{
    float2 uv = input.TextureCoordinates;
    float row = floor(uv.y * SourceSize.y);
    uv.x += (VhsHash(float2(row, floor(Time * 30.0))) - 0.5) * 0.0012 + sin(uv.y * 40.0 + Time * 3.0) * 0.0008;
    float px = 1.0 / SourceSize.x;
    float yr = ToYiq(tex2D(SpriteTextureSampler, uv).rgb).x * 0.6
             + (ToYiq(tex2D(SpriteTextureSampler, uv - float2(px, 0)).rgb).x + ToYiq(tex2D(SpriteTextureSampler, uv + float2(px, 0)).rgb).x) * 0.2;
    float2 c = float2(0, 0);
    [unroll] for (int k = 0; k < 6; k++) c += ToYiq(tex2D(SpriteTextureSampler, uv - float2((k + 1.5) * px, 0)).rgb).yz;
    c /= 6.0;
    float band = smoothstep(0.02, 0.0, abs(frac(uv.y - Time * 0.07) - 0.5) - 0.48);
    yr += (VhsHash(uv * SourceSize + Time) - 0.5) * (0.012 + band * 0.12);
    float3 rgb = float3(yr + 0.956 * c.x + 0.621 * c.y, yr - 0.272 * c.x - 0.647 * c.y, yr - 1.106 * c.x + 1.703 * c.y);
    return float4(saturate(rgb * 0.95 + 0.03), 1.0);
}

// Bloom: the bright parts glow over their neighbours.
float4 BloomPS(VertexShaderOutput input) : COLOR
{
    float2 uv = input.TextureCoordinates;
    float3 c = Base(uv);
    float2 o = 1.5 / SourceSize;
    float3 g = float3(0, 0, 0);
    [unroll] for (int y = -2; y <= 2; y++)
        [unroll] for (int x = -2; x <= 2; x++)
        {
            float3 s = tex2D(SpriteTextureSampler, uv + float2(x, y) * o).rgb;
            g += max(s - 0.55, 0.0) * exp(-(x * x + y * y) / 4.0);
        }
    return float4(saturate(c + g * 0.22), 1.0);
}

float4 GrayscalePS(VertexShaderOutput input) : COLOR
{
    float l = dot(Base(input.TextureCoordinates), float3(0.299, 0.587, 0.114));
    return float4(l, l, l, 1.0);
}

float4 SepiaPS(VertexShaderOutput input) : COLOR
{
    float l = dot(Base(input.TextureCoordinates), float3(0.299, 0.587, 0.114));
    return float4(saturate(float3(l * 1.07, l * 0.85, l * 0.62) + 0.03), 1.0);
}

technique Bicubic { pass P0 { PixelShader = compile PS_SHADERMODEL BicubicPS(); } };
technique CatmullRom { pass P0 { PixelShader = compile PS_SHADERMODEL CatmullRomPS(); } };
technique Mitchell { pass P0 { PixelShader = compile PS_SHADERMODEL MitchellPS(); } };
technique BSpline { pass P0 { PixelShader = compile PS_SHADERMODEL BSplinePS(); } };
technique Lanczos { pass P0 { PixelShader = compile PS_SHADERMODEL LanczosPS(); } };
technique Scale3x { pass P0 { PixelShader = compile PS_SHADERMODEL Scale3xPS(); } };
technique Xbrz { pass P0 { PixelShader = compile PS_SHADERMODEL XbrzPS(); } };
technique Cas { pass P0 { PixelShader = compile PS_SHADERMODEL CasPS(); } };
technique ApertureGrille { pass P0 { PixelShader = compile PS_SHADERMODEL ApertureGrillePS(); } };
technique ShadowMask { pass P0 { PixelShader = compile PS_SHADERMODEL ShadowMaskPS(); } };
technique SlotMask { pass P0 { PixelShader = compile PS_SHADERMODEL SlotMaskPS(); } };
technique CrtLottes { pass P0 { PixelShader = compile PS_SHADERMODEL CrtLottesPS(); } };
technique GameBoy { pass P0 { PixelShader = compile PS_SHADERMODEL GameBoyPS(); } };
technique Vhs { pass P0 { PixelShader = compile PS_SHADERMODEL VhsPS(); } };
technique Bloom { pass P0 { PixelShader = compile PS_SHADERMODEL BloomPS(); } };
technique Grayscale { pass P0 { PixelShader = compile PS_SHADERMODEL GrayscalePS(); } };
technique Sepia { pass P0 { PixelShader = compile PS_SHADERMODEL SepiaPS(); } };

// The Brightness option (the last pass, its input at any size, no smoothing). Brighter: a curve that lifts the dark most,
// taken from the strongest of the three colors so that a color keeps its hue; black and full light stay. Darker: dimmed evenly.
float Brightness;   // 0.5 .. 1.5
float4 BrightnessPS(VertexShaderOutput input) : COLOR
{
    float3 c = tex2D(SpriteTextureSampler, input.TextureCoordinates).rgb;
    float top = max(max(c.r, c.g), max(c.b, 1.0 / 255.0));
    return float4(c * (Brightness > 1.0 ? pow(top, 1.0 / Brightness - 1.0) : Brightness), 1.0);
}

technique Brightness { pass P0 { PixelShader = compile PS_SHADERMODEL BrightnessPS(); } };

// ---------------------------------------------------------------- Multi-pass filters (Shaders.Chain: each pass's own
// size; SpriteTexture the pass before, Pass0Texture the chain's first pass, OrigTexture the game's picture)

Texture2D OrigTexture;
sampler2D OrigSampler = sampler_state { Texture = <OrigTexture>; MinFilter = Point; MagFilter = Point; MipFilter = None; AddressU = Clamp; AddressV = Clamp; };
Texture2D Pass0Texture;
sampler2D Pass0Sampler = sampler_state { Texture = <Pass0Texture>; MinFilter = Point; MagFilter = Point; MipFilter = None; AddressU = Clamp; AddressV = Clamp; };
float2 OrigSize;
float2 Pass0Size;

// nearest texel (the GLSL passes sample with filter_linear = false)
float4 NSrc(float2 uv) { return tex2D(SpriteTextureSampler, (floor(uv * TextureSize) + 0.5) / TextureSize); }
float4 NOrig(float2 uv) { return tex2D(OrigSampler, (floor(uv * OrigSize) + 0.5) / OrigSize); }
float4 NPass0(float2 uv) { return tex2D(Pass0Sampler, (floor(uv * Pass0Size) + 0.5) / Pass0Size); }

/*
	ScaleFX, by Sp00kyFox, 2017-03-01 (passes 0-4; ported from libretro's glsl-shaders, scalefx/)

	ScaleFX is an edge interpolation algorithm specialized in pixel art. It was originally intended as an improvement
	upon Scale3x but became a new filter in its own right. ScaleFX interpolates edges up to level 6 and makes smooth
	transitions between different slopes. The filtered picture will only consist of colours present in the original.

	Copyright (c) 2016 Sp00kyFox - ScaleFX@web.de

	Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated
	documentation files (the "Software"), to deal in the Software without restriction, including without limitation
	the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to
	permit persons to whom the Software is furnished to do so, subject to the following conditions:

	The above copyright notice and this permission notice shall be included in all copies or substantial portions of
	the Software.

	THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE
	WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR
	COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR
	OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
*/

#define SFX_CLR 0.5
#define SFX_SAA 1.0
#define SFX_SCN 1.0

// Reference: http://www.compuphase.com/cmetric.htm
float SfxDist(float3 A, float3 B)
{
    float r = 0.5 * (A.r + B.r);
    float3 d = A - B;
    float3 c = float3(2. + r, 4., 3. - r);
    return sqrt(dot(c * d, d)) / 3.;
}

float4 ScaleFx0PS(VertexShaderOutput input) : COLOR
{
    float2 uv = input.TextureCoordinates, px = 1.0 / TextureSize;
    float3 A = NSrc(uv + float2(-px.x, -px.y)).rgb, B = NSrc(uv + float2(0, -px.y)).rgb, C = NSrc(uv + float2(px.x, -px.y)).rgb;
    float3 E = NSrc(uv).rgb, F = NSrc(uv + float2(px.x, 0)).rgb;
    return float4(SfxDist(E, A), SfxDist(E, B), SfxDist(E, C), SfxDist(E, F));
}

// corner strength
float SfxStr(float d, float2 a, float2 b)
{
    float diff = a.x - a.y;
    float wght1 = max(SFX_CLR - d, 0.) / SFX_CLR;
    float wght2 = clamp((1. - d) + (min(a.x, b.x) + a.x > min(a.y, b.y) + a.y ? diff : -diff), 0., 1.);
    return (SFX_SAA == 1. || 2. * d < a.x + a.y) ? (wght1 * wght2) * (a.x * a.y) : 0.;
}

float4 ScaleFx1PS(VertexShaderOutput input) : COLOR
{
    float2 uv = input.TextureCoordinates, px = 1.0 / TextureSize;
    float4 A = NSrc(uv + float2(-px.x, -px.y)), B = NSrc(uv + float2(0, -px.y));
    float4 D = NSrc(uv + float2(-px.x, 0)), E = NSrc(uv), F = NSrc(uv + float2(px.x, 0));
    float4 G = NSrc(uv + float2(-px.x, px.y)), H = NSrc(uv + float2(0, px.y)), I = NSrc(uv + float2(px.x, px.y));
    float4 res;
    res.x = SfxStr(D.z, float2(D.w, E.y), float2(A.w, D.y));
    res.y = SfxStr(F.x, float2(E.w, E.y), float2(B.w, F.y));
    res.z = SfxStr(H.z, float2(E.w, H.y), float2(H.w, I.y));
    res.w = SfxStr(H.x, float2(D.w, H.y), float2(G.w, G.y));
    return res;
}

#define SFX_LE(x, y) (1. - step(y, x))
#define SFX_GE(x, y) (1. - step(x, y))
#define SFX_LEQ(x, y) step(x, y)
#define SFX_GEQ(x, y) step(y, x)
#define SFX_NOT(x) (1. - (x))

// corner dominance at junctions
float4 SfxDom(float3 x, float3 y, float3 z, float3 w)
{
    return 2. * float4(x.y, y.y, z.y, w.y) - (float4(x.x, y.x, z.x, w.x) + float4(x.z, y.z, z.z, w.z));
}

// necessary but not sufficient junction condition for orthogonal edges
float SfxClear(float2 crn, float2 a, float2 b)
{
    return (crn.x >= max(min(a.x, a.y), min(b.x, b.y))) && (crn.y >= max(min(a.x, b.y), min(b.x, a.y))) ? 1. : 0.;
}

float4 ScaleFx2PS(VertexShaderOutput input) : COLOR
{
    float2 uv = input.TextureCoordinates, px = 1.0 / TextureSize;
    // metric data (pass 0)
    float4 A = NPass0(uv + float2(-px.x, -px.y)), B = NPass0(uv + float2(0, -px.y));
    float4 D = NPass0(uv + float2(-px.x, 0)), E = NPass0(uv), F = NPass0(uv + float2(px.x, 0));
    float4 G = NPass0(uv + float2(-px.x, px.y)), H = NPass0(uv + float2(0, px.y)), I = NPass0(uv + float2(px.x, px.y));
    // strength data (pass 1)
    float4 As = NSrc(uv + float2(-px.x, -px.y)), Bs = NSrc(uv + float2(0, -px.y)), Cs = NSrc(uv + float2(px.x, -px.y));
    float4 Ds = NSrc(uv + float2(-px.x, 0)), Es = NSrc(uv), Fs = NSrc(uv + float2(px.x, 0));
    float4 Gs = NSrc(uv + float2(-px.x, px.y)), Hs = NSrc(uv + float2(0, px.y)), Is = NSrc(uv + float2(px.x, px.y));
    // strength & dominance junctions
    float4 jSx = float4(As.z, Bs.w, Es.x, Ds.y), jDx = SfxDom(As.yzw, Bs.zwx, Es.wxy, Ds.xyz);
    float4 jSy = float4(Bs.z, Cs.w, Fs.x, Es.y), jDy = SfxDom(Bs.yzw, Cs.zwx, Fs.wxy, Es.xyz);
    float4 jSz = float4(Es.z, Fs.w, Is.x, Hs.y), jDz = SfxDom(Es.yzw, Fs.zwx, Is.wxy, Hs.xyz);
    float4 jSw = float4(Ds.z, Es.w, Hs.x, Gs.y), jDw = SfxDom(Ds.yzw, Es.zwx, Hs.wxy, Gs.xyz);
    // majority vote for ambiguous dominance junctions
    float4 zero4 = float4(0, 0, 0, 0);
    float4 jx = min(SFX_GE(jDx, zero4) * (SFX_LEQ(jDx.yzwx, zero4) * SFX_LEQ(jDx.wxyz, zero4) + SFX_GE(jDx + jDx.zwxy, jDx.yzwx + jDx.wxyz)), 1.);
    float4 jy = min(SFX_GE(jDy, zero4) * (SFX_LEQ(jDy.yzwx, zero4) * SFX_LEQ(jDy.wxyz, zero4) + SFX_GE(jDy + jDy.zwxy, jDy.yzwx + jDy.wxyz)), 1.);
    float4 jz = min(SFX_GE(jDz, zero4) * (SFX_LEQ(jDz.yzwx, zero4) * SFX_LEQ(jDz.wxyz, zero4) + SFX_GE(jDz + jDz.zwxy, jDz.yzwx + jDz.wxyz)), 1.);
    float4 jw = min(SFX_GE(jDw, zero4) * (SFX_LEQ(jDw.yzwx, zero4) * SFX_LEQ(jDw.wxyz, zero4) + SFX_GE(jDw + jDw.zwxy, jDw.yzwx + jDw.wxyz)), 1.);
    // inject strength without creating new contradictions
    float4 res;
    res.x = min(jx.z + SFX_NOT(jx.y) * SFX_NOT(jx.w) * SFX_GE(jSx.z, 0.) * (jx.x + SFX_GE(jSx.x + jSx.z, jSx.y + jSx.w)), 1.);
    res.y = min(jy.w + SFX_NOT(jy.z) * SFX_NOT(jy.x) * SFX_GE(jSy.w, 0.) * (jy.y + SFX_GE(jSy.y + jSy.w, jSy.x + jSy.z)), 1.);
    res.z = min(jz.x + SFX_NOT(jz.w) * SFX_NOT(jz.y) * SFX_GE(jSz.x, 0.) * (jz.z + SFX_GE(jSz.x + jSz.z, jSz.y + jSz.w)), 1.);
    res.w = min(jw.y + SFX_NOT(jw.x) * SFX_NOT(jw.z) * SFX_GE(jSw.y, 0.) * (jw.w + SFX_GE(jSw.y + jSw.w, jSw.x + jSw.z)), 1.);
    // single pixel & end of line detection
    res = min(res * (float4(jx.z, jy.w, jz.x, jw.y) + SFX_NOT(res.wxyz * res.yzwx)), 1.);
    // output
    float4 clr;
    clr.x = SfxClear(float2(D.z, E.x), float2(D.w, E.y), float2(A.w, D.y));
    clr.y = SfxClear(float2(F.x, E.z), float2(E.w, E.y), float2(B.w, F.y));
    clr.z = SfxClear(float2(H.z, I.x), float2(E.w, H.y), float2(H.w, I.y));
    clr.w = SfxClear(float2(H.x, G.z), float2(D.w, H.y), float2(G.w, G.y));
    float4 h = float4(min(D.w, A.w), min(E.w, B.w), min(E.w, H.w), min(D.w, G.w));
    float4 v = float4(min(E.y, D.y), min(E.y, F.y), min(H.y, I.y), min(H.y, G.y));
    float4 orient = SFX_GE(h + float4(D.w, E.w, E.w, D.w), v + float4(E.y, E.y, H.y, H.y));   // orientation
    float4 hori = SFX_LE(h, v) * clr;   // horizontal edges
    float4 vert = SFX_GE(h, v) * clr;   // vertical edges
    return (res + 2. * hori + 4. * vert + 8. * orient) / 15.;
}

// extract first bool4 from float4 - corners
bool4 SfxCorn(float4 x) { return (bool4)floor(fmod(x * 15. + 0.5, 2.)); }
// extract second bool4 from float4 - horizontal edges
bool4 SfxHori(float4 x) { return (bool4)floor(fmod(x * 7.5 + 0.25, 2.)); }
// extract third bool4 from float4 - vertical edges
bool4 SfxVert(float4 x) { return (bool4)floor(fmod(x * 3.75 + 0.125, 2.)); }
// extract fourth bool4 from float4 - orientation
bool4 SfxOr(float4 x) { return (bool4)floor(fmod(x * 1.875 + 0.0625, 2.)); }

float4 ScaleFx3PS(VertexShaderOutput input) : COLOR
{
    float2 uv = input.TextureCoordinates, px = 1.0 / TextureSize;
    float4 E = NSrc(uv);
    float4 D = NSrc(uv + float2(-px.x, 0)), D0 = NSrc(uv + float2(-2 * px.x, 0)), D1 = NSrc(uv + float2(-3 * px.x, 0));
    float4 F = NSrc(uv + float2(px.x, 0)), F0 = NSrc(uv + float2(2 * px.x, 0)), F1 = NSrc(uv + float2(3 * px.x, 0));
    float4 B = NSrc(uv + float2(0, -px.y)), B0 = NSrc(uv + float2(0, -2 * px.y)), B1 = NSrc(uv + float2(0, -3 * px.y));
    float4 H = NSrc(uv + float2(0, px.y)), H0 = NSrc(uv + float2(0, 2 * px.y)), H1 = NSrc(uv + float2(0, 3 * px.y));
    // extract data
    bool4 Ec = SfxCorn(E), Eh = SfxHori(E), Ev = SfxVert(E), Eo = SfxOr(E);
    bool4 Dc = SfxCorn(D), Dh = SfxHori(D), Do = SfxOr(D), D0c = SfxCorn(D0), D0h = SfxHori(D0), D1h = SfxHori(D1);
    bool4 Fc = SfxCorn(F), Fh = SfxHori(F), Fo = SfxOr(F), F0c = SfxCorn(F0), F0h = SfxHori(F0), F1h = SfxHori(F1);
    bool4 Bc = SfxCorn(B), Bv = SfxVert(B), Bo = SfxOr(B), B0c = SfxCorn(B0), B0v = SfxVert(B0), B1v = SfxVert(B1);
    bool4 Hc = SfxCorn(H), Hv = SfxVert(H), Ho = SfxOr(H), H0c = SfxCorn(H0), H0v = SfxVert(H0), H1v = SfxVert(H1);
    // lvl1 corners (hori, vert)
    bool lvl1x = Ec.x && (Dc.z || Bc.z || SFX_SCN == 1.);
    bool lvl1y = Ec.y && (Fc.w || Bc.w || SFX_SCN == 1.);
    bool lvl1z = Ec.z && (Fc.x || Hc.x || SFX_SCN == 1.);
    bool lvl1w = Ec.w && (Dc.y || Hc.y || SFX_SCN == 1.);
    // lvl2 mid (left, right / up, down)
    bool2 lvl2x = bool2((Ec.x && Eh.y) && Dc.z, (Ec.y && Eh.x) && Fc.w);
    bool2 lvl2y = bool2((Ec.y && Ev.z) && Bc.w, (Ec.z && Ev.y) && Hc.x);
    bool2 lvl2z = bool2((Ec.w && Eh.z) && Dc.y, (Ec.z && Eh.w) && Fc.x);
    bool2 lvl2w = bool2((Ec.x && Ev.w) && Bc.z, (Ec.w && Ev.x) && Hc.y);
    // lvl3 corners (hori, vert)
    bool2 lvl3x = bool2(lvl2x.y && (Dh.y && Dh.x) && Fh.z, lvl2w.y && (Bv.w && Bv.x) && Hv.z);
    bool2 lvl3y = bool2(lvl2x.x && (Fh.x && Fh.y) && Dh.w, lvl2y.y && (Bv.z && Bv.y) && Hv.w);
    bool2 lvl3z = bool2(lvl2z.x && (Fh.w && Fh.z) && Dh.x, lvl2y.x && (Hv.y && Hv.z) && Bv.x);
    bool2 lvl3w = bool2(lvl2z.y && (Dh.z && Dh.w) && Fh.y, lvl2w.x && (Hv.x && Hv.w) && Bv.y);
    // lvl4 corners (hori, vert)
    bool2 lvl4x = bool2((Dc.x && Dh.y && Eh.x && Eh.y && Fh.x && Fh.y) && (D0c.z && D0h.w), (Bc.x && Bv.w && Ev.x && Ev.w && Hv.x && Hv.w) && (B0c.z && B0v.y));
    bool2 lvl4y = bool2((Fc.y && Fh.x && Eh.y && Eh.x && Dh.y && Dh.x) && (F0c.w && F0h.z), (Bc.y && Bv.z && Ev.y && Ev.z && Hv.y && Hv.z) && (B0c.w && B0v.x));
    bool2 lvl4z = bool2((Fc.z && Fh.w && Eh.z && Eh.w && Dh.z && Dh.w) && (F0c.x && F0h.y), (Hc.z && Hv.y && Ev.z && Ev.y && Bv.z && Bv.y) && (H0c.x && H0v.w));
    bool2 lvl4w = bool2((Dc.w && Dh.z && Eh.w && Eh.z && Fh.w && Fh.z) && (D0c.y && D0h.x), (Hc.w && Hv.x && Ev.w && Ev.x && Bv.w && Bv.x) && (H0c.y && H0v.z));
    // lvl5 mid (left, right / up, down)
    bool2 lvl5x = bool2(lvl4x.x && (F0h.x && F0h.y) && (D1h.z && D1h.w), lvl4y.x && (D0h.y && D0h.x) && (F1h.w && F1h.z));
    bool2 lvl5y = bool2(lvl4y.y && (H0v.y && H0v.z) && (B1v.w && B1v.x), lvl4z.y && (B0v.z && B0v.y) && (H1v.x && H1v.w));
    bool2 lvl5z = bool2(lvl4w.x && (F0h.w && F0h.z) && (D1h.y && D1h.x), lvl4z.x && (D0h.z && D0h.w) && (F1h.x && F1h.y));
    bool2 lvl5w = bool2(lvl4x.y && (H0v.x && H0v.w) && (B1v.z && B1v.y), lvl4w.y && (B0v.w && B0v.x) && (H1v.y && H1v.z));
    // lvl6 corners (hori, vert)
    bool2 lvl6x = bool2(lvl5x.y && (D1h.y && D1h.x), lvl5w.y && (B1v.w && B1v.x));
    bool2 lvl6y = bool2(lvl5x.x && (F1h.x && F1h.y), lvl5y.y && (B1v.z && B1v.y));
    bool2 lvl6z = bool2(lvl5z.x && (F1h.w && F1h.z), lvl5y.x && (H1v.y && H1v.z));
    bool2 lvl6w = bool2(lvl5z.y && (D1h.z && D1h.w), lvl5w.x && (H1v.x && H1v.w));
    // subpixels - 0 = E, 1 = D, 2 = D0, 3 = F, 4 = F0, 5 = B, 6 = B0, 7 = H, 8 = H0
    float4 crn;
    crn.x = (lvl1x && Eo.x || lvl3x.x && Eo.y || lvl4x.x && Do.x || lvl6x.x && Fo.y) ? 5. : (lvl1x || lvl3x.y && !Eo.w || lvl4x.y && !Bo.x || lvl6x.y && !Ho.w) ? 1. : lvl3x.x ? 3. : lvl3x.y ? 7. : lvl4x.x ? 2. : lvl4x.y ? 6. : lvl6x.x ? 4. : lvl6x.y ? 8. : 0.;
    crn.y = (lvl1y && Eo.y || lvl3y.x && Eo.x || lvl4y.x && Fo.y || lvl6y.x && Do.x) ? 5. : (lvl1y || lvl3y.y && !Eo.z || lvl4y.y && !Bo.y || lvl6y.y && !Ho.z) ? 3. : lvl3y.x ? 1. : lvl3y.y ? 7. : lvl4y.x ? 4. : lvl4y.y ? 6. : lvl6y.x ? 2. : lvl6y.y ? 8. : 0.;
    crn.z = (lvl1z && Eo.z || lvl3z.x && Eo.w || lvl4z.x && Fo.z || lvl6z.x && Do.w) ? 7. : (lvl1z || lvl3z.y && !Eo.y || lvl4z.y && !Ho.z || lvl6z.y && !Bo.y) ? 3. : lvl3z.x ? 1. : lvl3z.y ? 5. : lvl4z.x ? 4. : lvl4z.y ? 8. : lvl6z.x ? 2. : lvl6z.y ? 6. : 0.;
    crn.w = (lvl1w && Eo.w || lvl3w.x && Eo.z || lvl4w.x && Do.w || lvl6w.x && Fo.z) ? 7. : (lvl1w || lvl3w.y && !Eo.x || lvl4w.y && !Ho.w || lvl6w.y && !Bo.x) ? 1. : lvl3w.x ? 3. : lvl3w.y ? 5. : lvl4w.x ? 2. : lvl4w.y ? 8. : lvl6w.x ? 4. : lvl6w.y ? 6. : 0.;
    float4 mid;
    mid.x = (lvl2x.x && Eo.x || lvl2x.y && Eo.y || lvl5x.x && Do.x || lvl5x.y && Fo.y) ? 5. : lvl2x.x ? 1. : lvl2x.y ? 3. : lvl5x.x ? 2. : lvl5x.y ? 4. : (Ec.x && Dc.z && Ec.y && Fc.w) ? (Eo.x ? Eo.y ? 5. : 3. : 1.) : 0.;
    mid.y = (lvl2y.x && !Eo.y || lvl2y.y && !Eo.z || lvl5y.x && !Bo.y || lvl5y.y && !Ho.z) ? 3. : lvl2y.x ? 5. : lvl2y.y ? 7. : lvl5y.x ? 6. : lvl5y.y ? 8. : (Ec.y && Bc.w && Ec.z && Hc.x) ? (!Eo.y ? !Eo.z ? 3. : 7. : 5.) : 0.;
    mid.z = (lvl2z.x && Eo.w || lvl2z.y && Eo.z || lvl5z.x && Do.w || lvl5z.y && Fo.z) ? 7. : lvl2z.x ? 1. : lvl2z.y ? 3. : lvl5z.x ? 2. : lvl5z.y ? 4. : (Ec.z && Fc.x && Ec.w && Dc.y) ? (Eo.z ? Eo.w ? 7. : 1. : 3.) : 0.;
    mid.w = (lvl2w.x && !Eo.x || lvl2w.y && !Eo.w || lvl5w.x && !Bo.x || lvl5w.y && !Ho.w) ? 1. : lvl2w.x ? 5. : lvl2w.y ? 7. : lvl5w.x ? 6. : lvl5w.y ? 8. : (Ec.w && Hc.y && Ec.x && Bc.z) ? (!Eo.w ? !Eo.x ? 1. : 5. : 7.) : 0.;
    return (crn + 9. * mid) / 80.;
}

float4 ScaleFx4PS(VertexShaderOutput input) : COLOR
{
    float2 uv = input.TextureCoordinates;
    float4 E = NSrc(uv);
    float4 crn = floor(fmod(E * 80. + 0.5, 9.));
    float4 mid = floor(fmod(E * 8.888888 + 0.055555, 9.));
    // determine subpixel
    float2 fp = floor(3.0 * frac(uv * TextureSize));
    float sp = fp.y == 0. ? (fp.x == 0. ? crn.x : fp.x == 1. ? mid.x : crn.y) : (fp.y == 1. ? (fp.x == 0. ? mid.w : fp.x == 1. ? 0. : mid.y) : (fp.x == 0. ? crn.w : fp.x == 1. ? mid.z : crn.z));
    // output coordinate - 0 = E, 1 = D, 2 = D0, 3 = F, 4 = F0, 5 = B, 6 = B0, 7 = H, 8 = H0
    float2 res = sp == 0. ? float2(0., 0.) : sp == 1. ? float2(-1., 0.) : sp == 2. ? float2(-2., 0.) : sp == 3. ? float2(1., 0.) : sp == 4. ? float2(2., 0.) : sp == 5. ? float2(0, -1) : sp == 6. ? float2(0., -2.) : sp == 7. ? float2(0., 1.) : float2(0., 2.);
    return float4(NOrig(uv + res / TextureSize).rgb, 1.0);
}

/*
	Super-xBR, Copyright (c) 2015 Hyllian - sergiogdb@gmail.com (passes 0-2; ported from libretro's glsl-shaders,
	xbr/shaders/super-xbr/; the presets' last pass, a GPL Jinc2 resampler, replaced by this file's own Catmull-Rom)

	Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated
	documentation files (the "Software"), to deal in the Software without restriction, including without limitation
	the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to
	permit persons to whom the Software is furnished to do so, subject to the following conditions:

	The above copyright notice and this permission notice shall be included in all copies or substantial portions of
	the Software.

	THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE
	WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR
	COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR
	OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
*/

#define XBR_EDGE_STR 0.6
#define XBR_WEIGHT 1.0
#define XBR_ANTI_RINGING 1.0

float SxbrY(float3 color) { return dot(color, float3(.2126, .7152, .0722)); }
float SxbrDf(float A, float B) { return abs(A - B); }

float SxbrDwd(float wp1, float wp2, float wp3, float wp4, float wp5, float wp6, float b0, float b1, float c0, float c1, float c2, float d0, float d1, float d2, float d3, float e1, float e2, float e3, float f2, float f3)
{
    return (wp1 * (SxbrDf(c1, c2) + SxbrDf(c1, c0) + SxbrDf(e2, e1) + SxbrDf(e2, e3)) + wp2 * (SxbrDf(d2, d3) + SxbrDf(d0, d1)) + wp3 * (SxbrDf(d1, d3) + SxbrDf(d0, d2)) + wp4 * SxbrDf(d1, d2) + wp5 * (SxbrDf(c0, c2) + SxbrDf(e1, e3)) + wp6 * (SxbrDf(b0, b1) + SxbrDf(f2, f3)));
}

float SxbrHvwd(float wp1, float wp2, float wp3, float wp4, float wp5, float wp6, float i1, float i2, float i3, float i4, float e1, float e2, float e3, float e4)
{
    return (wp4 * (SxbrDf(i1, i2) + SxbrDf(i3, i4)) + wp1 * (SxbrDf(i1, e1) + SxbrDf(i2, e2) + SxbrDf(i3, e3) + SxbrDf(i4, e4)) + wp3 * (SxbrDf(i1, e2) + SxbrDf(i3, e4) + SxbrDf(e1, i2) + SxbrDf(e3, i4)));
}

float3 SxbrMin4(float3 a, float3 b, float3 c, float3 d) { return min(a, min(b, min(c, d))); }
float3 SxbrMax4(float3 a, float3 b, float3 c, float3 d) { return max(a, max(b, max(c, d))); }

// the shared core (mode 0): the 4 x 4 window's colours, the pass's weights
float3 SxbrCore(float3 P0, float3 P1, float3 P2, float3 P3, float3 B, float3 C, float3 H5, float3 I5, float3 D, float3 F4, float3 G, float3 I4,
                float3 E, float3 F, float3 H, float3 I, float wp1, float wp2, float wp3, float wp4, float wp5, float wp6, float weight1, float weight2)
{
    float b = SxbrY(B), c = SxbrY(C), d = SxbrY(D), e = SxbrY(E), f = SxbrY(F), g = SxbrY(G), h = SxbrY(H), i = SxbrY(I);
    float i4 = SxbrY(I4), p0 = SxbrY(P0), i5 = SxbrY(I5), p1 = SxbrY(P1), h5 = SxbrY(H5), p2 = SxbrY(P2), f4 = SxbrY(F4), p3 = SxbrY(P3);
    // Calc edgeness in diagonal directions.
    float d_edge = (SxbrDwd(wp1, wp2, wp3, wp4, wp5, wp6, d, b, g, e, c, p2, h, f, p1, h5, i, f4, i5, i4) - SxbrDwd(wp1, wp2, wp3, wp4, wp5, wp6, c, f4, b, f, i4, p0, e, i, p3, d, h, i5, g, h5));
    // Calc edgeness in horizontal/vertical directions.
    float hv_edge = (SxbrHvwd(wp1, wp2, wp3, wp4, wp5, wp6, f, i, e, h, c, i5, b, h5) - SxbrHvwd(wp1, wp2, wp3, wp4, wp5, wp6, e, f, h, i, d, f4, g, i4));
    float limits = XBR_EDGE_STR + 0.000001;
    float edge_strength = smoothstep(0.0, limits, abs(d_edge));
    // Filter weights. Two taps only.
    float4 w1 = float4(-weight1, weight1 + 0.5, weight1 + 0.5, -weight1);
    float4 w2 = float4(-weight2, weight2 + 0.25, weight2 + 0.25, -weight2);
    float3 c3 = (D + G) * w2.x + (E + H) * w2.y + (F + I) * w2.z + (F4 + I4) * w2.w;
    float3 c4 = (C + B) * w2.x + (F + E) * w2.y + (I + H) * w2.z + (I5 + H5) * w2.w;
    // Filtering and normalization in four direction generating four colors.
    float3 c1 = P2 * w1.x + H * w1.y + F * w1.z + P1 * w1.w;
    float3 c2 = P0 * w1.x + E * w1.y + I * w1.z + P3 * w1.w;
    // Smoothly blends the two strongest directions (one in diagonal and the other in vert/horiz direction).
    float3 color = lerp(lerp(c1, c2, step(0.0, d_edge)), lerp(c3, c4, step(0.0, hv_edge)), 1. - edge_strength);
    // Anti-ringing code.
    float3 min_sample = SxbrMin4(E, F, H, I) + (1. - XBR_ANTI_RINGING) * lerp((P2 - H) * (F - P1), (P0 - E) * (I - P3), step(0.0, d_edge));
    float3 max_sample = SxbrMax4(E, F, H, I) - (1. - XBR_ANTI_RINGING) * lerp((P2 - H) * (F - P1), (P0 - E) * (I - P3), step(0.0, d_edge));
    return clamp(color, min_sample, max_sample);
}

float4 SuperXbr0PS(VertexShaderOutput input) : COLOR
{
    float2 uv = input.TextureCoordinates * 1.0001;
    float dx = 1.0 / TextureSize.x, dy = 1.0 / TextureSize.y;
    float4 t1 = uv.xyxy + float4(-dx, -dy, 2.0 * dx, 2.0 * dy);
    float4 t2 = uv.xyxy + float4(0, -dy, dx, 2.0 * dy);
    float4 t3 = uv.xyxy + float4(-dx, 0, 2.0 * dx, dy);
    float4 t4 = uv.xyxy + float4(0, 0, dx, dy);
    float3 P0 = NSrc(t1.xy).rgb, P1 = NSrc(t1.zy).rgb, P2 = NSrc(t1.xw).rgb, P3 = NSrc(t1.zw).rgb;
    float3 B = NSrc(t2.xy).rgb, C = NSrc(t2.zy).rgb, H5 = NSrc(t2.xw).rgb, I5 = NSrc(t2.zw).rgb;
    float3 D = NSrc(t3.xy).rgb, F4 = NSrc(t3.zy).rgb, G = NSrc(t3.xw).rgb, I4 = NSrc(t3.zw).rgb;
    float3 E = NSrc(t4.xy).rgb, F = NSrc(t4.zy).rgb, H = NSrc(t4.xw).rgb, I = NSrc(t4.zw).rgb;
    return float4(SxbrCore(P0, P1, P2, P3, B, C, H5, I5, D, F4, G, I4, E, F, H, I,
                           2.0, 1.0, -1.0, 4.0, -1.0, 1.0, XBR_WEIGHT * 1.29633 / 10.0, XBR_WEIGHT * 1.75068 / 10.0 / 2.0), 1.0);
}

float4 SuperXbr1PS(VertexShaderOutput input) : COLOR
{
    float2 uv = input.TextureCoordinates * 1.0001;
    // (Source: pass 0, at the picture's size; Original: the picture)
    float2 fp = frac(uv * TextureSize);
    float2 dir = fp - float2(0.5, 0.5);
    if ((dir.x * dir.y) > 0.0)
        return (fp.x > 0.5) ? NSrc(uv) : NOrig(uv);
    float2 g1 = (fp.x > 0.5) ? float2(0.5 / TextureSize.x, 0.0) : float2(0.0, 0.5 / TextureSize.y);
    float2 g2 = (fp.x > 0.5) ? float2(0.0, 0.5 / TextureSize.y) : float2(0.5 / TextureSize.x, 0.0);
    float3 P0 = NOrig(uv - 3.0 * g1).rgb;
    float3 P1 = NSrc(uv - 3.0 * g2).rgb;
    float3 P2 = NSrc(uv + 3.0 * g2).rgb;
    float3 P3 = NOrig(uv + 3.0 * g1).rgb;
    float3 B = NSrc(uv - 2.0 * g1 - g2).rgb;
    float3 C = NOrig(uv - g1 - 2.0 * g2).rgb;
    float3 D = NSrc(uv - 2.0 * g1 + g2).rgb;
    float3 E = NOrig(uv - g1).rgb;
    float3 F = NSrc(uv - g2).rgb;
    float3 G = NOrig(uv - g1 + 2.0 * g2).rgb;
    float3 H = NSrc(uv + g2).rgb;
    float3 I = NOrig(uv + g1).rgb;
    float3 F4 = NOrig(uv + g1 - 2.0 * g2).rgb;
    float3 I4 = NSrc(uv + 2.0 * g1 - g2).rgb;
    float3 H5 = NOrig(uv + g1 + 2.0 * g2).rgb;
    float3 I5 = NSrc(uv + 2.0 * g1 + g2).rgb;
    return float4(SxbrCore(P0, P1, P2, P3, B, C, H5, I5, D, F4, G, I4, E, F, H, I,
                           8.0, 0.0, 0.0, 0.0, 0.0, 0.0, XBR_WEIGHT * 1.75068 / 10.0, XBR_WEIGHT * 1.29633 / 10.0 / 2.0), 1.0);
}

float4 SuperXbr2PS(VertexShaderOutput input) : COLOR
{
    float2 uv = input.TextureCoordinates * 1.0001;
    float dx = 1.0 / TextureSize.x, dy = 1.0 / TextureSize.y;
    float4 t1 = uv.xyxy + float4(-2.0 * dx, -2.0 * dy, dx, dy);
    float4 t2 = uv.xyxy + float4(-dx, -2.0 * dy, 0, dy);
    float4 t3 = uv.xyxy + float4(-2.0 * dx, -dy, dx, 0);
    float4 t4 = uv.xyxy + float4(-dx, -dy, 0, 0);
    float3 P0 = NSrc(t1.xy).rgb, P1 = NSrc(t1.zy).rgb, P2 = NSrc(t1.xw).rgb, P3 = NSrc(t1.zw).rgb;
    float3 B = NSrc(t2.xy).rgb, C = NSrc(t2.zy).rgb, H5 = NSrc(t2.xw).rgb, I5 = NSrc(t2.zw).rgb;
    float3 D = NSrc(t3.xy).rgb, F4 = NSrc(t3.zy).rgb, G = NSrc(t3.xw).rgb, I4 = NSrc(t3.zw).rgb;
    float3 E = NSrc(t4.xy).rgb, F = NSrc(t4.zy).rgb, H = NSrc(t4.xw).rgb, I = NSrc(t4.zw).rgb;
    return float4(SxbrCore(P0, P1, P2, P3, B, C, H5, I5, D, F4, G, I4, E, F, H, I,
                           1.0, 0.0, 2.0, 3.0, -2.0, 1.0, XBR_WEIGHT * 1.29633 / 10.0, XBR_WEIGHT * 1.75068 / 10.0 / 2.0), 1.0);
}

// The HUD at another size (ShaderPipeline.Hud.cs): its colors on black (SpriteTexture) and what they cover (OrigTexture), each
// through the filter, joined to go over the picture; no color brighter than what is covered (a filter draws an edge its own way in each).
float4 HudJoinPS(VertexShaderOutput input) : COLOR
{
    float cover = tex2D(OrigSampler, input.TextureCoordinates).r;
    return float4(min(tex2D(SpriteTextureSampler, input.TextureCoordinates).rgb, cover.xxx), cover);
}

technique HudJoin { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL HudJoinPS(); } };
technique ScaleFx0 { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL ScaleFx0PS(); } };
technique ScaleFx1 { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL ScaleFx1PS(); } };
technique ScaleFx2 { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL ScaleFx2PS(); } };
technique ScaleFx3 { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL ScaleFx3PS(); } };
technique ScaleFx4 { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL ScaleFx4PS(); } };
technique SuperXbr0 { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL SuperXbr0PS(); } };
technique SuperXbr1 { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL SuperXbr1PS(); } };
technique SuperXbr2 { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL SuperXbr2PS(); } };
