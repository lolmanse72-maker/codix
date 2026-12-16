Shader "Otliv/Streak" {
 Properties { _Color("Light",Color)=(1,1,1,1) }
 SubShader {Tags {"Queue"="Transparent+30"} Pass {
 Blend SrcAlpha One ZWrite Off Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float4 _Color;
 struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(appdata_base i){V o;o.p=UnityObjectToClipPos(i.vertex);o.uv=i.texcoord;return o;}
 float4 frag(V i):SV_Target {float2 d=i.uv*2-1;float f=saturate(1-dot(d,d));return float4(_Color.rgb,_Color.a*f*f);}
 ENDCG
 }}
}
