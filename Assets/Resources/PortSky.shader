Shader "Otliv/Sky" {
 Properties { _MainTex ("Panorama", 2D) = "grey" {} }
 SubShader {
 Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 struct SkyData { float4 pos:SV_POSITION; float3 dir:TEXCOORD0; };
 SkyData vert(float4 pos:POSITION) {
    SkyData o; o.pos=UnityObjectToClipPos(pos); o.dir=pos.xyz; return o;
 }
 float4 frag(SkyData i):SV_Target {
    float3 n=normalize(i.dir);
    float2 uv=float2(.5-atan2(n.z,n.x)/6.2831853,.5+asin(clamp(n.y,-1,1))/3.1415926);
    float3 c=tex2D(_MainTex,uv).rgb;
    return float4(lerp(float3(.52,.64,.71),c/(.48+c),smoothstep(-.05,.14,n.y)),1);
 }
 ENDCG
 }
 }
}
