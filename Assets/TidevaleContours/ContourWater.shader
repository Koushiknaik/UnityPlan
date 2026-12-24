Shader "Tidevale/Contour Water" {
 Properties {
  [PerRendererData] _MainTex ("Surface", 2D) = "white" {}
  _Speed ("Current speed",Range(0,2)) = 0.85
  _Intensity ("Ripple strength",Range(0,1)) = 0.72
  _Foam ("Shore foam",Range(0,1)) = 0.7
 }
 SubShader {
  Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
  Cull Off Lighting Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float _Speed, _Intensity, _Foam;
   struct V {float4 pos:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
   struct F {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float2 world:TEXCOORD1;fixed4 color:COLOR;};
   F vert(V v) {
    F o;
    o.pos=UnityObjectToClipPos(v.pos);
    o.uv=v.uv;
    o.world=mul(unity_ObjectToWorld,v.pos).xy;
    o.color=v.color;
    return o;
   }
   fixed4 frag(F i):SV_Target {
    fixed4 col=tex2D(_MainTex,i.uv);
    float3 rgb=col.rgb;
    #ifndef UNITY_COLORSPACE_GAMMA
      rgb=LinearToGammaSpace(rgb);
    #endif
    float mask=smoothstep(.075,.21,min(rgb.g,rgb.b)-rgb.r);
    if(mask>.001){
      float2 p=floor(i.world*16.0)*.0625;
      float t=_Time.y*_Speed;
      float a=sin(p.y*9.0+p.x*1.6+sin(p.x*2.1-t)*.9+t*1.7);
      float b=sin(p.y*15.3-p.x*.85+t*2.3+sin(p.x*3.15+t*.8));
      float glimmer=smoothstep(1.66,1.99,a+b)*.46;
      float shore=smoothstep(.12,.58,rgb.r);
      float foam=shore*smoothstep(.38,.94,sin(19.*rgb.r-t*2.25+sin(p.x*1.7+p.y*1.1)*.66));
      col.rgb*=1.0+mask*_Intensity*(a*.052+b*.04);
      col.rgb=lerp(col.rgb,float3(.88,1,.98),mask*(glimmer*_Intensity+foam*_Foam*.57));
    }
    return col*i.color;
   }
   ENDCG
  }
 }
}
