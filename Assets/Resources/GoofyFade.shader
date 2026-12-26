Shader "Goofy/GoofyFade" {
 Properties { _Color("Color",Color)=(1,1,1,0.5) }
 SubShader { Tags{"Queue"="Transparent" "RenderType"="Transparent"} ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass { CGPROGRAM
  #pragma vertex v
  #pragma fragment f
  #include "UnityCG.cginc"
  fixed4 _Color; struct o{float4 p:SV_POSITION; float3 n:TEXCOORD0;};
  o v(appdata_base i){o r; r.p=UnityObjectToClipPos(i.vertex); r.n=UnityObjectToWorldNormal(i.normal); return r;}
  fixed4 f(o i):SV_Target{ float d=0.8+0.2*i.n.y; return fixed4(_Color.rgb*d,_Color.a);} ENDCG } } }
