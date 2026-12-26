Shader "Goofy/Water" {
 Properties { _Sky("Sky",Cube)=""{} _Exp("Exp",Float)=1 _Rot("Rot",Float)=0 _Deep("Deep",Color)=(0.02,0.05,0.06,1) _Chop("Chop",Float)=1 _Speed("Speed",Float)=1 }
 SubShader { Tags{"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10"} Cull Off
  Pass { Name "Fwd" Tags{"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex v
   #pragma fragment f
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURECUBE(_Sky); SAMPLER(sampler_Sky); CBUFFER_START(UnityPerMaterial) half4 _Deep; float _Exp,_Rot,_Chop,_Speed; CBUFFER_END
   struct O { float4 cs:SV_POSITION; float3 ws:TEXCOORD0; float fog:TEXCOORD1; };
   O v(float4 p:POSITION){ O o; o.ws=TransformObjectToWorld(p.xyz); o.cs=TransformWorldToHClip(o.ws); o.fog=ComputeFogFactor(o.cs.z); return o; }
   float h(float2 p){ p=frac(p*float2(.1031,.1030)); p+=dot(p,p.yx+33.33); return frac((p.x+p.y)*p.x*7.13+p.y); }
   float n(float2 p){ float2 i=floor(p),u=frac(p); u=u*u*(3-2*u); return lerp(lerp(h(i),h(i+float2(1,0)),u.x),lerp(h(i+float2(0,1)),h(i+1),u.x),u.y); }
   float H(float2 p){ float t=_Time.y*_Speed, a=0, k=1; float2 d=float2(1,.35); for(int i=0;i<5;i++){ a+=k*(1-abs(n(p+d*t)*2-1)); p=mul(float2x2(1.6,1.2,-1.2,1.6),p); d=d.yx*float2(-1.1,1.2); k*=.45; } return a; }
   half4 f(O i):SV_Target {
    float3 V=GetWorldSpaceNormalizeViewDir(i.ws); float dist=length(_WorldSpaceCameraPos-i.ws); float2 p=i.ws.xz*.16; float e=.03+dist*.0008;
    float a=H(p),b=H(p+float2(e,0)),c=H(p+float2(0,e)); float s=_Chop*.05/(1+dist*.012); float3 N=normalize(float3((a-b)/e*s*1.6,1,(a-c)/e*s*1.6));
    float3 R=reflect(-V,N); R.y=abs(R.y)+.02; float q=radians(_Rot); float3 r=float3(R.x*cos(q)-R.z*sin(q),R.y,R.x*sin(q)+R.z*cos(q));
    half3 sky=SAMPLE_TEXTURECUBE_LOD(_Sky,sampler_Sky,r,1.5).rgb*_Exp; float fr=.03+.97*pow(1-saturate(dot(N,V)),5);
    Light l=GetMainLight(); float3 hv=normalize(l.direction+V); float sp=pow(saturate(dot(N,hv)),260)*4; float crest=saturate((a-1.45)*2.2)*saturate(_Chop-.4);
    half3 o=_Deep.rgb*(.5+.6*saturate(l.direction.y))*(0.6+a*.35)+sky*fr+l.color*sp*.5+crest*.22*(l.color*.5+SampleSH(float3(0,1,0))); o=MixFog(o,i.fog); return half4(o,1); }
   ENDHLSL } } }
