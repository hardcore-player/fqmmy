Shader "GunArmy/QualityAura"
{
 Properties {
  [PerRendererData] _MainTex ("UI", 2D) = "white" {}
  _Art ("Weapon", 2D) = "black" {}
  _Tint ("Tint", Color) = (1,1,1,1)
  _StencilComp ("Stencil Comparison", Float) = 8
  _Stencil ("Stencil ID", Float) = 0
  _StencilOp ("Stencil Operation", Float) = 0
  _StencilWriteMask ("Stencil Write Mask", Float) = 255
  _StencilReadMask ("Stencil Read Mask", Float) = 255
  _ColorMask ("Color Mask", Float) = 15
 }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend SrcAlpha OneMinusSrcAlpha
  ColorMask [_ColorMask]
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   struct Input {float4 pos:POSITION; float2 uv:TEXCOORD0;};
   struct Output {float4 pos:SV_POSITION; float2 p:TEXCOORD0;};
   Output vert(Input v) {
     Output o;
     o.pos=UnityObjectToClipPos(v.pos);
     o.p=(v.uv-.5)*1.5;
     return o;
   }
   sampler2D _Art;
   float4 _Tint, _Limits, _Map, _Span, _Roots, _Tips;
   float _Tier, _Clock, _Phase;
   float maskAt(float2 p) {
     float2 uv=_Map.xy+p*_Map.zw;
     float2 ok=step(_Limits.xy,uv)*step(uv,_Limits.zw);
     return smoothstep(.6,.92,tex2D(_Art,uv).a)*ok.x*ok.y;
   }
   float spark(float2 p,float radius) {
     p=abs(p)/radius;
     return saturate(1-min(p.x+6*p.y,p.y+6*p.x)) + .45*saturate(1-length(p)*1.6);
   }
   float sigil(float2 p) {
     p=abs(p);
     return saturate(1-abs(p.x+p.y-.062)*70)+saturate(1-length(p)*48);
   }
   float bolt(float x,float tick){
     float u=x*13;
     float2 keys=floor(u)+float2(0,1);
     float2 noise=frac(sin(keys*37.3+tick*14.7)*386.75);
     return lerp(noise.x,noise.y,frac(u))-.5;
   }
   float4 frag(Output i):SV_Target {
     float2 p=i.p;
     float t=_Clock+_Phase;
     float2 h=_Span.xy*.5;
     float2 d=float2(.026,0);
     float body=maskAt(p);
     float rim=max(max(maskAt(p+d),maskAt(p-d)),max(maskAt(p+d.yx),maskAt(p-d.yx)))*(1-body);
     float outer=1-.88*body;
     float energy=rim*(.37+.13*sin(4*t+p.y*8));
     float white=0;
     float2 q=p/(h+.075);
     float ring=length(q);
     float side=p.x<0 ? -1 : 1;
     if(_Tier<1.5) {
       float sweep=frac(t*.48)*2.5-1.25;
       white+=body*.68*saturate(1-abs(p.x-.54*p.y-sweep)*12);
     } else if(_Tier<2.5) {
       float angle=atan2(q.y,q.x+.0001);
       float tick=floor(t*9);
       float wave=angle*2+t*2;
       float z=abs(ring-1-.20*bolt(angle,tick)-.055*sin(5*wave));
       float arc=smoothstep(-.35,.35,sin(wave)+.3*cos(angle*5-t));
       energy+=outer*arc*(saturate(1-z*14)+.28*saturate(1-z*5));
       white+=arc*saturate(1-z*28)*outer;
     } else if(_Tier<3.5) {
       float2 orbit=float2(q.x+.26*q.y,(q.y-.36*q.x)*1.55);
       float dust=frac(sin(dot(floor(p*78),float2(33.1,71.3)))*428.2);
       float band=abs(length(orbit)-1);
       energy+=(.09+.5*step(.82,dust))*saturate(1-band*9)*(.75+.25*sin(t*3+q.x*5));
       energy+=outer*.21*saturate(1-abs(band-.15)*4)*saturate(.5-q.x*.6);
     } else if(_Tier<4.5 || _Tier>5.5) {
       bool jade=_Tier>5.5;
       float2 basePt=side<0 ? _Roots.xy : _Tips.xy;
       if(side*_Tips.z>=0) basePt=_Tips.zw;
       basePt.y=min(basePt.y,-h.y*.52);
       float u=jade ? (p.y-basePt.y+.045)/max(.3,h.y-basePt.y+.18) : (p.y+h.y+.09)/(_Span.y+.28);
       float offset=jade ? smoothstep(0,.34,u)*.20-.14 : .02;
       float drift=sin(u*9-t*1.8+side*2);
       float path=side*(h.x+offset+.075*drift);
       if(jade) path=lerp(basePt.x,path,smoothstep(0,.32,u));
       float dist=abs(p.x-path);
       float fade=smoothstep(0,.12,u)*(1-smoothstep(.5,1,u));
       energy+=outer*fade*(.50*saturate(1-dist*21)+.19*saturate(1-dist*9));
       if(!jade) {
         float2 mark=p-float2(side*(h.x+.085),.28*side+.045*sin(t*2+side));
         energy+=sigil(mark)*(.63+.22*sin(t*2+side));
       }
     } else {
       // Three tapered tongues rising from the lower lip and either shoulder.
       [unroll] for(int k=0;k<3;k++){
         float f=t*5+k*2.3;
         float2 root=k==0 ? _Roots.xy : (k==1 ? _Roots.zw : _Tips.xy); root.y-=.035;
         float y=(p.y-root.y)/(.25+.045*sin(f));
         float x=abs(p.x-root.x-.053*y*sin(y*6-f));
         float fire=saturate(1-x/(.072*saturate(1-y)+.001))*smoothstep(0,.13,y)*saturate((1-y)*2);
         energy+=fire*outer*1.4;
         white+=fire*fire*.6*outer;
       }
     }
     [unroll] for(int j=0;j<6;j++){
       float phase=j*2.4+_Phase;
       float pulse=.5+.5*sin(t*(2+j*.27)+phase*3);
       float angle=phase+t*.21;
       float2 pt=float2(cos(angle),sin(angle))*(h+.05+.075*sin(phase));
       if(_Tier>4.5 && _Tier<5.5) {
         float rise=frac(t*.48+j*.37+_Phase);
         pt=float2(sin(phase)*h.x+.05*sin(t*3+phase),lerp(-h.y,h.y+.16,rise));
         energy+=saturate(1-length((p-pt)*float2(44,23)))*sin(rise*3.14159);
       } else {
         float r=(_Tier<1.5 || _Tier>5.5) ? .097 : (_Tier>2.5 && _Tier<3.5 ? .08 : .045);
         white+=spark(p-pt,r*(.44+pulse))*(.25+.85*pulse);
       }
     }
     float edgeFade=1-smoothstep(.63,.747,max(abs(p.x),abs(p.y)));
     float3 shine=_Tier>5.5 ? float3(1,.93,.56) : (_Tier>4.5 ? float3(1,.79,.14) : float3(1,1,1));
     float3 tint=lerp(_Tint.rgb,shine,saturate(white+.4*max(0,energy-.77)));
     return float4(tint,edgeFade*saturate(energy+white));
   }
   ENDCG
  }
 }
}
