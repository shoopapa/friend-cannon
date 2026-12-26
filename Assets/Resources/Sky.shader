Shader "Goofy/Sky" { Properties { _Tex("Cube",Cube)="black"{} _Exp("Exposure",Float)=1 _Rot("Rotation",Float)=0 }
 SubShader { Tags{"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"} Cull Off ZWrite Off Pass { CGPROGRAM
  #pragma vertex v
  #pragma fragment f
  #include "UnityCG.cginc"
  samplerCUBE _Tex; float _Exp,_Rot; struct o{float4 p:SV_POSITION; float3 d:TEXCOORD0;}; o v(float4 p:POSITION){o r; r.p=UnityObjectToClipPos(p); float a=_Rot*0.0174533; r.d=float3(p.x*cos(a)-p.z*sin(a),p.y,p.x*sin(a)+p.z*cos(a)); return r;} half4 f(o i):SV_Target{return half4(texCUBE(_Tex,i.d).rgb*_Exp,1);} ENDCG } } }
