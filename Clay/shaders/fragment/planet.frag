#version 450

layout(location = 0) in vec3 worldNormal;

layout(location = 0) out vec4 color;

layout(push_constant) uniform Push {
    layout(offset = 128) vec3 color;
    vec3 lightDir;
} pc;

void main()
{
    float ambient = 0.05;
    float diffuse = max(dot(normalize(worldNormal), pc.lightDir), 0.0);
    color = vec4(pc.color.xyz * (ambient + diffuse), 1.0);
}       