Shader "Goofy/Real" {
 Properties { _BaseMap("Base",2D)="white"{} _BumpMap("Normal",2D)="bump"{} _ArmMap("AO Rough Metal",2D)="white"{} _BaseColor("Color",Color)=(1,1,1,1) _Smooth("Smooth",Float)=0.35 _Metal("Metal",Float)=0 _HasArm("HasArm",Float)=0 _Tile("Metres per tile",Float)=2 _Emit("Emit",Float)=0 _Cutoff("Cutoff",Float)=0.4 _Bump("Bump",Float)=1 _Tri("Triplanar",Float)=0 _Clip("Clip",Float)=0 _Skin("Skin",Float)=0 [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull",Float)=2 }
 SubShader { Tags{"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry"} Cull [_Cull]
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
  TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap); TEXTURE2D(_ArmMap); SAMPLER(sampler_ArmMap);
  CBUFFER_START(UnityPerMaterial) float4 _BaseMap_ST; half4 _BaseColor; float _Smooth,_Metal,_HasArm,_Tile,_Emit,_Cutoff,_Bump,_Tri,_Clip,_Skin,_Cull; CBUFFER_END
  struct A { float4 p:POSITION; float3 n:NORMAL; float4 t:TANGENT; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
  float3 Size(){ return float3(length(float3(UNITY_MATRIX_M._m00,UNITY_MATRIX_M._m10,UNITY_MATRIX_M._m20)),length(float3(UNITY_MATRIX_M._m01,UNITY_MATRIX_M._m11,UNITY_MATRIX_M._m21)),length(float3(UNITY_MATRIX_M._m02,UNITY_MATRIX_M._m12,UNITY_MATRIX_M._m22))); }
  ENDHLSL
  Pass { Name "Fwd" Tags{"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex v
   #pragma fragment f
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile _ _ADDITIONAL_LIGHTS
   #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
   #pragma multi_compile_fog
   #pragma multi_compile_instancing
   struct O { float4 cs:SV_POSITION; float2 uv:TEXCOORD0; float3 ws:TEXCOORD1; float3 n:TEXCOORD2; float4 t:TEXCOORD3; float3 op:TEXCOORD4; float3 on:TEXCOORD5; float fog:TEXCOORD6; UNITY_VERTEX_INPUT_INSTANCE_ID };
   O v(A i){ O o=(O)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i,o); o.ws=TransformObjectToWorld(i.p.xyz); o.cs=TransformWorldToHClip(o.ws); o.uv=i.uv; o.n=TransformObjectToWorldNormal(i.n); o.t=float4(TransformObjectToWorldDir(i.t.xyz),i.t.w*GetOddNegativeScale()); float3 s=Size(); o.op=i.p.xyz*s; o.on=normalize(i.n/max(s,1e-4)); o.fog=ComputeFogFactor(o.cs.z); return o; }
   half4 f(O i, bool face:SV_IsFrontFace):SV_Target { UNITY_SETUP_INSTANCE_ID(i);
    half4 c; half3 arm; float3 N=normalize(i.n);
    if(_Tri>0.5){ float3 p=i.op/_Tile, on=normalize(i.on), w=pow(abs(on),6); w/=w.x+w.y+w.z; float2 x=p.zy,y=p.xz,z=p.xy;
     // only sample the sides that show: most pixels face one way
     w=max(w-0.04,0); w/=w.x+w.y+w.z; float4 gx=float4(ddx(x),ddy(x)),gy=float4(ddx(y),ddy(y)),gz=float4(ddx(z),ddy(z)); c=0; arm=0; half3 a=half3(0,0,1),b=a,d=a;
     #define T3(m,q,g) SAMPLE_TEXTURE2D_GRAD(m,sampler##m,q,g.xy,g.zw)
     UNITY_BRANCH if(w.x>0){ c+=T3(_BaseMap,x,gx)*w.x; arm+=T3(_ArmMap,x,gx).rgb*w.x; a=UnpackNormalScale(T3(_BumpMap,x,gx),_Bump); }
     UNITY_BRANCH if(w.y>0){ c+=T3(_BaseMap,y,gy)*w.y; arm+=T3(_ArmMap,y,gy).rgb*w.y; b=UnpackNormalScale(T3(_BumpMap,y,gy),_Bump); }
     UNITY_BRANCH if(w.z>0){ c+=T3(_BaseMap,z,gz)*w.z; arm+=T3(_ArmMap,z,gz).rgb*w.z; d=UnpackNormalScale(T3(_BumpMap,z,gz),_Bump); }
     float3 s=sign(on); float3 na=float3(a.z*s.x,a.y,a.x), nb=float3(b.x,b.z*s.y,b.y), nd=float3(d.x,d.y,d.z*s.z); float3 r=normalize((na+float3(0,on.y,on.z))*w.x+(nb+float3(on.x,0,on.z))*w.y+(nd+float3(on.x,on.y,0))*w.z);
     N=normalize(mul((float3x3)UNITY_MATRIX_M,r/max(Size(),1e-4))); }
    else { c=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv); arm=SAMPLE_TEXTURE2D(_ArmMap,sampler_ArmMap,i.uv).rgb; half3 b=UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,i.uv),_Bump); float3 T=i.t.xyz; if(dot(T,T)>0.01){ T=normalize(T); float3 B=cross(N,T)*i.t.w; N=normalize(T*b.x+B*b.y+N*b.z); } if(!face) N=-N; }
    if(_Clip>0.5) clip(c.a-_Cutoff); c*=_BaseColor;
    SurfaceData s=(SurfaceData)0; s.albedo=c.rgb; s.alpha=1; s.occlusion=lerp(1,arm.r,_HasArm); s.smoothness=lerp(_Smooth,1-arm.g,_HasArm); s.metallic=lerp(_Metal,arm.b,_HasArm); s.emission=c.rgb*_Emit; s.normalTS=half3(0,0,1);
    InputData d=(InputData)0; d.positionWS=i.ws; d.positionCS=i.cs; d.normalWS=N; d.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.ws); d.shadowCoord=TransformWorldToShadowCoord(i.ws); d.fogCoord=i.fog; d.bakedGI=SampleSH(N); d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.cs); d.shadowMask=half4(1,1,1,1);
    half4 o=UniversalFragmentPBR(d,s); if(_Skin>0.5){ Light l=GetMainLight(d.shadowCoord); float w=saturate((dot(N,l.direction)+0.4)/1.4)-saturate(dot(N,l.direction)); o.rgb+=c.rgb*l.color*w*half3(0.45,0.13,0.07); }
    o.rgb=MixFog(o.rgb,i.fog); return half4(o.rgb,1); }
   ENDHLSL }
  Pass { Name "Shadow" Tags{"LightMode"="ShadowCaster"} ColorMask 0
   HLSLPROGRAM
   #pragma vertex v
   #pragma fragment f
   #pragma multi_compile_instancing
   #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
   float3 _LightDirection,_LightPosition; struct O{float4 cs:SV_POSITION; float2 uv:TEXCOORD0;};
   O v(A i){O o; UNITY_SETUP_INSTANCE_ID(i); float3 w=TransformObjectToWorld(i.p.xyz),n=TransformObjectToWorldNormal(i.n);
   #if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 l=normalize(_LightPosition-w);
   #else
    float3 l=_LightDirection;
   #endif
    o.cs=ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w,n,l))); o.uv=i.uv; return o;}
   half4 f(O i):SV_Target{ if(_Clip>0.5) clip(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).a-_Cutoff); return 0; }
   ENDHLSL }
  Pass { Name "Depth" Tags{"LightMode"="DepthOnly"} ColorMask R
   HLSLPROGRAM
   #pragma vertex v
   #pragma fragment f
   #pragma multi_compile_instancing
   struct O{float4 cs:SV_POSITION; float2 uv:TEXCOORD0;}; O v(A i){O o; UNITY_SETUP_INSTANCE_ID(i); o.cs=TransformObjectToHClip(i.p.xyz); o.uv=i.uv; return o;} half4 f(O i):SV_Target{ if(_Clip>0.5) clip(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).a-_Cutoff); return i.cs.z; }
   ENDHLSL }
 } }
