// HDRP's Lit surface with the slice's voxel colour rules. Lighting, shadows, GI and fog stay HDRP's.
// Building is scenes/building_baked.gdshader in merged-voxel mode, Cube and Fill are scenes/voxel_skin*.gdshader,
// Plain is a StandardMaterial3D of one colour.
#define GetSurfaceAndBuiltinData Orig_GetSurfaceAndBuiltinData
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/Lit/LitData.hlsl"
#undef GetSurfaceAndBuiltinData

float4 _SliceAmbient;
void SliceSetup() {}

#if defined(SLICE_BUILDING) || defined(SLICE_FACADE)
float4 _VoxelOrigin, _WinUnit, _WinAlign;
float _VoxelSize, _Salt, _Noise;
float _BubbleCut;
float _BubbleRadius;
float _BubbleCore;
float _VoxelAoStrength, _VoxelAoLightAffect, _WindowGlow, _ColorInside, _WinCount, _WinPaletteOn;
float4 _FinishRoughness, _WinGain;
float4 _WinColors[8];
float _WinEnds[8];

uint Rotl(uint x, uint k) { return (x << k) | (x >> (32u - k)); }

uint MurmurStep(uint k, uint h)
{
    k *= 0xcc9e2d51u;
    k = Rotl(k, 15u);
    k *= 0x1b873593u;
    h ^= k;
    h = Rotl(h, 13u);
    return h * 5u + 0xe6546b64u;
}

uint Fmix(uint h)
{
    h ^= h >> 16;
    h *= 0x85ebca6bu;
    h ^= h >> 13;
    h *= 0xc2b2ae35u;
    h ^= h >> 16;
    return h;
}

float JitterFactor(int3 c)
{
    uint h = 0x7F07C65u;
    h = MurmurStep((uint)c.x, h);
    h = MurmurStep((uint)c.y, h);
    h = MurmurStep((uint)c.z, h);
    h = MurmurStep((uint)_Salt, h);
    h = Fmix(h);
    float t = float(h % 1000u) / 1000.0 * 2.0 - 1.0;
    return 1.0 + t * _Noise;
}

uint WindowMix(uint x)
{
    x ^= x >> 16;
    x *= 2146121005u;
    x ^= x >> 15;
    x *= 2221713035u;
    x ^= x >> 16;
    return x;
}

uint WindowHash(float3 cellPoint, float3 n)
{
    float3 at = cellPoint - (1.0 - abs(n)) * _VoxelSize * 0.5;
    float2 u = at.y < 1.0 ? float2(1, 1) : _WinUnit.xy;
    float3 grid = float3((at.x - _WinAlign.x) / u.x, at.y / u.y, (at.z - _WinAlign.y) / u.x);
    int3 k = (int3)floor(grid);
    uint h = WindowMix((uint)k.x);
    h = WindowMix(h ^ (uint)k.y);
    return WindowMix(h ^ (uint)k.z);
}

float4 WindowPick(uint h)
{
    float u = float(h & 65535u) / 65536.0;
    int size = (int)_WinCount;
    int index = 0;
    for (int i = 0; i < 7; i++)
        if (i < size - 1 && u >= _WinEnds[i]) index = i + 1;
    float gain = lerp(_WinGain.x, _WinGain.y, float(h >> 16) / 65535.0);
    return float4(_WinColors[index].rgb, gain);
}
#endif

#if defined(SLICE_CUBE) || defined(SLICE_FILL) || defined(SLICE_STONE) || defined(SLICE_BIRD)
#include "Assets/Resources/Shaders/SkinCommon.hlsl"
// The Special K overload as he dies (scenes/voxel_skin.gdshader, CrocDeath.Overload): _Overload 0..1 lights a share
// of the cubes violet, flickering cube by cube; _Stone 0..1 turns him to stone from the feet up to _BodyTop (rest
// height), a ragged front cube by cube. The stone itself is scenes/stone_body.gdshaderinc's, one formula with the
// pieces he shatters into (SLICE_STONE).
float _Overload, _Stone, _BodyTop, _CrackleShare, _CrackleHz, _CrackleEnergy, _StoneVary, _StoneKeep;
float4 _OverloadColor, _StoneColor;
// Regeneration (scenes/rim.gdshader, laid over the kaiju's voxels while it heals; UpgradeCues): thin rings in
// _RegenTint run up the body and nothing between them is lit, so the hide stays readable. _RegenStrength 0: none.
float _RegenStrength;
float4 _RegenTint;
static const float REGEN_SPACING = 1.4, REGEN_SPEED = 4.0, REGEN_SHARP = 12.0, REGEN_GAIN = 2.5;
float3 RegenRings(float worldY)
{
    if (_RegenStrength <= 0.0)
        return 0.0;
    float ring = pow(0.5 + 0.5 * sin(worldY * REGEN_SPACING - _Time.y * REGEN_SPEED), REGEN_SHARP);
    return _RegenTint.rgb * _RegenStrength * ring * REGEN_GAIN;
}

float StoneHash(float3 p) { return frac(sin(dot(p, float3(12.9898, 78.233, 37.719))) * 43758.5453); }

// The stone for one cube: `tint` its own sRGB colour, `n` its 0..1 hash. Linear albedo.
float3 StoneRock(float3 tint, float n)
{
    float shade = dot(tint, float3(0.299, 0.587, 0.114));
    float3 rock = _StoneColor.rgb * (1.0 + (n - 0.5) * 2.0 * _StoneVary);
    return lerp(rock, rock * (0.6 + shade), _StoneKeep);
}

// The stone front at rest height `y` for a cube or point of hash `n`: 1 once the stone has reached it.
float Stoned(float y, float n)
{
    return _Stone > 0.0 ? step(y / _BodyTop, _Stone * 1.1 - 0.05 + (n - 0.5) * 0.1) : 0.0;
}
#endif

#if defined(SLICE_CUBE)
struct Cube
{
    float3 centre;
    float w0;
    float3 tint;
    float w1;
    uint bones;
    float3 cor;
    float corFlag;
};
StructuredBuffer<Cube> _Cubes;
float _CubeSize;
// Faint wounds (scenes/voxel_skin.gdshader wounds, SkinHits via CrocHide): xyz a point in the cubes' rest space (it
// rides the bones), w its strength (0 = none, fading over minutes). A cube within _WoundRadius of one darkens to a
// wet, dull mark of _WoundTint (linear).
float4 _Wounds[48];
float _WoundRadius;
float4 _WoundTint;
#define HAVE_MESH_MODIFICATION
AttributesMesh ApplyMeshModification(AttributesMesh input, float3 timeParameters)
{
#if UNITY_ANY_INSTANCING_ENABLED
    Cube c = _Cubes[input.instanceID];
#else
    Cube c = _Cubes[0];
#endif
    uint b0 = c.bones & 255u, b1 = (c.bones >> 8) & 255u, b2 = (c.bones >> 16) & 255u;
    float w0 = c.w0, w1 = c.w1, w2 = max(0.0, 1.0 - w0 - w1);
    float4x4 m0 = _Bones[b0], m1 = _Bones[b1], m2 = _Bones[b2];
    float4x4 blend = m0 * w0 + m1 * w1 + m2 * w2;
    float3 moved = mul(blend, float4(c.centre, 1)).xyz;
    float3x3 turn = Square(m0);
    if (c.corFlag > 0.5)
    {
        float4 q0 = ToQuat(turn);
        float4 q1 = ToQuat(Square(m1));
        float4 q2 = ToQuat(Square(m2));
        float4 q = normalize(q0 * w0 + q1 * (w1 * sign(dot(q0, q1) + 1e-6)) + q2 * (w2 * sign(dot(q0, q2) + 1e-6)));
        turn = FromQuat(q);
        moved = mul(turn, c.centre - c.cor) + mul(blend, float4(c.cor, 1)).xyz;
    }
    float3 local = input.positionOS * _CubeSize;
    float3 rest = c.centre + local;
    input.positionOS = Mirror(mul(_CrocWorld, float4(moved + mul(turn, local), 1)).xyz);
#ifdef ATTRIBUTES_NEED_NORMAL
    input.normalOS = normalize(Mirror(mul((float3x3)_CrocWorld, mul(turn, input.normalOS))));
#endif
#ifdef ATTRIBUTES_NEED_TANGENT
    input.tangentOS = float4(1, 0, 0, 1);
#endif
#ifdef ATTRIBUTES_NEED_COLOR
    input.color = float4(c.tint, 1);
#endif
#ifdef ATTRIBUTES_NEED_TEXCOORD0
    input.uv0 = rest.xy;
#endif
#ifdef ATTRIBUTES_NEED_TEXCOORD1
    // The cube's whole death in one flat value: its hash, + 2 once stoned, + 4 while its crackle is lit.
    float3 cell = floor(c.centre * 64.0);
    float n = StoneHash(cell);
    float lit = _Overload > 0.0 ? step(1.0 - _CrackleShare * _Overload, StoneHash(cell + floor(_Time.y * _CrackleHz))) : 0.0;
    input.uv1 = float2(rest.z, n + 2.0 * Stoned(c.centre.y, n) + 4.0 * lit);
#endif
    return input;
}
#endif

#if defined(SLICE_FILL)
#define HAVE_MESH_MODIFICATION
AttributesMesh ApplyMeshModification(AttributesMesh input, float3 timeParameters)
{
#if defined(ATTRIBUTES_NEED_TEXCOORD0) && defined(ATTRIBUTES_NEED_TEXCOORD1) && defined(ATTRIBUTES_NEED_COLOR)
    float w0 = input.uv0.x, w1 = input.uv0.y, w2 = max(0.0, 1.0 - w0 - w1);
    uint b0 = (uint)round(input.uv1.x * 255.0), b1 = (uint)round(input.uv1.y * 255.0), b2 = (uint)round(input.color.a * 255.0);
#else
    // The depth and shadow passes get no streams from HDRP's defines: main bone only is not enough, so they get them too.
    float w0 = 1.0, w1 = 0.0, w2 = 0.0;
    uint b0 = 0u, b1 = 0u, b2 = 0u;
#endif
    float4x4 m0 = _Bones[b0], m1 = _Bones[b1], m2 = _Bones[b2];
    float4x4 blend = m0 * w0 + m1 * w1 + m2 * w2;
    float3 rest = input.positionOS;
    float3x3 turn = Square(m0);
    float3x3 world = (float3x3)_CrocWorld;
    input.positionOS = Mirror(mul(_CrocWorld, float4(mul(blend, float4(rest, 1)).xyz, 1)).xyz);
#ifdef ATTRIBUTES_NEED_NORMAL
    input.normalOS = normalize(Mirror(mul(world, float3(turn._m01, turn._m11, turn._m21))));
#endif
#ifdef ATTRIBUTES_NEED_TANGENT
    input.tangentOS = float4(normalize(Mirror(mul(world, float3(turn._m00, turn._m10, turn._m20)))), 1);
#endif
#ifdef ATTRIBUTES_NEED_TEXCOORD0
    input.uv0 = rest.xy;
#endif
#ifdef ATTRIBUTES_NEED_TEXCOORD1
    input.uv1 = float2(rest.z, 0);
#endif
    return input;
}

float3 FacetNormal(FragInputs input, float3 positionRWS)
{
    float3 n = normalize(cross(ddy(positionRWS), ddx(positionRWS)));
    if (dot(n, -positionRWS) < 0) n = -n;
    float3 axisX = input.tangentToWorld[0], axisY = input.tangentToWorld[2], axisZ = input.tangentToWorld[1];
    float dx = dot(n, axisX), dy = dot(n, axisY), dz = dot(n, axisZ);
    float ax = abs(dx), ay = abs(dy), az = abs(dz);
    if (ax >= ay && ax >= az) return normalize(axisX) * sign(dx);
    if (ay >= az) return normalize(axisY) * sign(dy);
    return normalize(axisZ) * sign(dz);
}
#endif

#if defined(SLICE_DEBRIS)
struct Particle
{
    float3 pos;
    uint color;
    float3 vel;
    uint seed;
};
StructuredBuffer<Particle> _Particles;
#define HAVE_MESH_MODIFICATION
AttributesMesh ApplyMeshModification(AttributesMesh input, float3 timeParameters)
{
#if UNITY_ANY_INSTANCING_ENABLED
    Particle p = _Particles[input.instanceID];
#else
    Particle p = _Particles[0];
#endif
    // Broken pieces, not gravel: mostly small, a few big lumps (scenes/debris_field.gd's mix of sizes).
    uint sized = (p.seed >> 16) & 255u;
    float grain = sized < 20u ? 2.6 : 0.6 + float(sized) / 255.0;
    input.positionOS = p.color == 0u ? float3(0, -1000, 0) : p.pos + input.positionOS * grain;
#ifdef ATTRIBUTES_NEED_TANGENT
    input.tangentOS = float4(1, 0, 0, 1);
#endif
#ifdef ATTRIBUTES_NEED_COLOR
    input.color = float4(float3(p.color & 255u, (p.color >> 8) & 255u, (p.color >> 16) & 255u) / 255.0, 1);
#endif
    return input;
}
#endif

#if defined(SLICE_GROUND) || defined(SLICE_STONE) || defined(SLICE_BIRD)
#include "Assets/Resources/Shaders/CityGround.hlsl"
#endif

#if defined(SLICE_STONE)
// scenes/death_stone.gdshader: the jagged chunks he shatters into (DeathView). Per piece (Godot axes): its turn's
// columns scaled to its size, its middle in their w, and in tint its own sRGB colour with a 0..1 hash in alpha.
// The pattern is in the chunk's own space at world size, shifted by the hash, nudged inside the facet; uv1.y names
// the facet's plane for sd_plane (0 xz, 1 zy, 2 xy), all flat across a facet.
struct Piece
{
    float4 col0, col1, col2, tint;
};
StructuredBuffer<Piece> _Pieces;
float _StoneVoxel;
#define HAVE_MESH_MODIFICATION
AttributesMesh ApplyMeshModification(AttributesMesh input, float3 timeParameters)
{
#if UNITY_ANY_INSTANCING_ENABLED
    Piece p = _Pieces[input.instanceID];
#else
    Piece p = _Pieces[0];
#endif
    float3 v = input.positionOS;
    float size = length(p.col0.xyz);
#ifdef ATTRIBUTES_NEED_NORMAL
    float3 n = input.normalOS;
    input.normalOS = normalize(Mirror(p.col0.xyz * n.x + p.col1.xyz * n.y + p.col2.xyz * n.z));
#else
    float3 n = float3(0, 1, 0);
#endif
    input.positionOS = Mirror(p.col0.xyz * v.x + p.col1.xyz * v.y + p.col2.xyz * v.z + float3(p.col0.w, p.col1.w, p.col2.w));
    float3 q = v * size - n * 0.001 + p.tint.a * float3(47.0, 31.0, 59.0);
    float3 a = abs(n);
#ifdef ATTRIBUTES_NEED_TANGENT
    input.tangentOS = float4(1, 0, 0, 1);
#endif
#ifdef ATTRIBUTES_NEED_COLOR
    input.color = p.tint;
#endif
#ifdef ATTRIBUTES_NEED_TEXCOORD0
    input.uv0 = q.xy;
#endif
#ifdef ATTRIBUTES_NEED_TEXCOORD1
    input.uv1 = float2(q.z, a.y > 0.5 ? 0.0 : a.x > a.z ? 1.0 : 2.0);
#endif
    return input;
}
#endif

#if defined(SLICE_FACADE)
#include "Assets/Resources/Shaders/Facade.hlsl"
// The far skyline (CitySkyline: uv0.x = style + 16 x code; 0 near, 1 far, 2 + i the far box i's fall) and
// SkylineRampage's falls (skyline_rampage.gd _draw_tower), two entries per far box: (base x, y, z in Godot axes,
// its tower's height) and (share of the fall q, -1 standing; dir +-1; 1 once gone). A falling tower sinks
// height x q^2 into its footprint, leaning TILT x q^2 away from the blow about Godot's BACK, which turns x and y
// alone, so the same formulas hold in Unity's mirrored axes; a gone one folds away under the ground.
StructuredBuffer<float4> _FarFalls;
float _FarTilt;
// FarHaze (far_haze.gdshaderinc): the far skyline's own haze (per metre from start) and its height fog.
float4 _FarHaze;       // haze, start, base, base_height
float4 _FarHazeColor;  // linear

float FacadeCode(float x) { return floor((x + 8.0) / 16.0); }

// The fall of far box `index` now: x the sink, y the lean angle, z 1 once gone; w 0 if it stands.
float4 FarFall(float index, out float3 base)
{
    float4 a = _FarFalls[(uint)index * 2u], b = _FarFalls[(uint)index * 2u + 1u];
    base = float3(a.x, a.y, -a.z);
    float q = max(b.x, 0.0);
    return float4(a.w * q * q, -_FarTilt * q * q * b.y, b.z, b.x < 0.0 ? 0.0 : 1.0);
}

float2 Turned(float2 v, float angle)
{
    float c = cos(angle), s = sin(angle);
    return float2(v.x * c - v.y * s, v.x * s + v.y * c);
}

#define HAVE_MESH_MODIFICATION
AttributesMesh ApplyMeshModification(AttributesMesh input, float3 timeParameters)
{
    float code = FacadeCode(input.uv0.x);
    if (code < 1.5) return input;
    float3 base;
    float4 fall = FarFall(code - 2.0, base);
    if (fall.w < 0.5) return input;
    if (fall.z > 0.5)
    {
        input.positionOS = base - float3(0, 50, 0) + (input.positionOS - base) * 0.001;
        return input;
    }
    float3 v = input.positionOS - base;
    input.positionOS = base + float3(Turned(v.xy, fall.y), v.z) - float3(0, fall.x, 0);
#ifdef ATTRIBUTES_NEED_NORMAL
    input.normalOS = float3(Turned(input.normalOS.xy, fall.y), input.normalOS.z);
#endif
    return input;
}

// Where a far box's point and normal (Godot axes, as drawn) stood before its fall, so its windows ride with it.
void FarStood(float code, inout float3 at, inout float3 n)
{
    if (code < 1.5) return;
    float3 base;
    float4 fall = FarFall(code - 2.0, base);
    if (fall.w < 0.5) return;
    base.z = -base.z;
    float3 v = at - base + float3(0, fall.x, 0);
    at = base + float3(Turned(v.xy, -fall.y), v.z);
    n = float3(Turned(n.xy, -fall.y), n.z);
}

float FarHazeShare(float dist, float height)
{
    float f = clamp(1.0 - exp(-max(dist - _FarHaze.y, 0.0) * _FarHaze.x), 0.0, 0.94);
    float foot = _FarHaze.z * exp(-max(height, 0.0) / _FarHaze.w);
    return clamp(f + (1.0 - f) * foot * smoothstep(_FarHaze.y * 0.5, _FarHaze.y, dist), 0.0, 0.97);
}
#endif

#if defined(SLICE_BIRD)
// scenes/bird.gdshader: a creature of WildlifeView (gull, pigeon, the whale). Per instance (Godot axes): its basis
// columns (scale in them) with its position in their w, and in custom its beat phase (0..1) and beat on/off (0: perched
// or gliding, the wings held; always 0 on the whale). The wings beat in the vertex stage: uv0.x is a vertex's share of
// the way out along a wing (Godot's COLOR.r). The city's surface grain sits on it in model space (uv0.xy, uv1.x).
struct BirdPose
{
    float4 col0, col1, col2, custom;
};
StructuredBuffer<BirdPose> _Birds;
float4 _BirdColor;
float _BirdRoughness, _FlapRate, _FlapLift;
#define HAVE_MESH_MODIFICATION
AttributesMesh ApplyMeshModification(AttributesMesh input, float3 timeParameters)
{
#if UNITY_ANY_INSTANCING_ENABLED
    BirdPose p = _Birds[input.instanceID];
#else
    BirdPose p = _Birds[0];
#endif
    float3 v = input.positionOS;
    float3 local = v;
    float beat = sin(timeParameters.x * _FlapRate + p.custom.x * 6.2832) * p.custom.y;
    v.y += beat * _FlapLift * input.uv0.x * abs(v.x);
    input.positionOS = Mirror(p.col0.xyz * v.x + p.col1.xyz * v.y + p.col2.xyz * v.z + float3(p.col0.w, p.col1.w, p.col2.w));
#ifdef ATTRIBUTES_NEED_NORMAL
    // The normal matrix (inverse transpose) of a turn times a scale: each column over its own length squared.
    float3 n = input.normalOS;
    float3 c0 = p.col0.xyz / dot(p.col0.xyz, p.col0.xyz), c1 = p.col1.xyz / dot(p.col1.xyz, p.col1.xyz), c2 = p.col2.xyz / dot(p.col2.xyz, p.col2.xyz);
    input.normalOS = normalize(Mirror(c0 * n.x + c1 * n.y + c2 * n.z));
#endif
#ifdef ATTRIBUTES_NEED_TANGENT
    input.tangentOS = float4(1, 0, 0, 1);
#endif
#ifdef ATTRIBUTES_NEED_COLOR
    input.color = 1.0;
#endif
    input.uv0 = local.xy;
#ifdef ATTRIBUTES_NEED_TEXCOORD1
    input.uv1 = float2(local.z, 0.0);
#endif
    return input;
}
#endif
void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData surfaceData, out BuiltinData builtinData)
{
    Orig_GetSurfaceAndBuiltinData(input, V, posInput, surfaceData, builtinData);
#if defined(SLICE_BUILDING) && SHADERPASS != SHADERPASS_SHADOWS
    // The camera bubble (D-283): cut in every view pass, never in the shadow's. Nothing is ever
    // drawn inside the core, a toppling piece swinging through the eye included.
    if (length(GetCameraRelativePositionWS(posInput.positionWS)) < max(_BubbleRadius * _BubbleCut, _BubbleCore))
        discard;
#endif
#if SHADERPASS == SHADERPASS_GBUFFER || SHADERPASS == SHADERPASS_FORWARD
    float3 n = input.tangentToWorld[2];
    float3 albedo = 1.0;
    float roughness = 0.9;
    float ao = 1.0;
    float3 emission = 0.0;

    #if defined(SLICE_BUILDING)
    float3 model = TransformWorldToObject(posInput.positionWS);
    float3 modelN = TransformWorldToObjectNormal(n);
    model.z = -model.z;
    modelN.z = -modelN.z;
    float3 windowPoint = model - modelN * (_VoxelSize * 0.5);
    int3 cell = (int3)round((windowPoint - _VoxelOrigin.xyz) / _VoxelSize);
    float3 srgb = round(saturate(input.color.rgb * JitterFactor(cell)) * 255.0) / 255.0;
    albedo = SRGBToLinear(srgb);
    if (!input.isFrontFace)
    {
        n = -n;
        albedo *= _ColorInside;
    }
    else
    {
        float lit = 1.0 - input.color.a;
        float a = input.color.a * 255.0;
        if (a > 0.5 && a < 1.5)
        {
            lit = 1.0;
            if (_WinPaletteOn > 0.5)
            {
                float4 w = WindowPick(WindowHash(windowPoint, modelN));
                albedo = w.rgb;
                lit = w.a;
            }
        }
        ao = lerp(1.0, input.texCoord0.x, _VoxelAoStrength);
        int finish = clamp((int)(input.texCoord0.y + 0.5), 0, 2);
        roughness = _FinishRoughness[finish];
        emission = albedo * _WindowGlow * lit;
        albedo *= lerp(1.0, ao, _VoxelAoLightAffect);
    }
    #elif defined(SLICE_CUBE)
    albedo = SRGBToLinear(input.color.rgb) * HideGrain(float3(input.texCoord0.xy, input.texCoord1.x));
    float code = input.texCoord1.y;
    float crackle = code > 3.5 ? 1.0 : 0.0;
    code -= 4.0 * crackle;
    float stoned = code > 1.5 ? 1.0 : 0.0;
    albedo = lerp(albedo, StoneRock(input.color.rgb, code - 2.0 * stoned), stoned);
    roughness = lerp(_KaijuRoughness, 1.0, stoned);
    float3 woundRest = float3(input.texCoord0.xy, input.texCoord1.x);
    float mark = 0.0;
    for (int w = 0; w < 48; w++)
    {
        if (_Wounds[w].w <= 0.0)
            continue;
        // A ragged edge: the radius wobbles with the point's own position, the same every frame.
        float wobble = 0.75 + 0.5 * frac(sin(dot(floor(woundRest / (_WoundRadius * 0.35)), float3(12.9, 78.2, 37.7))) * 43758.5);
        float d = distance(woundRest, _Wounds[w].xyz) / (_WoundRadius * wobble);
        mark = max(mark, _Wounds[w].w * (1.0 - smoothstep(0.55, 1.0, d)));
    }
    albedo = lerp(albedo, _WoundTint.rgb, mark * 0.8);
    roughness = lerp(roughness, 0.3, mark);
    emission = _OverloadColor.rgb * _CrackleEnergy * _Overload * crackle * (1.0 - 0.6 * stoned);
    #elif defined(SLICE_FILL)
    n = FacetNormal(input, posInput.positionWS);
    float3 fillRest = float3(input.texCoord0.xy, input.texCoord1.x);
    albedo = SRGBToLinear(input.color.rgb) * HideGrain(fillRest);
    float fillN = StoneHash(floor(fillRest * 64.0));
    float fillStoned = Stoned(fillRest.y, fillN);
    albedo = lerp(albedo, StoneRock(input.color.rgb, fillN), fillStoned);
    roughness = _KaijuRoughness;
    #elif defined(SLICE_STONE)
    float3 q = float3(input.texCoord0.xy, input.texCoord1.x);
    float plane = input.texCoord1.y;
    float2 pc = sd_cell(plane < 0.5 ? q.xz : plane < 1.5 ? float2(q.z, q.y) : q.xy);
    float3 col = StoneRock(input.color.rgb, StoneHash(floor(q / max(0.001, _StoneVoxel))));
    float crack = abs(sd_vn(pc / 0.45 + 17.0) - 0.5);
    col *= 1.0 - 0.35 * (1.0 - smoothstep(0.012, 0.03, crack));
    col *= 1.0 + (sd_fbm(pc, 1.3) - 0.5) * 0.3;
    albedo = col * sd_grain(q, -TransformWorldToView(posInput.positionWS).z);
    roughness = 1.0;
    #elif defined(SLICE_DEBRIS)
    albedo = SRGBToLinear(input.color.rgb);
    #elif defined(SLICE_BIRD)
    if (!input.isFrontFace) n = -n;
    float3 birdAt = float3(input.texCoord0.xy, input.texCoord1.x);
    albedo = _BirdColor.rgb * sd_grain(birdAt + 0.001, -TransformWorldToView(posInput.positionWS).z);
    roughness = _BirdRoughness;
    #elif defined(SLICE_FACADE)
    float3 facadeAt = TransformWorldToObject(posInput.positionWS);
    float3 facadeN = TransformWorldToObjectNormal(n);
    facadeAt.z = -facadeAt.z;
    facadeN.z = -facadeN.z;
    float facadeCode = FacadeCode(input.texCoord0.x);
    float facadeY = facadeAt.y;
    FarStood(facadeCode, facadeAt, facadeN);
    float2 facadeData = float2(input.texCoord0.x - 16.0 * facadeCode, input.texCoord0.y);
    FacadeSurface(facadeAt, facadeN, input.color, facadeData, input.texCoord1.xy, albedo, emission);
    if (facadeCode > 0.5)
    {
        // The far skyline fades by its own curve; lights burn through it more than walls do.
        float f = FarHazeShare(length(GetCameraRelativePositionWS(posInput.positionWS)), facadeY);
        albedo *= 1.0 - f;
        emission = emission * (1.0 - f * 0.6) + _FarHazeColor.rgb * f;
    }
    #elif defined(SLICE_PLAIN)
    // A plain mesh in the material's colour, rough (StandardMaterial3D: the settings preview's street and blocks).
    albedo = _BaseColor.rgb;
    #elif defined(SLICE_GROUND)
    float3 groundAt = TransformWorldToObject(posInput.positionWS);
    float3 groundN = TransformWorldToObjectNormal(n);
    groundAt.z = -groundAt.z;
    groundN.z = -groundN.z;
    float groundDepth = -TransformWorldToView(posInput.positionWS).z;
    CityGroundSurface(input.texCoord0.xy, input.texCoord1.xy, groundAt, groundN, groundDepth, dot(n, V), albedo, roughness, emission);
    #endif

    #if defined(SLICE_CUBE) || defined(SLICE_FILL)
    emission += RegenRings(GetAbsolutePositionWS(posInput.positionWS).y);
    #endif
    surfaceData.baseColor = albedo;
    surfaceData.normalWS = n;
    surfaceData.geomNormalWS = n;
    surfaceData.perceptualSmoothness = 1.0 - roughness;
    surfaceData.metallic = 0.0;
    surfaceData.ambientOcclusion = ao;
    surfaceData.specularOcclusion = 1.0;
    // Godot's flat ambient and emission, in display units: HDRP multiplies the exposure back in.
    builtinData.bakeDiffuseLighting = _SliceAmbient.rgb * albedo * ao * GetInverseCurrentExposureMultiplier();
    builtinData.backBakeDiffuseLighting = 0.0;
    builtinData.emissiveColor = emission * GetInverseCurrentExposureMultiplier();
#endif
}
