float enabled;

Texture2D Texture : register(t0);
sampler TextureSampler : register(s0);

float4 overlayColor;

struct VertexShaderOutput
{
  float4 Position : SV_Position;
  float4 Color : COLOR0;
  float2 TextureCoordinates : TEXCOORD0;
};

float4 MainPS(VertexShaderOutput input) : SV_TARGET 
{
    float4 color = Texture.Sample(TextureSampler, input.TextureCoordinates) * input.Color;

    if (enabled < 0.5)
        return color;

    if (color.a > 0)
        return float4(overlayColor.rgb, color.a);

    return color;
}

technique SpriteDrawing
{
    pass P0
    {
        PixelShader = compile ps_6_0 MainPS();
    }
}
