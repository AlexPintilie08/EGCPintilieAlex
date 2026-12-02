#version 330 core

in vec3 vWorldPos;
in vec3 vNormal;
in vec3 vBase;

uniform vec3 uLightPos;
uniform vec3 uLightColor;
uniform vec3 uViewPos;
uniform vec3 uAttenuation;
uniform bool uBlinn;
uniform float uKa;
uniform float uKd;
uniform float uKs;
uniform float uShininess;

out vec4 FragColor;

void main()
{
    vec3 N = normalize(vNormal);
    vec3 toLight = uLightPos - vWorldPos;
    float distanceToLight = length(toLight);
    vec3 L = N;
    if (distanceToLight > 0.000001)
    {
        L = toLight / distanceToLight;
    }

    vec3 toView = uViewPos - vWorldPos;
    float distanceToView = length(toView);
    vec3 V = N;
    if (distanceToView > 0.000001)
    {
        V = toView / distanceToView;
    }

    float diffuse = max(dot(N, L), 0.0);
    float specular = 0.0;
    if (diffuse > 0.0)
    {
        if (uBlinn)
        {
            vec3 halfway = L + V;
            float halfwayLength = length(halfway);
            if (halfwayLength > 0.000001)
            {
                halfway /= halfwayLength;
                specular = pow(max(dot(N, halfway), 0.0), 4.0 * uShininess);
            }
        }
        else
        {
            vec3 reflected = reflect(-L, N);
            specular = pow(max(dot(reflected, V), 0.0), uShininess);
        }
    }

    float denominator = dot(uAttenuation, vec3(1.0, distanceToLight, distanceToLight * distanceToLight));
    float attenuation = 1.0 / max(denominator, 0.00001);
    vec3 ambient = uKa * vBase;
    vec3 directDiffuse = uKd * diffuse * vBase;
    vec3 directSpecular = vec3(uKs * specular);
    vec3 direct = (directDiffuse + directSpecular) * uLightColor * attenuation;
    FragColor = vec4(ambient + direct, 1.0);
}
