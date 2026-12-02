#version 330 core

in vec3 vWorldPos;

uniform vec3 uViewPos;
uniform vec3 uMoonDir;
uniform float uTime;

out vec4 FragColor;

float hash3(vec3 p)
{
    return fract(sin(dot(p, vec3(127.1, 311.7, 74.7))) * 43758.5453);
}

vec3 finishColor(vec3 linearColor)
{
    vec3 mapped = max(linearColor, vec3(0.0));
    mapped = mapped / (vec3(1.0) + mapped);
    vec3 low = 12.92 * mapped;
    vec3 high = 1.055 * pow(mapped, vec3(1.0 / 2.4)) - 0.055;
    return mix(low, high, step(vec3(0.0031308), mapped));
}

void main()
{
    vec3 ray = normalize(vWorldPos - uViewPos);
    float skyHeight = clamp(ray.y * 0.5 + 0.5, 0.0, 1.0);
    vec3 horizon = vec3(0.025, 0.038, 0.075);
    vec3 zenith = vec3(0.003, 0.008, 0.028);
    vec3 color = mix(horizon, zenith, smoothstep(0.12, 0.92, skyHeight));
    float cityGlow = exp(-abs(ray.y + 0.03) * 10.0) * exp(-abs(ray.x) * 1.2);
    color += vec3(0.012, 0.010, 0.009) * cityGlow;

    vec3 moonDirection = normalize(-uMoonDir);
    float moonCos = dot(ray, moonDirection);
    float moon = smoothstep(cos(radians(2.5)), cos(radians(1.8)), moonCos);
    float halo = pow(max(moonCos, 0.0), 52.0) * 0.045 + pow(max(moonCos, 0.0), 12.0) * 0.012;
    color += vec3(0.58, 0.67, 0.86) * (moon * 0.85 + halo);

    vec3 starCell = floor(ray * 360.0);
    float starHash = hash3(starCell);
    float twinkle = 0.82 + 0.18 * sin(uTime * 1.7 + starHash * 6.2831853);
    float stars = step(0.9978, starHash) * step(0.015, ray.y) * twinkle;
    float fineStars = step(0.9992, hash3(floor(ray * 760.0) + vec3(9.2, 4.1, 2.7))) * step(0.04, ray.y);
    color += vec3(0.48, 0.56, 0.72) * (stars * 0.72 + fineStars * 0.48);

    FragColor = vec4(finishColor(color), 1.0);
}
