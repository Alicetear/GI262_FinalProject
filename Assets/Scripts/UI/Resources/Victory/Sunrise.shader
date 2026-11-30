Shader "Outpost/Victory Sunrise"
{
    Properties
    {
        [PerRendererData] _MainTex ("Illustration", 2D) = "white" {}
        _Elapsed ("Unscaled elapsed seconds", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.color = v.color;
                return o;
            }
            sampler2D _MainTex;
            float _Elapsed;
            float maskEllipse(float2 uv, float2 center, float2 radius)
            {
                return 1 - smoothstep(0, 1, length((uv - center) / radius));
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Elapsed;
                float zoom = 1.015 + .045 * (1 - exp(-t * .12));
                float2 uv = (i.uv - .5) / zoom + .5;
                // Coordinates follow the painted silhouettes. Anchor the waist and move the shoulders.
                float guard = maskEllipse(uv, float2(.766,.745), float2(.085,.22));
                float companionMask = maskEllipse(uv, float2(.918,.65), float2(.066,.14));
                uv.y += .0023 * (guard * sin(t*1.65) + companionMask * sin(t*1.37+.8));
                float sky = smoothstep(.68,.92,uv.y) * (1-guard);
                uv.x += .0025 * sky * sin(t*.24);
                fixed3 art = tex2D(_MainTex, uv).rgb;
                float valley = maskEllipse(uv,float2(.45,.61),float2(.27,.09));
                float mist = valley * (.5+.5*sin(uv.x*36 + 2*sin(uv.y*47) - t*.52));
                art = lerp(art, float3(.84,.76,.63), .13*mist);
                float lamp = maskEllipse(uv,float2(.1735,.827),float2(.011,.019));
                art += float3(.18,.028,.008)*lamp*(.5+.5*cos(t*2.1));
                return fixed4(art * i.color.rgb, i.color.a);
            }
            ENDCG
        }
    }
}
