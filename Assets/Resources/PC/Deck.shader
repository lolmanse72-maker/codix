Shader "Otliv/Deck" {
 Properties { _MainTex("Surface",2D)="white"{} _Color("Tint",Color)=(1,1,1,1) _Gloss("Wear",Float)=.2 }
 SubShader { Pass {
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex; float4 _Color; float _Gloss;
 struct V {float4 p:SV_POSITION;float3 n:TEXCOORD0;float2 uv:TEXCOORD1;float3 w:TEXCOORD2;};
 V vert(appdata_base i){V o;o.p=UnityObjectToClipPos(i.vertex);o.n=UnityObjectToWorldNormal(i.normal);o.uv=i.texcoord;o.w=mul(unity_ObjectToWorld,i.vertex).xyz;return o;}
 float4 frag(V i):SV_Target{
 float3 v=normalize(_WorldSpaceCameraPos-i.w), n=normalize(i.n);
 float3 key=normalize(float3(-.44,.76,-.47));
 float rim=pow(1-abs(dot(n,v)),3);
 float3 albedo=tex2D(_MainTex,i.uv).rgb*_Color.rgb;
 float3 sky=lerp(float3(.29,.27,.26),float3(.79,.9,1.02),n.y*.5+.5);
 float3 lit=albedo*(sky+float3(.82,.65,.43)*saturate(dot(n,key)));
 lit+=_Gloss*(.28*rim+pow(saturate(dot(n,normalize(key+v))),32)*.58);
 return float4(lit,1);
 }
 ENDCG
 }}
}
