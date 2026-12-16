Shader "SlashDemo/BloodSaberToon"
{
    Properties
    {
        _MainTex ("Painted portrait", 2D) = "white" {}
        _Opacity ("Opacity", Range(0,1)) = 1
        _Flash ("Hit flash", Range(0,1)) = 0
        _Tint ("Tint", Color) = (1,1,1,1)
        _Frenzy ("Blood frenzy", Range(0,1)) = 0
        _ViewDirection ("View direction", Vector) = (0,-0.707,-0.707,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            Cull Off
            ZWrite On
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _ViewDirection, _Tint;
                half _Opacity, _Flash, _Frenzy;
            CBUFFER_END
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; half3 normal : TEXCOORD0; half4 color : COLOR; float2 uv : TEXCOORD1; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.position = TransformObjectToHClip(v.position.xyz);
                // Use the same depth interval as the swordsman in the 2D renderer.
                #if UNITY_REVERSED_Z
                    o.position.z = o.position.z * .04 + .002 * o.position.w;
                #else
                    o.position.z = o.position.z * .04 + .958 * o.position.w;
                #endif
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                clip(_Opacity - .001);
                half3 n = SafeNormalize(i.normal);
                half3 eye = normalize(_ViewDirection.xyz);
                if (dot(n,eye)<0) n=-n;
                half3 sun = normalize(half3(-.45,-.51,-.79));
                half l = dot(n,sun);
                half shade = .69 + .28*smoothstep(-.27,.28,l) + .21*smoothstep(.33,.86,l);
                half rim = 1-smoothstep(.04,.36,dot(n,eye));
                half3 tex = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
                if (i.color.a < -.5) tex=lerp(tex,half3(.29,.017,.027),.62);
                half3 base = i.color.rgb * (i.uv.x>0 ? tex : 1);
                half spec = pow(saturate(dot(n,normalize(sun+eye))),24);
                half3 color = base*shade + (.013 + .065*saturate(i.color.a))*rim*half3(1,.69,.53)
                    + spec*saturate(i.color.a)*half3(.32,.22,.14);
                if (i.color.a>1.01)
                    color=lerp(color,half3(2.8,.022,.054)*(1+2*_Frenzy),saturate((i.color.a-1)*2));
                return half4(lerp(color,half3(1,.69,.58),_Flash*.46)*_Tint.rgb,_Opacity*_Tint.a);
            }
            ENDHLSL
        }
    }
}
