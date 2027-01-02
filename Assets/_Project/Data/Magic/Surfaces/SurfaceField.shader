Shader "Game/Magic/SurfaceField"
{
    Properties { _Tint("Tint",Color)=(1,1,1,1) _Kind("Kind",Float)=0 _Level("Level",Float)=0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct V { float4 position:SV_POSITION; float2 uv:TEXCOORD0; };
            float4 _Tint;
            float _Kind, _Level;
            V vert(float4 vertex:POSITION, float2 uv:TEXCOORD0)
            {
                V o;
                o.position=UnityObjectToClipPos(vertex);
                o.uv=uv*2-1;
                return o;
            }
            float hash(float2 p) { return frac(sin(dot(p,float2(41.3,237.7)))*43758.54); }
            float noise(float2 p)
            {
                float2 i=floor(p), u=frac(p);
                u=u*u*(3-2*u);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),u.x),
                            lerp(hash(i+float2(0,1)),hash(i+1),u.x),u.y);
            }
            float4 frag(V input):SV_Target
            {
                float2 p=input.uv;
                float r=length(p), t=_Time.y, h=_Level;
                clip(1-r);
                float rim=smoothstep(.954,.98,r);
                float f=noise(p*5+float2(t*.3,h*3))+noise(p*13-t*.66)*.42;
                float a=.68, v=.6+f*.42;
                float3 col=_Tint.rgb;
                if (_Kind<.5) { a=saturate((1-r)*2-h*.5)*(.12+f*.28); v=.88+f*.26; }
                else if (_Kind<1.5) v+=.45*pow(abs(sin(r*17-t*2+f*3)),12);
                else if (_Kind<2.5) {
                    a=saturate((f-h*.95-r*.35+.18)*2);
                    col=lerp(col,float3(1,.83,.14),saturate(f-h-.25));
                }
                else if (_Kind<3.5) col+=.13*cos(float3(0,2,4)+f*13+r*8);
                else if (_Kind<4.5) v+=.65*step(.91,abs(sin(dot(floor(p*8),float2(4,7))+p.x*8+p.y*9)));
                else if (_Kind<5.5) v+=.55*smoothstep(.77,1,noise(p*19+t*.75));
                else if (_Kind<6.5) v+=.55*pow(abs(cos(r*10-t)),14)+.18*(1-r);
                else v+=.5*pow(abs(sin(atan2(p.y,p.x)*4+r*18+t*1.6+f)),10);
                rim*=1-step(.01,h);
                return float4(col*v+rim*.36,saturate(a+rim));
            }
            ENDHLSL
        }
    }
}
