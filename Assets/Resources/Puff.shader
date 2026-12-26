Shader "Goofy/Puff" { Properties { _MainTex("T",2D)="white"{} _Add("Add",Float)=0 [Enum(UnityEngine.Rendering.BlendMode)] _Dst("Dst",Float)=10 }
 SubShader { Tags{"Queue"="Transparent" "RenderType"="Transparent"} Cull Off ZWrite Off Blend SrcAlpha [_Dst] Pass { CGPROGRAM
  #pragma vertex v
  #pragma fragment f
  #include "UnityCG.cginc"
  sampler2D _MainTex; struct i{float4 p:POSITION; fixed4 c:COLOR; float2 t:TEXCOORD0;}; struct o{float4 p:SV_POSITION; half4 c:COLOR; float2 t:TEXCOORD0;}; float _Add; o v(i a){o r; r.p=UnityObjectToClipPos(a.p); r.c=a.c; r.t=a.t; return r;} half4 f(o a):SV_Target{ half4 t=tex2D(_MainTex,a.t); return half4(a.c.rgb*t.rgb*(1+_Add*3),a.c.a*t.a);} ENDCG } } }
