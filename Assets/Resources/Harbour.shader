Shader "Otliv/Harbour" {
 Properties {
  _MainTex("Albedo",2D)="white"{}
  _Fine("Normal RGB",2D)="gray"{}
  _Mask("Roughness or ARM",2D)="white"{}
  _Color("Tint",Color)=(1,1,1,1)
  _Detail("World mapping, normal, roughness map, ARM",Vector)=(0,0,0,0)
  _Finish("Roughness, metal, foliage, stain",Vector)=(.65,0,0,0)
 }
 SubShader {
  Tags {"RenderType"="TransparentCutout" "Queue"="AlphaTest"}
  Cull Off
  CGPROGRAM
  #pragma target 3.5
  #pragma surface surf Standard fullforwardshadows addshadow vertex:wind
  #pragma multi_compile_instancing
  #pragma multi_compile_local _ QUAY_WET
  sampler2D _MainTex,_Fine,_Mask;
  float4 _Color,_Detail,_Finish;
  float _PortLamp;
  struct Input {
    float2 uv_MainTex;
    float3 worldPos;
    float3 worldNormal;
    float4 screenPos;
    float4 tint:COLOR;
    INTERNAL_DATA
  };
  void wind(inout appdata_full v){
    if(_Finish.z>.5){
      float3 w=mul(unity_ObjectToWorld,v.vertex).xyz;
      v.vertex.x+=sin(w.x*.54+w.z*.27+_Time.y*1.8)*.022*saturate(v.texcoord.y);
    }
  }
  void surf(Input i,inout SurfaceOutputStandard o){
    float3 N=normalize(WorldNormalVector(i,float3(0,0,1)));
    float2 uv=i.uv_MainTex;
    float3 p=i.worldPos;
    float4 base;
    float3 mask;
    float2 slope;
    if(_Detail.x>0){
      // Blend three planar projections using geometric normals, preserving metric texel density.
      float3 w=abs(N);
      w=w*w; w=w*w; w=w*w;
      w/=max(.00001,w.x+w.y+w.z);
      float3 t=p*_Detail.x;
      float2 a=t.zy,b=t.xz,c=t.xy;
      base=tex2D(_MainTex,a)*w.x+tex2D(_MainTex,b)*w.y+tex2D(_MainTex,c)*w.z;
      mask=tex2D(_Mask,a).rgb*w.x+tex2D(_Mask,b).rgb*w.y+tex2D(_Mask,c).rgb*w.z;
      float2 dx=tex2D(_Fine,a).xy*2-1;
      float2 dy=tex2D(_Fine,b).xy*2-1;
      float2 dz=tex2D(_Fine,c).xy*2-1;
      float3 perturb=float3(0,dx.y,dx.x)*w.x+float3(dy.x,0,dy.y)*w.y+float3(dz.x,dz.y,0)*w.z;
      slope=float2(dot(perturb,WorldNormalVector(i,float3(1,0,0))),dot(perturb,WorldNormalVector(i,float3(0,1,0))));
    }else{
      base=tex2D(_MainTex,uv);
      mask=tex2D(_Mask,uv).rgb;
      slope=tex2D(_Fine,uv).xy*2-1;
    }
    base*=_Color;
    slope*=_Detail.y*.78;
    if(_Finish.w>.5){
      float edge=length(i.uv_MainTex-.5);
      clip(.46-edge-.05*sin(p.x*13+p.z*7));
    }
    clip(base.a-.37);

    float rough=lerp(_Finish.x,lerp(mask.r,mask.g,_Detail.w),_Detail.z);
    o.Occlusion=lerp(1,mask.r,_Detail.w);
    o.Metallic=saturate(max(_Finish.y,mask.b*_Detail.w));
    o.Smoothness=1-clamp(rough,.1,.96);
    o.Albedo=base.rgb*lerp(float3(1,1,1),i.tint.rgb,_Finish.z);
    #if defined(QUAY_WET)
    float wet=saturate((tex2D(_MainTex,p.xz*.051).g-.31)*4.5+sin(p.x*.68+p.z*.23)*.19);
    wet*=smoothstep(.72,.98,N.y);
    o.Smoothness=lerp(o.Smoothness,.86,wet);
    o.Albedo*=1-.31*wet;
    slope*=1-.55*wet;
    #endif
    o.Normal=normalize(float3(slope,sqrt(saturate(1-dot(slope,slope)))));
    float2 f=i.screenPos.xy/max(.0001,i.screenPos.w)-.5;
    f.x*=_ScreenParams.x/_ScreenParams.y;
    o.Emission=o.Albedo*_PortLamp*(1-smoothstep(.04,.31,length(f)))*(1-smoothstep(3,25,distance(p,_WorldSpaceCameraPos)))*1.32;
    o.Alpha=1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}
