// Tiles a texture in world space on every face (walls, floors, furniture), so stretched boxes
// never stretch the texture. Tile Size is the width of one repeat, in metres. Built-in render pipeline.
Shader "Babel/World Tiled"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _TileSize ("Tile size (m)", Float) = 2
        _Glossiness ("Smoothness", Range(0,1)) = 0.1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        float _TileSize;
        half _Glossiness;

        struct Input
        {
            float3 worldPos;
            float3 worldNormal;
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 w = abs(IN.worldNormal);
            w = pow(w, 4);
            w /= (w.x + w.y + w.z);
            float3 p = IN.worldPos / max(_TileSize, 0.01);
            fixed4 cx = tex2D(_MainTex, p.zy);
            fixed4 cy = tex2D(_MainTex, p.xz);
            fixed4 cz = tex2D(_MainTex, p.xy);
            fixed4 c = (cx * w.x + cy * w.y + cz * w.z) * _Color;
            o.Albedo = c.rgb;
            o.Smoothness = _Glossiness;
            o.Metallic = 0;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
