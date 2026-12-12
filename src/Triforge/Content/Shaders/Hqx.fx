/*
* HQ2x, HQ3x, HQ4x (the true hqx filters: their rules in the tables hq2x.png, hq3x.png, hq4x.png next to this file),
* ported to this effect file from libretro's glsl-shaders, hqx/shader-files/hqx-pass1.glsl and hqx-pass2.glsl.
* Kept in its own effect, apart from the game's other shaders, under its own licence.
*
* Copyright (C) 2003 Maxim Stepin ( maxst@hiend3d.com )
*
* Copyright (C) 2010 Cameron Zemek ( grom@zeminvaders.net )
*
* Copyright (C) 2014 Jules Blok ( jules@aerix.nl )
*
* This program is free software; you can redistribute it and/or
* modify it under the terms of the GNU Lesser General Public
* License as published by the Free Software Foundation; either
* version 2.1 of the License, or (at your option) any later version.
*
* This program is distributed in the hope that it will be useful,
* but WITHOUT ANY WARRANTY; without even the implied warranty of
* MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU
* Lesser General Public License for more details.
*
* You should have received a copy of the GNU Lesser General Public
* License along with this program (Shaders/Hqx/LICENSE-LGPL-2.1.txt); if not, write to the Free Software
* Foundation, Inc., 59 Temple Place, Suite 330, Boston, MA 02111-1307 USA
*/

#if OPENGL
#define PS_SHADERMODEL ps_3_0
#define VS_SHADERMODEL vs_3_0
#else
#define PS_SHADERMODEL ps_4_0_level_9_3
#define VS_SHADERMODEL vs_4_0_level_9_3
#endif

Texture2D SpriteTexture;
sampler2D SpriteTextureSampler = sampler_state { Texture = <SpriteTexture>; };
Texture2D OrigTexture;
sampler2D OrigSampler = sampler_state { Texture = <OrigTexture>; };
Texture2D LutTexture;
sampler2D LutSampler = sampler_state { Texture = <LutTexture>; };

float2 TextureSize;   // the pass's input
float2 OrigSize;      // the game's picture

float4x4 MatrixTransform;

struct QuadInput
{
    float4 Position : POSITION0;
    float4 Color : COLOR0;
    float2 TextureCoordinates : TEXCOORD0;
};

struct VertexShaderOutput
{
    float4 Position : SV_POSITION;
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

// nearest texel (the GLSL passes sample with filter_linear = false; the host's samplers are linear)
float4 NSrc(float2 uv) { return tex2D(SpriteTextureSampler, (floor(uv * TextureSize) + 0.5) / TextureSize); }
float4 NOrig(float2 uv) { return tex2D(OrigSampler, (floor(uv * OrigSize) + 0.5) / OrigSize); }

static const float3 yuv_threshold = float3(0.188235294, 0.02745098, 0.023529412);
static const float3 yuv_offset = float3(0.0, 0.5, 0.5);

// (GLSL's mat3 is by columns: these are its rows)
float3 Yuv(float3 c)
{
    return float3(dot(c, float3(0.299, 0.587, 0.114)), dot(c, float3(-0.169, -0.331, 0.5)), dot(c, float3(0.5, -0.419, -0.081)));
}

float Diff(float3 yuv1, float3 yuv2)
{
    bool3 res = abs((yuv1 + yuv_offset) - (yuv2 + yuv_offset)) > yuv_threshold;
    return (res.x || res.y || res.z) ? 1.0 : 0.0;
}

// Pass 1: the pixel's pattern (which of its 8 neighbours differ from it, and the 4 crosses).
float4 Hqx0PS(VertexShaderOutput input) : COLOR
{
    float2 uv = input.TextureCoordinates;
    float dx = 1.0 / TextureSize.x, dy = 1.0 / TextureSize.y;
    float3 w1 = Yuv(NSrc(uv + float2(-dx, -dy)).rgb);
    float3 w2 = Yuv(NSrc(uv + float2(0, -dy)).rgb);
    float3 w3 = Yuv(NSrc(uv + float2(dx, -dy)).rgb);
    float3 w4 = Yuv(NSrc(uv + float2(-dx, 0)).rgb);
    float3 w5 = Yuv(NSrc(uv).rgb);
    float3 w6 = Yuv(NSrc(uv + float2(dx, 0)).rgb);
    float3 w7 = Yuv(NSrc(uv + float2(-dx, dy)).rgb);
    float3 w8 = Yuv(NSrc(uv + float2(0, dy)).rgb);
    float3 w9 = Yuv(NSrc(uv + float2(dx, dy)).rgb);

    float3 pattern_1 = float3(Diff(w5, w1), Diff(w5, w2), Diff(w5, w3));
    float3 pattern_2 = float3(Diff(w5, w4), 0.0, Diff(w5, w6));
    float3 pattern_3 = float3(Diff(w5, w7), Diff(w5, w8), Diff(w5, w9));
    float4 cross = float4(Diff(w4, w2), Diff(w2, w6), Diff(w8, w4), Diff(w6, w8));

    float2 index;
    index.x = dot(pattern_1, float3(1, 2, 4)) + dot(pattern_2, float3(8, 0, 16)) + dot(pattern_3, float3(32, 64, 128));
    index.y = dot(cross, float4(1, 2, 4, 8));
    return float4(index / float2(255.0, 15.0), 0.0, 1.0);
}

// Pass 2: each sub-pixel blends the pixel and 3 neighbours by the table's weights for its pattern.
float4 HqxScale(float2 uv, float SCALE)
{
    float2 fp = frac(uv * TextureSize);
    float2 quad = sign(-0.5 + fp);
    float dx = 1.0 / TextureSize.x, dy = 1.0 / TextureSize.y;

    float3 p1 = NOrig(uv).rgb;
    float3 p2 = NOrig(uv + float2(dx, dy) * quad).rgb;
    float3 p3 = NOrig(uv + float2(dx, 0.0) * quad).rgb;
    float3 p4 = NOrig(uv + float2(0.0, dy) * quad).rgb;

    float2 index = floor(NSrc(uv).xy * float2(255.0, 15.0) + 0.5) * float2(1.0, SCALE * SCALE);
    index.y += dot(floor(fp * SCALE), float2(1.0, SCALE));

    float2 step = 1.0 / float2(256.0, 16.0 * (SCALE * SCALE));
    float2 offset = step / 2.0;
    float4 weights = tex2D(LutSampler, index * step + offset);
    float sum = dot(weights, float4(1.0, 1.0, 1.0, 1.0));
    float4 tmp = weights / sum;
    float3 res = tmp.x * p1 + tmp.y * p2 + tmp.z * p3 + tmp.w * p4;
    return float4(res, 1.0);
}

float4 Hqx2PS(VertexShaderOutput input) : COLOR { return HqxScale(input.TextureCoordinates, 2.0); }
float4 Hqx3PS(VertexShaderOutput input) : COLOR { return HqxScale(input.TextureCoordinates, 3.0); }
float4 Hqx4PS(VertexShaderOutput input) : COLOR { return HqxScale(input.TextureCoordinates, 4.0); }

technique Hqx0 { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL Hqx0PS(); } };
technique Hqx2 { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL Hqx2PS(); } };
technique Hqx3 { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL Hqx3PS(); } };
technique Hqx4 { pass P0 { VertexShader = compile VS_SHADERMODEL QuadVS(); PixelShader = compile PS_SHADERMODEL Hqx4PS(); } };
