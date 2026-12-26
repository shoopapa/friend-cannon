Shader "Goofy/Words" {
 Properties { _MainTex("Font",2D)="white" {} _Color("Color",Color)=(1,1,1,1) }
 SubShader { Tags{"Queue"="Transparent" "RenderType"="Transparent"} Cull Back ZWrite Off Offset -1,-1 Blend SrcAlpha OneMinusSrcAlpha
  Pass { CGPROGRAM
  #pragma vertex v
  #pragma fragment f
  #include "UnityCG.cginc"
  sampler2D _MainTex; fixed4 _Color; struct i{float4 p:POSITION; fixed4 c:COLOR; float2 t:TEXCOORD0;}; struct o{float4 p:SV_POSITION; fixed4 c:COLOR; float2 t:TEXCOORD0;};
  o v(i a){o r; r.p=UnityObjectToClipPos(a.p); r.c=a.c*_Color; r.t=a.t; return r;}
  fixed4 f(o a):SV_Target{ fixed4 c=a.c; c.a*=tex2D(_MainTex,a.t).a; return c;} ENDCG } } }
