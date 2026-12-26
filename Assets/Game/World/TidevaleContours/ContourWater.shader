Shader "Tidevale/Contour Water" {
 Properties {
  [PerRendererData] _MainTex ("Surface", 2D) = "white" {}
  [PerRendererData] _GroundDetail ("Painted ground",2D) = "white" {}
  [PerRendererData] _BiomeMasks ("Terrain masks",2D) = "black" {}
  [PerRendererData] _HasDetail ("Detail enabled",Float) = 0
  [PerRendererData] _Climate ("Biome animation",2D) = "black" {}
  [PerRendererData] _LivingTerrain ("Living terrain",Float) = 0
  _Lava ("Lava flow",Range(0,2)) = 1
  _GroundStrength ("Surface texture",Range(0,1)) = .65
  _Speed ("Current speed",Range(0,2)) = 0.85
  _Intensity ("Ripple strength",Range(0,1)) = 0.72
  _Foam ("Shore foam",Range(0,1)) = 0.7
 }
 SubShader {
  Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
  Cull Off Lighting Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _Climate;
   float _LivingTerrain;
   sampler2D _MainTex,_BiomeMasks,_GroundDetail;
   float _HasDetail,_Lava,_GroundStrength;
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
      float2 p=i.world;
      float t=_Time.y*_Speed;
      float a=sin(p.y*9.0+p.x*1.6+sin(p.x*2.1-t)*.9+t*1.7);
      float b=sin(p.y*15.3-p.x*.85+t*2.3+sin(p.x*3.15+t*.8));
      float glimmer=smoothstep(1.66,1.99,a+b)*.46;
      float shore=smoothstep(.12,.58,rgb.r);
      float foam=shore*smoothstep(.38,.94,sin(19.*rgb.r-t*2.25+sin(p.x*1.7+p.y*1.1)*.66));
      col.rgb*=1.0+mask*_Intensity*(a*.052+b*.04);
      col.rgb=lerp(col.rgb,float3(.88,1,.98),mask*(glimmer*_Intensity+foam*_Foam*.57));
    }
    if(_HasDetail>.5){
      float4 m=tex2D(_BiomeMasks,.2+i.uv*.6);
      float2 w=i.world;
      float time=_Time.y;
      float breeze=sin(w.x*1.8+w.y*2.5-time*2.2+sin(w.y*3.2+time));
      float2 uv=w*.214+float2(breeze*.004*m.r,0);
      // Mirror each sample to keep detail continuous across repeat borders.
      float2 d=(.01+.98*abs(frac(uv*.5)*2-1))/3;
      float3 leaf=tex2D(_GroundDetail,d).rgb;
      float3 sand=tex2D(_GroundDetail,d+float2(.333333,0)).rgb;
      float3 rock=tex2D(_GroundDetail,d+float2(.666667,0)).rgb;
      float amount=_GroundStrength*(1-mask);
      col.rgb=lerp(col.rgb,leaf*.7+col.rgb*.32,m.r*amount*.66);
      col.rgb*=1+.046*breeze*m.r;
      col.rgb=lerp(col.rgb,sand,m.g*amount*.58);
      col.rgb=lerp(col.rgb,rock,m.a*amount*.77);
      if(m.b>.01){
        float t=time*_Lava;
        float currentWave=sin(w.y*6+t*1.9+sin(w.x*4+t*.8));
        float crack=sin(w.x*8+sin(w.y*5-t)+currentWave*1.2);
        float pulse=smoothstep(.55,1,crack)*(.52+.48*currentWave);
        float heat=m.b*smoothstep(.18,.52,rgb.r-rgb.b);
        col.rgb=lerp(col.rgb,float3(1,.34+.43*pulse,.025),heat*(.32+.42*pulse));
        float2 spark=frac(w*float2(2.7,1.9)-float2(.08,t*.63))-.5;
        float ember=1-smoothstep(.015,.075,length(spark));
        col.rgb+=heat*float3(.19,.24,.06)*(pulse+ember);
      }
    }
    if(_LivingTerrain>.5){
      float4 region=tex2D(_Climate,.2+i.uv*.6);
      float2 terrainXY=i.world;
      float clockTime=_Time.y;
      float wave=sin(terrainXY.x*1.7+terrainXY.y*3.1-clockTime*1.25+sin(terrainXY.x*.93+clockTime));
      col.rgb*=1+region.a*wave*.075;
      if(region.b>.01){
        float2 q=terrainXY*3+float2(wave*.58,clockTime*.46);
        float caustic=abs(sin(q.x+sin(q.y))+cos(q.y+sin(q.x+clockTime*.37)));
        float edgeLight=1-smoothstep(.025,.16,caustic);
        col.rgb*=1+region.b*wave*.09;
        col.rgb+=region.b*float3(.048,.16,.19)*edgeLight*(.72+.28*wave);
      }
      if(region.r+region.g>.01){
        float heatTime=clockTime*_Lava;
        float flow=sin(terrainXY.x*5+sin(terrainXY.y*3+heatTime)+heatTime*1.2);
        float pulse=.5+.5*sin(terrainXY.y*6+flow*2-heatTime*1.6);
        float fire=region.r*smoothstep(.17,.65,rgb.r-rgb.b);
        float violet=region.g*smoothstep(.18,.57,rgb.b-rgb.g);
        col.rgb+=(float3(1,.46,.025)*fire+float3(.72,.14,1)*violet)*(.055+.34*pulse);
      }
    }
    return col*i.color;
   }
   ENDCG
  }
 }
}
