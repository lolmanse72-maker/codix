Shader "Otliv/Tide" {
 Properties { _Horizon("Harbour panorama",2D)="gray"{} }
 SubShader {
  Tags {"RenderType"="Opaque"}
  Cull Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   sampler2D _Horizon;
   struct InputV { float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct OutputV { float4 pos:SV_POSITION; float3 w:TEXCOORD0; UNITY_FOG_COORDS(1) };
   OutputV vert(InputV i){
    UNITY_SETUP_INSTANCE_ID(i);
    OutputV o;
    o.w=mul(unity_ObjectToWorld,i.vertex).xyz;
    o.w.y+=.014*sin(dot(o.w.xz,float2(.78,.43))+_Time.y)+.009*cos(o.w.z*1.2-_Time.y*.8);
    o.pos=mul(UNITY_MATRIX_VP,float4(o.w,1));
    UNITY_TRANSFER_FOG(o,o.pos);
    return o;
   }
   float4 frag(OutputV i):SV_Target{
    float t=_Time.y;
    float2 p=i.w.xz;
    float2 slope=.05*float2(cos(dot(p,float2(1.4,.83))+t),sin(p.y*2.3-t*.72));
    slope+=.026*float2(sin(p.x*6+p.y*3+t*1.4),cos(p.y*7-p.x*4-t*1.7));
    float3 N=normalize(float3(slope.x,1,slope.y)), V=normalize(_WorldSpaceCameraPos-i.w);
    float3 R=reflect(-V,N);
    float2 uv=float2(.5-atan2(R.z,R.x)/6.2831853,.5+asin(saturate(R.y))/3.1415926);
    float3 sky=tex2D(_Horizon,uv).rgb;
    float fres=.095+.85*pow(1-saturate(dot(V,N)),4);
    float4 c=float4(lerp(float3(.025,.095,.115),sky/(.5+sky),fres),1);
    UNITY_APPLY_FOG(i.fogCoord,c);
    return c;
   }
   ENDCG
  }
 }
}
