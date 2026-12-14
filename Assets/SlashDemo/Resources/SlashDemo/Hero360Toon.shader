Shader "SlashDemo/Hero360Toon"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Opacity ("Opacity", Range(0,1)) = 1
        _Flash ("Hit flash", Range(0,1)) = 0
        _DetailAtlas ("Original painted fabric atlas", 2D) = "white" {}
        _PortraitAtlas ("White swordsman directions", 2D) = "white" {}
        _ViewDirection ("View direction", Vector) = (0,-0.707,-0.707,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            Cull Back
            ZWrite On
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Opacity;
                half _Flash;
                half4 _ViewDirection;
            CBUFFER_END
            TEXTURE2D(_DetailAtlas); SAMPLER(sampler_DetailAtlas);
            TEXTURE2D(_PortraitAtlas); SAMPLER(sampler_PortraitAtlas);
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; float4 surface : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; half3 normalWS : TEXCOORD0; half4 color : COLOR; float2 uv : TEXCOORD1; half2 surface : TEXCOORD2; float2 weave : TEXCOORD3; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                // Reserve a narrow range behind the arena sprites for self-occlusion.
                // The orthographic arena camera is 20 units from play, with a 100 unit far plane.
                #if UNITY_REVERSED_Z
                    output.positionCS.z = output.positionCS.z * .04 + .002 * output.positionCS.w;
                #else
                    output.positionCS.z = output.positionCS.z * .04 + .958 * output.positionCS.w;
                #endif
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color;
                output.uv = input.uv;
                output.surface = input.surface.xy;
                // Interpolate across each curved section without an angular seam.
                output.weave = float2(cos(input.surface.z * 6.2831853),input.surface.w);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                half light = dot(normal, normalize(half3(-0.45, 0.65, -0.65)));
                half band = .56 + .29 * smoothstep(-.32,.22,light) + .23 * smoothstep(.25,.8,light);
                half3 shade = lerp(half3(.65,.72,.94), half3(1,1,1), band);
                half4 painted = SAMPLE_TEXTURE2D(_DetailAtlas, sampler_DetailAtlas, input.uv);
                half ink = dot(painted.rgb, half3(.299,.587,.114));
                half cloth = lerp(1,clamp(ink/.88,.61,1.1), painted.a * input.surface.x);
                half3 albedo = input.color.rgb * cloth;
                half id = input.surface.y;
                float x = input.weave.x, t = input.weave.y;
                if ((id > 1.5 && id < 2.5) || (id > 9.5 && id < 10.5))
                    albedo *= lerp(1, clamp(ink * 2.22, .74, 1.27), painted.a * .78);
                if ((id > 4.5 && id < 5.5) || (id > 6.5 && id < 7.5))
                    albedo *= lerp(1,painted.rgb * 1.06, painted.a * input.surface.x);
                if (id > 6.5 && id < 7.5 && input.surface.x > .5)
                {
                    float aa = max(.001,fwidth(t)*.5);
                    float border = min(abs(t-.929),abs(t-.992));
                    albedo = lerp(albedo,half3(.11,.22,.38),1-smoothstep(.005-aa,.005+aa,border));
                    albedo = lerp(albedo,half3(.96,.874,.67),1-smoothstep(.004-aa,.004+aa,abs(t-.95)));
                }
                if (id > 7.5 && id < 8.5)
                    albedo = lerp(half3(.43,.53,.68), half3(1,.99,.95),smoothstep(.25,.84,ink));
                if (id > 8.5 && id < 10.5)
                {
                    float across = abs(x);
                    float aa = max(.002, fwidth(across)*.55);
                    float piping = id < 9.5 ? .72 : .91;
                    float dist = abs(across-piping);
                    float width = id < 9.5 ? .078 : .018;
                    albedo = lerp(albedo,half3(.19,.32,.53),smoothstep(.89,1,across)*.86);
                    albedo = lerp(albedo,half3(.91,.93,1),1-smoothstep(width-aa,width+aa,dist));
                    if (id > 9.5)
                    {
                        float fold = x * 12 + t * 2.5 + sin(t*4);
                        albedo *= .95 + .09*cos(fold) + .035*sin(fold*2.1);
                    }
                }
                if (id > 5.5 && id < 6.5)
                {
                    half4 face = SAMPLE_TEXTURE2D(_PortraitAtlas, sampler_PortraitAtlas, input.uv);
                    albedo = lerp(input.color.rgb, face.rgb, face.a * input.surface.x);
                    band = lerp(band,1,.29);
                }
                half edge = abs(dot(normal,normalize(_ViewDirection.xyz)));
                half rim = 1 - smoothstep(.015,.225,edge);
                half3 color = albedo * band * shade;
                if (id > 2.5 && id < 3.5)
                {
                    // Fine strands follow the locks. Fade subpixel lines in the arena.
                    float strand = x*(28 + 3*sin(5*t+x)) + 1.3*sin(t*6+x*3) + .55*sin(13*t+x);
                    float detail = 1-smoothstep(1,3.15,fwidth(strand));
                    float fibers = .036*sin(strand) + .028*sin(1.72*strand+.6);
                    color *= (.95 + fibers*detail) * (.83 + .23*smoothstep(.09,.84,edge));
                    color += half3(.115,.119,.148)*smoothstep(.53,.96,light);
                    color += half3(.09,.09,.1)*smoothstep(.8,1,cos(t*12+x*.9)) * saturate(light+.35);
                }
                if ((id > 3.5 && id < 4.5) || (id > 7.5 && id < 8.5) || (id > 10.5 && id < 11.5))
                {
                    half shine = saturate(dot(normal,normalize(half3(-.45,.65,-.65)+_ViewDirection.xyz)));
                    color += half3(.49,.47,.43)*pow(shine,32);
                    if (id > 10.5) color *= half3(.52,.96,.86) + .2*(1-edge);
                }
                if (id > 11.5 && id < 12.5)
                    color *= .9 + .21*cos(x*24)*(1-smoothstep(1.5,3.2,fwidth(x)*24));
                if (id > 12.5 && id < 13.5)
                    color *= lerp(1,lerp(.76,1.04,smoothstep(.4,.92,ink)),painted.a);
                if (id > 13.5 && id < 14.5)
                {
                    half3 azure = lerp(half3(.12,.44,.94),painted.rgb*1.16,painted.a*.76);
                    azure = lerp(azure,half3(.88,.99,1),smoothstep(.66,.94,abs(x)));
                    azure += half3(.26,.54,.61)*(1-smoothstep(.015,.11,abs(x)));
                    color = azure * input.color.b;
                }
                if (id > 14.5 && id < 15.5)
                {
                    float diamond = abs(x)+abs(frac(t*10)*2-1);
                    float aa = min(.45,fwidth(diamond));
                    color = lerp(half3(.05,.14,.29),color, smoothstep(.45-aa,.54+aa,diamond));
                }
                if (id > 15.5)
                {
                    float ornament = abs(abs(x + .14*sin(t*24)) - .51);
                    color = lerp(half3(.032,.14,.35),half3(.18,.52,.87),saturate(.6-.44*x+.16*cos(t*9)));
                    color *= band;
                    color = lerp(color,half3(.68,.85,1),1-smoothstep(.015,.065+fwidth(x),ornament));
                }
                color = lerp(color, color * half3(.19,.245,.36), rim * .78) * _Tint.rgb;
                color = lerp(color, half3(1,1,1), _Flash);
                return half4(color, _Opacity * _Tint.a);
            }
            ENDHLSL
        }
    }
}
