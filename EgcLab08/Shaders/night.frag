#version 330 core

in vec3 vWorldPos;
in vec3 vNormal;
in vec3 vBase;
in vec2 vUV;

uniform vec3 uViewPos;
uniform vec3 uAmbient;
uniform vec3 uMoonDir;
uniform vec3 uMoonColor;
uniform float uMoonStrength;

#define LAMPS 4
uniform vec3 uLampPos[4];
uniform float uLampPower[4];
uniform vec3 uLampColor;
uniform float uLampIntensity;

uniform vec3 uSpotPos;
uniform vec3 uSpotDir;
uniform float uSpotPower;
uniform float uSpotAngle;

uniform vec3 uAttenuation;
uniform bool uBlinn;
uniform float uKa;
uniform float uKd;
uniform float uKs;
uniform float uShininess;
uniform vec3 uSpecularTint;
uniform int uSurface;
uniform int uEmissionMode;
uniform int uLampIndex;
uniform float uWindowPower;
uniform float uWindowIntensity;
uniform float uFogDensity;
uniform vec3 uFogColor;
uniform float uWetness;

out vec4 FragColor;

float hash21(vec2 p)
{
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float attenuation(float d)
{
    float denominator = dot(uAttenuation, vec3(1.0, d, d * d));
    return 1.0 / max(denominator, 1e-5);
}

vec3 finishColor(vec3 linearColor)
{
    vec3 mapped = max(linearColor, vec3(0.0));
    mapped = mapped / (vec3(1.0) + mapped);
    vec3 low = 12.92 * mapped;
    vec3 high = 1.055 * pow(mapped, vec3(1.0 / 2.4)) - 0.055;
    return mix(low, high, step(vec3(0.0031308), mapped));
}

vec3 shadeLight(vec3 N, vec3 V, vec3 L, vec3 lightColor, float kd, float ks, float shine)
{
    float diffuse = max(dot(N, L), 0.0);
    float specular = 0.0;
    if (diffuse > 0.0)
    {
        if (uBlinn)
        {
            vec3 sum = L + V;
            float sumLength = length(sum);
            if (sumLength > 1e-6)
                specular = pow(max(dot(N, sum / sumLength), 0.0), 4.0 * shine);
        }
        else
        {
            vec3 R = reflect(-L, N);
            specular = pow(max(dot(R, V), 0.0), shine);
        }
    }
    return (kd * diffuse * vBase + ks * specular * uSpecularTint) * lightColor;
}

void main()
{
    if (uEmissionMode == 1)
    {
        int i = clamp(uLampIndex, 0, LAMPS - 1);
        vec3 glow = vBase * uLampPower[i] * uLampIntensity * 3.2;
        FragColor = vec4(finishColor(glow), 1.0);
        return;
    }

    vec3 base = vBase;
    float shine = uShininess;
    float ks = uKs;

    if (uSurface == 1)
    {
        vec2 cell = floor(vWorldPos.xz * 1.35);
        float grain = hash21(cell);
        float puddle = smoothstep(0.34, 0.78, grain);
        base *= 0.84 + 0.18 * grain;
        float wet = clamp(uWetness * puddle, 0.0, 1.0);
        ks *= 1.0 + 1.8 * wet;
        shine = mix(shine, 112.0, wet);
    }
    else if (uSurface == 2)
    {
        vec2 p = vWorldPos.xz * 1.7;
        vec2 f = fract(p);
        vec2 edge = min(f, 1.0 - f);
        vec2 aa = fwidth(p);
        vec2 interior = smoothstep(vec2(0.045) - aa, vec2(0.045) + aa, edge);
        float joint = interior.x * interior.y;
        float variation = 0.90 + 0.12 * hash21(floor(p));
        base *= mix(0.57, variation, joint);
    }
    else if (uSurface == 3)
    {
        base *= 0.94 + 0.06 * sin(vWorldPos.y * 28.0);
    }
    else if (uSurface == 4)
    {
        float grain = 0.92 + 0.08 * sin(vWorldPos.z * 36.0 + 1.2 * sin(vWorldPos.y * 5.0));
        base *= grain;
    }
    else if (uSurface == 5)
    {
        float tile = smoothstep(0.02, 0.07, abs(fract(vWorldPos.z * 1.15) - 0.5));
        base *= mix(0.64, 1.0, tile);
    }
    else if (uSurface == 6)
    {
        float ripple = 0.94 + 0.06 * sin(length((vUV - vec2(0.5)) * 2.0) * 28.0);
        base *= ripple;
        shine = max(shine, 76.0);
    }
    else if (uSurface == 7)
    {
        base *= 0.90 + 0.16 * hash21(floor(vWorldPos.xz * 5.0));
    }

    vec3 normal = normalize(vNormal);
    vec3 viewDelta = uViewPos - vWorldPos;
    float viewDistance = length(viewDelta);
    vec3 V = viewDistance > 1e-6 ? viewDelta / viewDistance : normal;

    // Ambientul descrie lumina indirecta a orasului si nu se stinge cu distanta.
    vec3 color = uAmbient * base * uKa;

    // Luna este directionala: aceeasi directie peste tot si fara atenuare.
    vec3 moonL = normalize(-uMoonDir);
    color += shadeLight(normal, V, moonL, uMoonColor * uMoonStrength, uKd, ks, shine);

    for (int i = 0; i < LAMPS; i++)
    {
        vec3 toLight = uLampPos[i] - vWorldPos;
        float d = length(toLight);
        if (d > 1e-5)
        {
            color += shadeLight(normal, V, toLight / d,
                uLampColor * uLampPower[i] * uLampIntensity * attenuation(d), uKd, ks, shine);
        }
    }

    // Spot-ul urmeaza camera. Dot-ul compara directia din sursa cu axa conului.
    vec3 toSpot = uSpotPos - vWorldPos;
    float ds = length(toSpot);
    if (ds > 1e-5 && uSpotPower > 1e-5)
    {
        vec3 L = toSpot / ds;
        float cosine = dot(-L, normalize(uSpotDir));
        float outer = cos(radians(uSpotAngle));
        float inner = cos(radians(uSpotAngle * 0.75));
        float cone = smoothstep(outer, inner, cosine);
        float falloff = attenuation(ds);
        color += shadeLight(normal, V, L, vec3(1.0, 0.91, 0.76) * uSpotPower * cone * falloff,
                            uKd, ks, shine);
    }

    // Ferestrele emit lumina separat de componenta reflectata a suprafetei.
    if (uEmissionMode == 2)
        color += vBase * uWindowPower * uWindowIntensity * 1.8;

    float fog = 1.0 - exp(-max(uFogDensity, 0.0) * viewDistance);
    color = mix(color, uFogColor, clamp(fog, 0.0, 0.92));
    FragColor = vec4(finishColor(color), 1.0);
}
