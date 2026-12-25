/* Draws the game's own models (scene_<name>.js, from art/styles/pack.py) three ways: as the game does today (a port of
   GD/Model and data/light.json), painted, and as a clear line comic. The same shaders make the page's pictures and run
   its live view and phone test. WebGL 2, no libraries. */
'use strict';
window.Looks=(()=>{
const lin=h=>[1,3,5].map(i=>{const c=parseInt(h.slice(i,i+2),16)/255;return c<=.04045?c/12.92:Math.pow((c+.055)/1.055,2.4);});
const raw=h=>[1,3,5].map(i=>parseInt(h.slice(i,i+2),16)/255);
const norm=v=>{const l=Math.hypot(...v)||1;return v.map(x=>x/l);};

/* ------------------------------------------------ today's light, from data/light.json */
const SUN=lin('#ffe2b0').map(c=>c*3.4*.2),FILL=3.4*.8;
const AMB=(()=>{const S=raw('#cfd9f0').map(c=>c*FILL),E=raw('#6c7384').map(c=>c*FILL),G=raw('#1c2028').map(c=>c*FILL),f=[[0,0,0],[0,0,0],[0,0,0]];
 for(let l=0;l<3;l++)for(let c=0;c<3;c++){let s=0;const n=400,h=2/n;for(let i=0;i<n;i++){const u=-1+(i+.5)*h,P=l===0?1:l===1?u:(3*u*u-1)/2,L=u>=0?E[c]+(S[c]-E[c])*u:E[c]+(G[c]-E[c])*-u;s+=L*P*h;}f[l][c]=(2*l+1)/2*s;}
 return [f[0].map((v,c)=>v-f[2][c]/8),f[1].map(v=>v*2/3),f[2].map(v=>v*3/8)];})();

/* ------------------------------------------------ the variants. palette: material name -> colour; paints: today's paint -> [main, accent] */
const WARM={paint_1:1,paint_2:1,paint_base:'#8d8270',paint_base_dark:'#5b5468',metal:'#8d97ac',metal_light:'#b9c2d4',metal_mid:'#6d7690',metal_dark:'#3f4058',metal_black:'#262438',
 station_white:'#b7aebf',station_grey:'#867e98',station_dark:'#4a4466',hull_light:'#e0d4bc',hull_mid:'#a9a0a0',hull_dark:'#6f6678',rock:'#94705c',rock_dark:'#5c4250',rock_light:'#bc9478',
 solar:'#284a96',solar_dark:'#1c2c5c',crew_1:'#c9a25c',crew_1_dark:'#7c5a40',deck_plate:'#4a4660',tile:'#5c5874',tile_edge:'#8a84a4',furn_dark:'#4c4a62',furn_light:'#e4dccc',furn_mid:'#a49cb0',
 trim_orange:'#e0662c',hazard:'#f2b628'};
const SOFT={paint_base:'#c9b79c',paint_base_dark:'#9a84a0',metal:'#b7b4c8',metal_light:'#e0dae4',metal_mid:'#9c97b4',metal_dark:'#6a648c',metal_black:'#47406a',
 station_white:'#e8dcc8',station_grey:'#b9a9c0',station_dark:'#7a6c9c',hull_light:'#f2e6cc',rock:'#c19078',rock_dark:'#8c6274',rock_light:'#e2b69a',solar:'#5a78b8',solar_dark:'#46589a',
 crew_1:'#e6c07c',crew_1_dark:'#a87c5c',deck_plate:'#8a80a0',tile:'#a49ab8',tile_edge:'#cfc4d8',furn_dark:'#8078a0',furn_light:'#f4ead4',furn_mid:'#c4bad0',trim_orange:'#e07c48',hazard:'#efbc4a'};
const WORN={paint_base:'#5f574e',paint_base_dark:'#3a3438',metal:'#6e6c6a',metal_light:'#98948c',metal_mid:'#54504e',metal_dark:'#302c2e',metal_black:'#1c1a1c',
 station_white:'#8a847a',station_grey:'#605a54',station_dark:'#36322f',hull_light:'#b0a794',rock:'#76604e',rock_dark:'#45372f',rock_light:'#9a806a',crew_1:'#a8884c',crew_1_dark:'#64482e',
 deck_plate:'#34302e',tile:'#423c38',tile_edge:'#6a6058',furn_dark:'#3c3634',furn_light:'#b8ae98',furn_mid:'#7c746a'};
const FLAT={paint_base:'#d9c8a4',paint_base_dark:'#a58c8a',metal:'#b4bcc4',metal_light:'#dbe0e0',metal_mid:'#8d93a8',metal_dark:'#55567a',metal_black:'#34324e',
 station_white:'#ece2c8',station_grey:'#b9b0b8',station_dark:'#746e90',hull_light:'#f6eed4',hull_mid:'#c8c0b8',rock:'#cf9d7e',rock_dark:'#a8746a',rock_light:'#e8bc98',solar:'#5572a0',solar_dark:'#3c4a78',
 crew_1:'#eab95a',crew_1_dark:'#b07c4a',deck_plate:'#6c6a8c',tile:'#8886a4',tile_edge:'#c4c0d0',furn_dark:'#5c5a7c',furn_light:'#f6ecd0',furn_mid:'#c8c4cc',window_glass:'#3f6f8a',trim_orange:'#e07b54',hazard:'#eab556'};
const paints=(a,b,c,d,e,f)=>({steel:[a,b],red:[c,d],blue:[e,f]});

const P={sun:[-.5,.72,-.48],sunCol:'#fff0d4',sunK:1.55,shadow:'#3a2a70',mid:'#7a6a9a',deep:'#241640',rim:'#46c8ff',rimK:.65,rimDir:[.75,.25,.6],edge:'#fff0d0',edgeK:.85,edgeW:.07,fold:.45,
 brush:.34,hue:.16,wear:.45,grime:0,grad:.22,gloss:.18,expo:1,sat:1.06,bloom:.75,vig:.3,grain:0,
 sky:{base:'#0b0a1c',clouds:[['#5b2a6e',.14,.2,.6,1],['#12707a',.82,.16,.55,.95],['#a8474f',.62,.95,.45,.5],['#1d2f6a',.45,.55,.8,.55]],dust:.55,stars:1},
 fx:{engine:['#2a8cff','#e8fbff'],enemy:['#ff5a2a','#ffe2b0'],mine:['#4dffb0','#ffffff'],bolt:['#ff3d4f','#ffd0d0']},pal:WARM,paints:paints('#e07a2c','#2f9c90','#b8314c','#e8d8c0','#3b74b8','#e8b04a')};
const I={sun:[-.5,.72,-.48],line:'#241f38',lineW:1.7,hull:2.4,thr:.32,shadowMul:'#8a86c0',shadowK:1.15,light:1.2,hatch:1,dots:0,expo:1,sat:1,bloom:0,vig:0,grain:.09,
 sky:{base:'#1f2a4a',clouds:[['#3a6a80',.78,.2,.7,1],['#34507a',.14,.82,.65,1]],steps:4,dust:0,stars:.6},
 fx:{engine:['#49c6e8','#fdf6dc'],enemy:['#f2724e','#ffe8b8'],mine:['#8ef0b4','#ffffff'],bolt:['#ff5468','#ffe0e0']},pal:FLAT,paints:paints('#e07b54','#8fb8a8','#a8486c','#f1e4c3','#5478a8','#eab556')};
const V={
 today:{mode:0,name:'Today',bloom:.5,fx:{engine:['#6fd4f4','#e8fbff'],enemy:['#6fd4f4','#e8fbff'],mine:['#ff5a4a','#ffffff'],bolt:['#ff5a4a','#ffffff']},sky:{base:'#07080b',clouds:[],dust:0,stars:.7,flat:true},pal:{},paints:null},
 p1:{...P,mode:1,name:'Workshop'},
 p2:{...P,mode:1,name:'Company colours',pal:{},paints:null,edgeK:.7,brush:.28,hue:.1,sunK:1.9,shadow:'#2c2a5c',mid:'#66688c',
  sky:{base:'#070a14',clouds:[['#1d3b66',.78,.18,.6,.85],['#3c2250',.14,.85,.55,.6]],dust:.6,stars:1}},
 p3:{...P,mode:1,name:'Battle worn',pal:WORN,paints:paints('#9a5a24','#4f6c62','#6c2420','#a89c84','#3c5468','#a8842c'),wear:1,grime:.85,edgeK:.7,brush:.5,hue:.2,sunCol:'#ffd49a',sunK:1.75,shadow:'#2a1c30',mid:'#6a5450',deep:'#160e14',
  rim:'#ff9a48',rimK:.8,gloss:.3,sky:{base:'#0c0909',clouds:[['#6c3a1c',.8,.18,.6,.9],['#1c3c40',.15,.82,.6,.75],['#3a241c',.5,.5,.8,.5]],dust:.8,stars:.8},fx:{engine:['#3a78d8','#e0f0ff'],enemy:['#ff5a20','#ffd090'],mine:['#ffb030','#fff4d0'],bolt:['#ff3020','#ffc0a0']}},
 p4:{...P,mode:1,name:'Gouache',pal:SOFT,paints:paints('#f0a838','#c8503c','#70305c','#f0dcc0','#4c84ac','#e8c060'),edgeK:.35,fold:.25,brush:.55,hue:.28,wear:.12,grad:.22,gloss:.08,expo:.92,sunCol:'#fff2dc',sunK:1.15,shadow:'#6a58a0',mid:'#a88cb0',deep:'#4a3870',
  rim:'#ffb0a0',rimK:.7,grain:.05,sky:{base:'#1c1c56',clouds:[['#2c8a96',.82,.16,.6,1],['#d8607a',.12,.22,.55,.8],['#f0a060',.55,1.02,.6,.9]],dust:0,stars:.6},vig:.2},
 p5:{...P,mode:1,name:'Night shift',pal:{...WARM,paint_base:'#5c6274',paint_base_dark:'#343850',rock:'#6a5c64',rock_dark:'#40344a',rock_light:'#8c7c84',station_white:'#8c92a8',station_grey:'#5c6280',station_dark:'#2c3050',hull_light:'#c4ccdc'},
  paints:paints('#c86a20','#2a7c88','#8c2034','#b8c0d0','#2c5c98','#c89838'),sunCol:'#ffd8a8',sunK:1.7,shadow:'#101c48',mid:'#3c4c7c',deep:'#070a1e',rim:'#30e0ff',rimK:1.5,edge:'#c8e8ff',edgeK:.75,gloss:.45,brush:.22,hue:.1,bloom:1,vig:.4,
  sky:{base:'#04060e',clouds:[['#12406a',.8,.15,.55,.8],['#3a1858',.16,.9,.5,.6]],dust:.75,stars:1.1}},
 l1:{...I,mode:2,name:'Moebius'},
 l2:{...I,mode:2,name:'Bold print',lineW:2.6,hull:3.6,line:'#0e0b16',hatch:0,thr:.4,shadowMul:'#6458a8',shadowK:1.1,light:1.12,sat:1.2,grain:.04,
  paints:paints('#ff7a1c','#12b0a0','#e8203c','#fff0d0','#2868e0','#ffc020'),sky:{base:'#171a52',clouds:[['#2c2c88',.75,.25,.75,1],['#57207a',.14,.85,.6,1]],steps:3,dust:0,stars:.8},
  fx:{engine:['#20c8ff','#ffffff'],enemy:['#ff4a20','#ffe060'],mine:['#60ff70','#ffffff'],bolt:['#ff1838','#ffffff']}},
 l3:{...I,mode:2,name:'Company ink',pal:{},paints:null,line:'#05060a',lineW:1.5,hull:2,thr:.3,shadowMul:'#7078a8',shadowK:1,light:2.3,hatch:1,grain:.05,sky:{base:'#090c16',clouds:[['#131c30',.78,.2,.7,1],['#171428',.14,.85,.6,1]],steps:3,dust:0,stars:.9},
  fx:{engine:['#6fd4f4','#ffffff'],enemy:['#ff7a4a','#ffe8b8'],mine:['#ff5a4a','#ffffff'],bolt:['#ff5a4a','#ffe0e0']}},
 l4:{...I,mode:2,name:'Sand and paper',line:'#5a3a3c',lineW:1.35,hull:1.8,hatch:0,thr:.3,shadowMul:'#c08890',shadowK:1.05,light:1.12,grain:.13,fog:'#e6c9a0',
  pal:{...FLAT,paint_base:'#f2dcae',station_white:'#f4e4c0',station_grey:'#d8bca0',station_dark:'#a8807c',metal_dark:'#8c6c74',metal_black:'#6c505c',rock:'#d8a074',rock_dark:'#b0766c',rock_light:'#eec090',solar:'#6c8c9c',solar_dark:'#547084'},
  paints:paints('#c8583c','#5c8c84','#8c3850','#f4e0b8','#4c6c90','#dc9c3c'),sky:{base:'#e6c9a0',clouds:[['#d8a884',.8,.18,.7,1],['#f0dcb0',.2,.8,.7,1],['#c89488',.6,1.0,.5,1]],steps:3,dust:0,stars:0,dots:'#8c6058'},
  fx:{engine:['#2c6c84','#fff4dc'],enemy:['#b8402c','#ffe8b8'],mine:['#14745c','#e8fff0'],bolt:['#96102c','#ffb8a8']}},
 l5:{...I,mode:2,name:'Night ink',line:'#8fe6ff',lineW:1.35,hull:2,hatch:0,dots:1,thr:.34,shadowMul:'#3a4070',shadowK:1,light:1,grain:.03,bloom:.45,
  pal:{paint_base:'#22324e',paint_base_dark:'#18223a',metal:'#2c3e5c',metal_light:'#3e5678',metal_mid:'#253450',metal_dark:'#141d32',metal_black:'#0e1424',station_white:'#2c3c5c',station_grey:'#1f2c48',station_dark:'#131a30',hull_light:'#4a6488',
   rock:'#2a2c48',rock_dark:'#1c1c34',rock_light:'#3c3c5c',crew_1:'#4c4836',crew_1_dark:'#2c2a24',deck_plate:'#141c30',tile:'#1c2840',tile_edge:'#34486c',furn_dark:'#1c2438',furn_light:'#54709c',furn_mid:'#34486c',solar:'#14285c',window_glass:'#0e2c44'},
  paints:paints('#a85c24','#1c7078','#8c2038','#5c6480','#24508c','#8c7430'),sky:{base:'#050a16',clouds:[['#0a1a30',.78,.2,.7,1],['#101030',.15,.85,.6,1]],steps:3,dust:0,stars:.8,dots:'#1c4a64'},
  fx:{engine:['#2cc8f0','#e8ffff'],enemy:['#ff5a70','#ffe0e0'],mine:['#ffb23d','#fff0d0'],bolt:['#ff4a60','#ffd0d0']}},
};
const ORDER=['today','p1','p2','p3','p4','p5','l1','l2','l3','l4','l5'];
const TODAY_PAINT={steel:['#4a4f57','#b0602c'],red:['#5c2f2a','#8f8a80'],blue:['#2c4560','#a0442c']};
const BASE={paint_1:'#4a4f57'};

/* ------------------------------------------------ shaders */
const HEAD='#version 300 es\nprecision highp float;precision highp int;precision highp sampler2D;\n';
const NOISE=`
float h13(vec3 p){p=fract(p*.3183099+vec3(.71,.113,.419));p+=dot(p,p.yzx+19.19);return fract((p.x+p.y)*p.z);}
float n3(vec3 x){vec3 i=floor(x),f=fract(x);f=f*f*(3.-2.*f);
 return mix(mix(mix(h13(i),h13(i+vec3(1,0,0)),f.x),mix(h13(i+vec3(0,1,0)),h13(i+vec3(1,1,0)),f.x),f.y),mix(mix(h13(i+vec3(0,0,1)),h13(i+vec3(1,0,1)),f.x),mix(h13(i+vec3(0,1,1)),h13(i+1.),f.x),f.y),f.z);}`;
const VS=HEAD+`
layout(location=0)in vec3 aPos;layout(location=1)in vec3 aNrm;layout(location=2)in vec3 aSmooth;layout(location=3)in vec3 aDist;layout(location=4)in uvec4 aKind;layout(location=5)in vec4 aAo;
uniform mat4 uModel,uView;uniform mat3 uNormal;uniform float uHull,uScale;uniform vec2 uRes;
out vec3 vW,vN,vD;out float vAo;flat out uvec4 vK;
void main(){vec4 w=uModel*vec4(aPos,1.);vW=w.xyz;vN=uNormal*aNrm;vD=aDist*uScale;vK=aKind;vAo=aAo.r;
 gl_Position=uView*w;
 if(uHull>0.){vec3 n=normalize(uNormal*aSmooth);vec4 c=uView*vec4(w.xyz+n,1.);vec2 d=normalize((c.xy/c.w-gl_Position.xy/gl_Position.w)*uRes+1e-6);gl_Position.xy+=d*uHull*2./uRes*gl_Position.w;gl_Position.z+=.00002*gl_Position.w;}}`;
const FS=HEAD+NOISE+`
in vec3 vW,vN,vD;in float vAo;flat in uvec4 vK;out vec4 o;
uniform sampler2D uMats;uniform vec3 uP1,uP2,uVein,uCam;uniform int uMode,uGroup;uniform float uHull,uPx;
uniform vec3 uSun,uSunCol,uAmb0,uAmb1,uAmb2,uShadow,uMid,uDeep,uRim,uRimDir,uEdge,uLine,uShadowMul,uFog;
uniform float uSunK,uRimK,uEdgeK,uEdgeW,uFold,uBrush,uHue,uWear,uGrime,uGrad,uGloss,uLineW,uThr,uShadowK,uLight,uHatch,uDots,uFogK,uBaked;
uniform int uLamps;uniform vec3 uLampPos[48],uLampCol[48];uniform float uLampR[48];
vec3 sq(vec3 c){return c*c;}
void main(){
 int mi=int(vK.w);vec4 a=texelFetch(uMats,ivec2(mi,0),0),b=texelFetch(uMats,ivec2(mi,1),0),c=texelFetch(uMats,ivec2(mi,2),0);
 vec3 base=a.rgb,emit=b.rgb;float metal=a.a,rough=b.a;int slot=int(c.r+.5),cls=int(c.g+.5);
 if(slot==1)base=uP1;else if(slot==2)base=mix(uP1,vec3(.0144,.0176,.0273),.3);else if(slot==3)base=uP2;else if(slot==4)base=mix(uP2,vec3(.0144,.0176,.0273),.3);
 else if(slot>=5){float k=slot==7?.55:1.;base=uVein*k;emit=uVein*(slot==6?3.5:slot==5?2.5:1.2);}
 if(uHull>0.){o=vec4(uLine,1.);return;}
 vec3 n=normalize(vN),V=normalize(uCam-vW);if(!gl_FrontFacing)n=-n;
 if(cls==3){float ridge=1.-abs(n3(vW*1.25)*2.-1.);float lava=smoothstep(.72,.9,ridge);base=mix(vec3(.022,.018,.02),uVein,lava);emit=uVein*lava*1.5;}
 /* distance to the nearest sharp edge, per kind: baked into the model (design/two-looks: the one new vertex value) */
 vec3 ad=abs(vD),fw=max(fwidth(vD),vec3(1e-5));float dOut=1e4,dIn=1e4,dPx=1e4;
 for(int i=0;i<3;i++){uint k=i==0?vK.x:i==1?vK.y:vK.z;if(k==0u)continue;dPx=min(dPx,ad[i]/fw[i]);if(k==1u)dOut=min(dOut,ad[i]);else if(k==2u)dIn=min(dIn,ad[i]);}
 bool glow=dot(emit,vec3(1))>0.;
 vec3 col;
 if(uMode==0){                                   /* the game today: GD/Model */
  vec3 alb=base*pow(clamp(vAo,0.,1.),3.);float r=max(rough*rough,.002),r2=r*r;
  vec3 diff=alb*.96*(1.-metal),f0=mix(vec3(.04),alb,metal);
  vec3 H=normalize(uSun+V);float nh=clamp(dot(n,H),0.,1.),lh=clamp(dot(uSun,H),0.,1.),dd=nh*nh*(r2-1.)+1.00001;
  float spec=r2/(dd*dd*max(.1,lh*lh)*(rough*rough*4.+2.));
  col=(diff+f0*spec)*uSunCol*clamp(dot(n,uSun),0.,1.);
  vec3 amb=max(uAmb0+uAmb1*n.y+uAmb2*n.y*n.y,0.);
  col+=amb*diff;
  if(metal>.5){vec3 R=reflect(-V,n);float y=R.y,pr=rough,bl=rough*.35;
   vec3 env=mix(vec3(.051,.059,.102),vec3(.349,.502,.902),clamp(y,0.,1.))+vec3(1.,.941,.816)*exp(-pow((y-.15)/(.12+bl),2.))*(.12/(.12+bl))+exp(-pow((y-.9)/(.06+bl),2.))*(.06/(.06+bl))*clamp(.5+R.x,0.,1.);
   float fres=pow(1.-clamp(dot(n,V),0.,1.),4.);col+=env*2.9*(1./(r2+1.))*mix(f0,vec3(clamp(1.-pr+metal,0.,1.)),fres);}
  for(int i=0;i<uLamps;i++){vec3 L=uLampPos[i]-vW;float d2=dot(L,L),R2=uLampR[i]*uLampR[i];if(d2>R2)continue;float q=d2/R2,att=clamp(1.-q*q,0.,1.);vec3 l=L*inversesqrt(d2);col+=diff*uLampCol[i]*att*att/max(d2,.3)*clamp(dot(n,l),0.,1.);}
  col+=emit;
 }else if(uMode==1){                              /* painted */
  vec3 q=vW;float wob=n3(q*1.15)*.65+n3(q*3.1)*.35,stroke=cls==2?n3(q*4.5):n3(vec3(q.x*1.6+q.z*.6,q.y*4.,q.z*7.5-q.x*2.)),drift=n3(q*.42+7.);
  vec3 alb=base*(1.+(wob-.5)*uBrush*1.5+(stroke-.5)*uBrush);
  alb*=mix(vec3(1.-uHue*.7,1.,1.+uHue),vec3(1.+uHue,1.,1.-uHue),smoothstep(.3,.7,drift));
  alb*=1.+uGrad*(clamp(vW.y*.45,-.6,1.)-.35);
  if(uGrime>0.){float streak=n3(vec3(q.x*6.5,q.y*3.,q.z*1.1)),blot=n3(q*.8+3.);
   float g=clamp((1.-vAo)*1.4+smoothstep(.55,.8,streak)*.55+smoothstep(.56,.8,blot)*.55+(1.-smoothstep(0.,.22,dIn))*.5,0.,1.)*uGrime;alb=mix(alb,vec3(.016,.009,.006),g*.75);}
  float px1=max(uEdgeW,uPx*1.1);
  float hi=(1.-smoothstep(px1*.35,px1,dOut))*(cls==1?0.:cls==2?.4:1.);
  float lo=1.-smoothstep(0.,max(uEdgeW*2.2,uPx*2.),dIn);
  if(uWear>0.&&cls==0){float chip=smoothstep(.56,.68,n3(q*5.5)*.7+n3(q*13.)*.3)*(1.-smoothstep(0.,px1*3.,dOut));alb=mix(alb,vec3(.62,.54,.42),chip*uWear*.85);}
  alb=mix(alb,alb*1.6+uEdge*.11,hi*uEdgeK);
  alb*=1.-lo*uFold*(.7+.6*wob);
  float half_=pow(dot(n,uSun)*.5+.5,1.7);
  vec3 light=mix(uShadow,uMid,smoothstep(0.,.34,half_));light=mix(light,uSunCol*uSunK,smoothstep(.3,.9,half_+(wob-.5)*.12));
  float occ=smoothstep(.12,1.,vAo);
  col=alb*mix(uDeep,light,occ);
  float fres=1.-clamp(dot(n,V),0.,1.);
  col+=uRim*smoothstep(.2,.9,fres+.2)*clamp(dot(n,normalize(uRimDir)),0.,1.)*uRimK*occ*(cls==2?.25:.7);
  float sp=pow(clamp(dot(n,normalize(uSun+V)),0.,1.),28.);
  col+=vec3(1.,.82,.58)*sp*(metal>.5?.9:uGloss)*occ*(cls==2?0.:1.);
  if(cls==1){float t=clamp(n.z*-.9+n.x*.4+.55+(stroke-.5)*.2,0.,1.);col=mix(vec3(.004,.012,.034),vec3(.11,.5,.66),smoothstep(.25,.9,t))+vec3(.9)*smoothstep(.9,.96,dot(n,normalize(uSun+V)));}
  for(int i=0;i<uLamps;i++){vec3 L=uLampPos[i]-vW;float d2=dot(L,L),R2=uLampR[i]*uLampR[i];if(d2>R2)continue;float q_=d2/R2,att=clamp(1.-q_*q_,0.,1.);vec3 l=L*inversesqrt(d2);col+=alb*uLampCol[i]*att*att/max(d2,.45)*(.25+.75*clamp(dot(n,l),0.,1.))*.55;}
  if(cls==2&&uGroup==5){col+=uRim*pow(fres,2.5)*.7;}
  if(glow)col=emit+alb*.3;
 }else{                                           /* clear line */
  float lit=step(uThr,dot(n,uSun));float shade=(1.-lit)+step(vAo,.52)*lit;shade=clamp(shade,0.,1.);
  vec3 alb=base;
  col=mix(alb*uLight,alb*uShadowMul*uShadowK,shade);
  col+=step(.93,dot(n,uSun))*.035*uLight*step(shade,.5);
  vec2 fc=gl_FragCoord.xy;
  if(uHatch>0.&&shade>.5&&fract((fc.x+fc.y)/8.)<.2)col*=.55;
  if(uDots>0.){vec2 g=fract(mat2(.707,-.707,.707,.707)*fc/6.)-.5;if(shade>.5&&length(g)<.26)col=mix(col,uLine,.28);}
  if(cls==1){float s=step(fract((fc.x-fc.y*.6)/54.),.16);col=mix(alb,vec3(.55,.8,.86),s*(uLine.g>.5?.15:.8));}
  for(int i=0;i<uLamps;i++){vec3 L=uLampPos[i]-vW;float d=length(L)/uLampR[i];col+=alb*uLampCol[i]*step(d,.34)*.07;}
  if(glow)col=clamp(emit,0.,1.)*.95+.03;
  if(uFogK>0.&&uGroup>=3)col=mix(col,uFog,uGroup==5?.45:uGroup==4?.18:0.);
  if(uBaked>0.){float w=uLineW*(uGroup>=4?.75:1.);float line=1.-smoothstep(w*.5-.5,w*.5+.5,dPx);col=mix(col,uLine,line*(glow?.4:1.)*(uGroup==5?0.:1.));}
 }
 o=vec4(col,1.);}`;
const PREFS=HEAD+`in vec3 vW,vN;in vec3 vD;in float vAo;flat in uvec4 vK;uniform vec3 uCam;out vec4 o;
void main(){vec3 n=normalize(vN);if(!gl_FrontFacing)n=-n;o=vec4(n,distance(uCam,vW)+float(vK.w)*0.);}`;
const QUAD=HEAD+`out vec2 uv;void main(){vec2 p=vec2((gl_VertexID<<1)&2,gl_VertexID&2);uv=p;gl_Position=vec4(p*2.-1.,0,1);}`;
const SKY=HEAD+NOISE+`in vec2 uv;out vec4 o;uniform vec3 uBase,uCol[4],uDot;uniform vec4 uBlob[4];uniform int uCount,uSteps;uniform float uDust,uAspect;
float fbm(vec2 p){float s=0.,a=.5;for(int i=0;i<6;i++){s+=a*n3(vec3(p,float(i)*1.7));p=p*2.03+11.3;a*=.55;}return s*.93;}
void main(){vec2 p=vec2(uv.x*uAspect,1.-uv.y)*3.;
 vec2 w=vec2(fbm(p+vec2(3.1,1.7)),fbm(p+vec2(8.3,2.8)))-.5;float f=fbm(p+w*2.6);
 float ridge=1.-abs(fbm(p*1.7+w.yx*3.)*2.-1.);vec3 col=uBase;
 for(int i=0;i<uCount;i++){float d=length(vec2((uv.x-uBlob[i].x)*uAspect,1.-uv.y-uBlob[i].y));float m=exp(-pow(d/uBlob[i].z,2.));
  float g=fbm(p*1.3+float(i)*5.+w);float shape=smoothstep(.34,.82,f*.6+g*.5)*m;
  if(uSteps>0){float s=floor(clamp(shape*1.7,0.,.999)*float(uSteps))/float(uSteps-1);col=mix(col,uCol[i],clamp(s,0.,1.));}
  else col+=uCol[i]*(shape*uBlob[i].w+pow(ridge,6.)*m*smoothstep(.35,.7,g)*uBlob[i].w*.45);}
 float lane=smoothstep(.5,.74,fbm(p*2.1+w*2.));col=mix(col,uBase,lane*uDust);
 if(uDot.r>=0.){vec2 g=fract(mat2(.866,-.5,.5,.866)*gl_FragCoord.xy/10.)-.5;if(length(g)<smoothstep(.36,.8,fbm(p*1.5+4.))*.34)col=mix(col,uDot,.4);}
 o=vec4(col,1.);}`;
const BLIT=HEAD+`in vec2 uv;out vec4 o;uniform sampler2D uTex;void main(){o=texture(uTex,uv);}`;
const FXVS=HEAD+`layout(location=0)in vec3 aPos;layout(location=1)in vec2 aUv;layout(location=2)in vec4 aCol;uniform mat4 uView;out vec2 vUv;out vec4 vC;void main(){vUv=aUv;vC=aCol;gl_Position=uView*vec4(aPos,1.);}`;
/* kind in vC.a: 0 flame, 1 beam, 2 round glow, 3 star */
const FXFS=HEAD+NOISE+`in vec2 vUv;in vec4 vC;out vec4 o;uniform float uHard,uToday,uTime;uniform vec3 uCore;
void main(){int k=int(vC.a+.5);float t=vUv.x,s=vUv.y;vec3 col=vC.rgb,c=vec3(0);float al=0.;
 if(k==0){float wob=uToday>0.?.5:n3(vec3(t*7.-uTime*9.,s*3.,1.));float half_=(.5+.55*sin(min(1.45,t*1.9+.35)))*pow(max(0.,1.-t),.55)*(.75+.5*wob);float r=abs(s)/max(half_,1e-3);
  if(uHard>0.||uToday>0.){float a1=smoothstep(1.,.88,r),a2=smoothstep(.55,.43,r)*step(t,.62);c=mix(col,uCore,a2);al=a1*(uToday>0.&&t>.7?.45:1.);}
  else{float g=exp(-r*r*1.6)*pow(1.-t,.8),core=exp(-r*r*5.5)*pow(1.-t,1.7);float dia=1.+.5*pow(max(0.,sin(t*21.)),6.)*(1.-t);c=col*g*dia*1.5+uCore*core*1.7;al=1.;}}
 else if(k==1){if(uHard>0.){float a1=smoothstep(.62,.5,abs(s)),a2=smoothstep(.26,.18,abs(s));c=mix(col,uCore,a2);al=a1;}else{float wob=1.+.2*sin(t*55.-uTime*20.);c=col*(exp(-pow(s*2.2/wob,2.))*.55+exp(-pow(s*5.5,2.))*1.3)+uCore*exp(-pow(s*13.,2.))*1.4;al=1.;}}
 else if(k==2){float r=length(vec2(t,s));if(uHard>0.){al=smoothstep(.55,.45,r);c=col;}else{c=col*exp(-r*r*4.5)*1.3;al=1.;}}
 else{float r=length(vec2(t,s));al=smoothstep(1.,.4,r);c=col;}
 o=vec4(c*al,(uHard>0.||uToday>0.)?al:0.);}`;
const DOWN=HEAD+`in vec2 uv;out vec4 o;uniform sampler2D uTex;uniform vec2 uStep;uniform float uThr;
void main(){vec3 c=vec3(0);for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)c+=texture(uTex,uv+uStep*vec2(x,y)).rgb;c*=.25;
 if(uThr>0.){float l=max(c.r,max(c.g,c.b));float s=clamp(l-uThr+.5,0.,1.);s=s*s*.5;c*=max(s,l-uThr)/max(l,1e-4);}o=vec4(c,1.);}`;
const COMP=HEAD+NOISE+`in vec2 uv;out vec4 o;uniform sampler2D uTex,uB1,uB2,uB3,uB4,uNd;uniform int uMode,uLines;uniform float uBloom,uExpo,uSat,uVig,uGrain,uLineW;uniform vec2 uRes;uniform vec3 uLine;
vec3 neutral(vec3 x){const float a=.2,b=.29,c=.24,d=.272,e=.02,f=.3;vec3 w=vec3(5.3);vec3 ws=1./((w*(a*w+c*b)+d*e)/(w*(a*w+b)+d*f)-e/f);x*=ws;x=(x*(a*x+c*b)+d*e)/(x*(a*x+b)+d*f)-e/f;return x*ws;}
vec3 toLog(vec3 x){return mix(x*5.367655+.092809,.247190*log(5.555556*x+.052272)/log(10.)+.385537,step(.010591,x));}
vec3 fromLog(vec3 x){return mix((x-.092809)/5.367655,(pow(vec3(10.),(x-.385537)/.247190)-.052272)/5.555556,step(.1496582,x));}
vec3 srgb(vec3 c){c=clamp(c,0.,1.);return mix(c*12.92,1.055*pow(c,vec3(1./2.4))-.055,step(.0031308,c));}
void main(){vec3 c=texture(uTex,uv).rgb;
 if(uLines>0){                                    /* ink found on screen from depth and normals (the other way to draw lines) */
  vec2 p=uLineW*.5/uRes;vec4 m=texture(uNd,uv);float ink=0.;
  vec2 dirs[4]=vec2[](vec2(1,0),vec2(0,1),vec2(1,1),vec2(-1,1));
  for(int i=0;i<4;i++){vec4 a=texture(uNd,uv+dirs[i]*p),b=texture(uNd,uv-dirs[i]*p);
   float zm=m.a<=0.?1000.:m.a,za=a.a<=0.?1000.:a.a,zb=b.a<=0.?1000.:b.a;
   if(abs(za+zb-2.*zm)>.45+zm*.004&&zm<=min(za,zb)+.05)ink=1.;
   if(m.a>0.&&a.a>0.&&dot(m.rgb,a.rgb)<.6)ink=max(ink,.9);}
  c=mix(c,uLine,ink);}
 vec3 bl=(texture(uB1,uv).rgb+texture(uB2,uv).rgb+texture(uB3,uv).rgb+texture(uB4,uv).rgb)*.25;
 c+=bl*uBloom*(uMode==0?1.6:2.4);
 if(uMode==0){c=neutral(max(c*pow(2.,.25),0.));c=fromLog((toLog(c)-.4135884)*1.25+.4135884);float l=dot(c,vec3(.2126,.7152,.0722));c=max(mix(vec3(l),c,1.25),0.);}
 else{c*=uExpo;if(uMode==1){vec3 k=vec3(.72);c=mix(c,k+(1.-k)*(1.-exp(-(c-k)/(1.-k))),step(k,c));}float l=dot(c,vec3(.2126,.7152,.0722));c=max(mix(vec3(l),c,uSat),0.);}
 vec2 d=uv-.5;c*=1.-uVig*smoothstep(.12,.9,dot(d,d)*2.);
 vec3 s=srgb(c);
 if(uGrain>0.){vec2 px=uv*uRes;float g=n3(vec3(px/1.7,1.))-.5,m=n3(vec3(px/60.,4.))-.5,f=n3(vec3(px.x/11.,px.y/1.4,7.))-.5;s*=1.+(g*1.3+m+f*.4)*uGrain;}
 o=vec4(s,1.);}`;

/* ------------------------------------------------ GL helpers */
let gl,canvas,progs,scenes={},cur=null,targets=null,skyCache={},samples=4,hdr=true,empty;
function program(vs,fs){const p=gl.createProgram();for(const [t,s] of [[gl.VERTEX_SHADER,vs],[gl.FRAGMENT_SHADER,fs]]){const sh=gl.createShader(t);gl.shaderSource(sh,s);gl.compileShader(sh);if(!gl.getShaderParameter(sh,gl.COMPILE_STATUS))throw new Error(gl.getShaderInfoLog(sh));gl.attachShader(p,sh);}
 gl.linkProgram(p);if(!gl.getProgramParameter(p,gl.LINK_STATUS))throw new Error(gl.getProgramInfoLog(p));
 const u={},n=gl.getProgramParameter(p,gl.ACTIVE_UNIFORMS);for(let i=0;i<n;i++){const name=gl.getActiveUniform(p,i).name.replace('[0]','');u[name]=gl.getUniformLocation(p,name);}return {p,u};}
function texture(w,h,fmt,filter){const t=gl.createTexture();gl.bindTexture(gl.TEXTURE_2D,t);gl.texStorage2D(gl.TEXTURE_2D,1,fmt,w,h);for(const [k,v] of [[gl.TEXTURE_MIN_FILTER,filter],[gl.TEXTURE_MAG_FILTER,filter],[gl.TEXTURE_WRAP_S,gl.CLAMP_TO_EDGE],[gl.TEXTURE_WRAP_T,gl.CLAMP_TO_EDGE]])gl.texParameteri(gl.TEXTURE_2D,k,v);return t;}
function fbo(tex){const f=gl.createFramebuffer();gl.bindFramebuffer(gl.FRAMEBUFFER,f);gl.framebufferTexture2D(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.TEXTURE_2D,tex,0);return f;}
function msaa(w,h,fmt,n){const f=gl.createFramebuffer(),c=gl.createRenderbuffer(),d=gl.createRenderbuffer();
 gl.bindRenderbuffer(gl.RENDERBUFFER,c);gl.renderbufferStorageMultisample(gl.RENDERBUFFER,n,fmt,w,h);gl.bindRenderbuffer(gl.RENDERBUFFER,d);gl.renderbufferStorageMultisample(gl.RENDERBUFFER,n,gl.DEPTH_COMPONENT24,w,h);
 gl.bindFramebuffer(gl.FRAMEBUFFER,f);gl.framebufferRenderbuffer(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.RENDERBUFFER,c);gl.framebufferRenderbuffer(gl.FRAMEBUFFER,gl.DEPTH_ATTACHMENT,gl.RENDERBUFFER,d);return {f,c,d};}
function makeTargets(w,h,n){
 if(targets&&targets.w===w&&targets.h===h&&targets.n===n)return targets;
 if(targets){targets.all.forEach(x=>x[0](x[1]));}
 const all=[],tx=(a,b,fmt,fl)=>{const t=texture(a,b,fmt,fl);all.push([o=>gl.deleteTexture(o),t]);return t;},fb=t=>{const f=fbo(t);all.push([o=>gl.deleteFramebuffer(o),f]);return f;};
 const fmt=hdr?gl.RGBA16F:gl.RGBA8,ms=msaa(w,h,fmt,Math.min(n,gl.getParameter(gl.MAX_SAMPLES)));all.push([o=>{gl.deleteFramebuffer(o.f);gl.deleteRenderbuffer(o.c);gl.deleteRenderbuffer(o.d);},ms]);
 const color=tx(w,h,fmt,gl.LINEAR),colorF=fb(color);
 const nd=tx(w,h,hdr?gl.RGBA16F:gl.RGBA8,gl.NEAREST),ndF=fb(nd),ndD=gl.createRenderbuffer();gl.bindRenderbuffer(gl.RENDERBUFFER,ndD);gl.renderbufferStorage(gl.RENDERBUFFER,gl.DEPTH_COMPONENT24,w,h);gl.framebufferRenderbuffer(gl.FRAMEBUFFER,gl.DEPTH_ATTACHMENT,gl.RENDERBUFFER,ndD);all.push([o=>gl.deleteRenderbuffer(o),ndD]);
 const bloom=[];for(let i=1;i<=4;i++){const bw=Math.max(1,w>>i),bh=Math.max(1,h>>i),t=tx(bw,bh,fmt,gl.LINEAR);bloom.push({t,f:fb(t),w:bw,h:bh});}
 return targets={w,h,n,ms,color,colorF,nd,ndF,bloom,all,out:null};
}

/* ------------------------------------------------ scenes */
async function load(name){
 if(scenes[name])return scenes[name];
 const s=window.SCENES[name],bytes=Uint8Array.from(atob(s.data),c=>c.charCodeAt(0));
 const buf=await new Response(new Blob([bytes]).stream().pipeThrough(new DecompressionStream('gzip'))).arrayBuffer();
 const vao=gl.createVertexArray(),vbo=gl.createBuffer();gl.bindVertexArray(vao);gl.bindBuffer(gl.ARRAY_BUFFER,vbo);gl.bufferData(gl.ARRAY_BUFFER,buf,gl.STATIC_DRAW);
 const f=(i,n,type,nz,off)=>{gl.enableVertexAttribArray(i);gl.vertexAttribPointer(i,n,type,nz,40,off);};
 f(0,3,gl.FLOAT,false,0);f(1,3,gl.BYTE,true,12);f(2,3,gl.BYTE,true,16);f(3,3,gl.FLOAT,false,20);gl.enableVertexAttribArray(4);gl.vertexAttribIPointer(4,4,gl.UNSIGNED_BYTE,40,32);f(5,4,gl.UNSIGNED_BYTE,true,36);
 gl.bindVertexArray(null);
 const head=s.head,draws=head.draws.map(d=>{const m=d.m,a=[m[0],m[1],m[2]],b=[m[4],m[5],m[6]],c=[m[8],m[9],m[10]],cr=(u,v)=>[u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0]];
  const bc=cr(b,c),det=a[0]*bc[0]+a[1]*bc[1]+a[2]*bc[2],k=1/det,nm=[...bc,...cr(c,a),...cr(a,b)].map(x=>x*k);
  return {...d,range:head.meshes[d.mesh],model:new Float32Array(m),normal:new Float32Array(nm),flip:det<0,scale:Math.cbrt(Math.abs(det))};});
 return scenes[name]={head,draws,vao,bytes:buf.byteLength,mats:{}};
}
function matsFor(s,id){
 if(s.mats[id])return s.mats[id];
 const v=V[id],rows=s.head.mats,n=rows.length,d=new Float32Array(n*3*4);
 rows.forEach((m,i)=>{let base=m.base,emit=m.emit;const o=v.pal&&v.pal[m.name];if(typeof o==='string')base=lin(o);
  const glass=m.name==='ore_lava'?3:/window_glass|^glass/.test(m.name)?1:/rock|sand_|ocean|land|ice|moon|mars|wreck|basalt/.test(m.name)?2:0;
  d.set([...base,m.metal],i*4);d.set([...emit,m.rough],(n+i)*4);d.set([m.slot,glass,0,0],(2*n+i)*4);});
 const t=texture(n,3,gl.RGBA32F,gl.NEAREST);gl.texSubImage2D(gl.TEXTURE_2D,0,0,0,n,3,gl.RGBA,gl.FLOAT,d);return s.mats[id]=t;
}
function paintFor(v,p,which){
 if(!p)return [0,0,0];
 for(const [id,pair] of Object.entries(TODAY_PAINT)){const t=lin(pair[0]),a=lin(pair[1]);
  for(const [k,x] of [[0,t],[1,a]])if(Math.hypot(p[0]-x[0],p[1]-x[1],p[2]-x[2])<.002)return v.paints?lin(v.paints[id][k]):p;}
 return p;
}

/* ------------------------------------------------ camera */
function camera(c,aspect,zoom){
 const t=c.target,tilt=c.tilt*Math.PI/180,dist=c.dist*(zoom||1),eye=[t[0],t[1]+Math.cos(tilt)*dist,t[2]+Math.sin(tilt)*dist];
 const fov=c.fov*Math.PI/180,f=1/Math.tan(fov/2),near=1,far=600;
 const z=norm([eye[0]-t[0],eye[1]-t[1],eye[2]-t[2]]),x=[1,0,0],y=[z[1]*x[2]-z[2]*x[1],z[2]*x[0]-z[0]*x[2],z[0]*x[1]-z[1]*x[0]];
 const dot=(a,b)=>a[0]*b[0]+a[1]*b[1]+a[2]*b[2];
 const view=[x[0],y[0],z[0],0,x[1],y[1],z[1],0,x[2],y[2],z[2],0,-dot(x,eye),-dot(y,eye),-dot(z,eye),1];
 const sx=aspect>=16/9?f/aspect:f/(16/9),sy=sx*aspect;   /* narrower than 16:9 keeps the width */
 const proj=[sx,0,0,0,0,sy,0,0,0,0,(far+near)/(near-far),-1,0,0,2*far*near/(near-far),0],m=new Float32Array(16);
 for(let i=0;i<4;i++)for(let j=0;j<4;j++){let s=0;for(let k=0;k<4;k++)s+=proj[k*4+j]*view[i*4+k];m[i*4+j]=s;}
 return {view:m,eye,right:x,up:y,px:2*dist*Math.tan(fov/2)/1};
}

/* ------------------------------------------------ effects: flames, beams, glows, stars */
let fxVao,fxBuf;
function effects(s,v,cam,time){
 const data=[],fx=s.head.fx,add=(p,uv,col,k)=>data.push(...p,...uv,...col,k);
 const toEye=p=>norm([cam.eye[0]-p[0],cam.eye[1]-p[1],cam.eye[2]-p[2]]);
 const cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
 const ribbon=(a,b,w,col,k,t0,t1)=>{const d=[b[0]-a[0],b[1]-a[1],b[2]-a[2]],side=norm(cross(d,toEye(a))).map(x=>x*w);
  const q=(p,t,sg)=>add([p[0]+side[0]*sg,p[1]+side[1]*sg,p[2]+side[2]*sg],[t,sg],col,k);
  q(a,t0,-1);q(b,t1,-1);q(b,t1,1);q(a,t0,-1);q(b,t1,1);q(a,t0,1);};
 const dot=(p,r,col,k)=>{const q=(u,w)=>add([0,1,2].map(i=>p[i]+cam.right[i]*u*r+cam.up[i]*w*r),[u,w],col,k);q(-1,-1);q(1,-1);q(1,1);q(-1,-1);q(1,1);q(-1,1);};
 const hard=v.mode===2,today=v.mode===0,groups={};
 const push=(key)=>{groups[key]={start:data.length/9};return groups[key];},done=g=>g.count=data.length/9-g.start;
 let g=push('stars');let seed=7;const rnd=()=>(seed=(seed*16807)%2147483647)/2147483647;
 const t=s.head.cam.target,dark=v.sky.stars||0;
 for(let i=0;i<520*dark;i++){const p=[t[0]+(rnd()-.5)*150,-28-rnd()*14,t[2]+(rnd()-.5)*100],b=rnd()**4*.9+.05,warm=rnd()<.02;dot(p,.07+.1*b,warm?[b,b*.8,b*.55]:[b*.7,b*.8,b],3);}
 done(g);
 for(const f of fx.flames||[]){const c=v.fx[f.c],core=lin(c[1]),col=lin(c[0]),len=today?.8:1;g=push('f'+data.length);g.core=core;
  const d=[f.b[0]-f.a[0],f.b[1]-f.a[1],f.b[2]-f.a[2]];ribbon(f.a,[f.a[0]+d[0]*len,f.a[1]+d[1]*len,f.a[2]+d[2]*len],f.w*(today?.85:1.25),col,0,0,1);done(g);
  if(!today&&!hard){g=push('h'+data.length);g.core=core;dot(f.a,f.w*2.4,col.map(x=>x*.55),2);done(g);}}
 for(const b of fx.beams||[]){const c=v.fx[b.c];g=push('b'+data.length);g.core=lin(c[1]);ribbon(b.a,b.b,b.w*(today?1.4:hard?2:2.6),lin(c[0]),1,0,1);done(g);}
 if(fx.hit){const c=v.fx.mine;g=push('hit');g.core=lin(c[1]);const h=fx.hit;
  if(hard){for(let i=0;i<9;i++){const a=i*.7+.3,r0=.35+(i%3)*.2,r1=1.3+(i%4)*.35;ribbon([h[0]+Math.cos(a)*r0,h[1]+.2,h[2]+Math.sin(a)*r0],[h[0]+Math.cos(a)*r1,h[1]+.2,h[2]+Math.sin(a)*r1],.11,lin('#fff0c0'),1,0,1);}dot(h,.8,lin(c[0]),2);}
  else{dot(h,1.7,lin(c[0]),2);dot(h,.5,[1,1,1],2);if(!today)for(let i=0;i<16;i++){const a=i*2.4,r0=.3+(i%3)*.25,r1=1+(i%5)*.4;ribbon([h[0]+Math.cos(a)*r0,h[1]+.3,h[2]+Math.sin(a)*r0],[h[0]+Math.cos(a)*r1,h[1]+.3,h[2]+Math.sin(a)*r1],.07,lin('#ffb850'),1,0,1);}}
  done(g);}
 return {data:new Float32Array(data),groups:Object.values(groups)};
}

/* ------------------------------------------------ one frame */
function skyTexture(id,aspect){
 const key=id+'|'+aspect.toFixed(2);if(skyCache[key])return skyCache[key];
 const v=V[id].sky,w=1600,h=Math.round(w/aspect),t=texture(w,h,hdr?gl.RGBA16F:gl.RGBA8,gl.LINEAR),f=fbo(t),p=progs.sky;
 gl.viewport(0,0,w,h);gl.disable(gl.DEPTH_TEST);gl.useProgram(p.p);
 gl.uniform3fv(p.u.uBase,lin(v.base));const col=new Float32Array(12),blob=new Float32Array(16);
 v.clouds.forEach((c,i)=>{col.set(lin(c[0]),i*3);blob.set([c[1],c[2],c[3],c[4]],i*4);});
 gl.uniform3fv(p.u.uCol,col);gl.uniform4fv(p.u.uBlob,blob);gl.uniform1i(p.u.uCount,v.clouds.length);gl.uniform1i(p.u.uSteps,v.steps||0);gl.uniform1f(p.u.uDust,v.dust||0);gl.uniform1f(p.u.uAspect,aspect);
 gl.uniform3fv(p.u.uDot,v.dots?lin(v.dots):[-1,-1,-1]);gl.bindVertexArray(empty);gl.drawArrays(gl.TRIANGLES,0,3);gl.deleteFramebuffer(f);return skyCache[key]=t;
}
function drawMeshes(s,v,p,hull){
 for(const d of s.draws){
  if(hull&&(d.group>=4))continue;
  gl.uniformMatrix4fv(p.u.uModel,false,d.model);gl.uniformMatrix3fv(p.u.uNormal,false,d.normal);if(p.u.uScale)gl.uniform1f(p.u.uScale,d.scale);
  if(p.u.uGroup){gl.uniform1i(p.u.uGroup,d.group);gl.uniform3fv(p.u.uP1,paintFor(v,d.p1));gl.uniform3fv(p.u.uP2,paintFor(v,d.p2));gl.uniform3fv(p.u.uVein,d.vein||[1,1,1]);}
  gl.frontFace(d.flip?gl.CW:gl.CCW);gl.drawArrays(gl.TRIANGLES,d.range[0],d.range[1]);
 }
 gl.frontFace(gl.CCW);
}
/* opt: {scene, look, width, height, samples, screenLines, zoom, time, toScreen} */
function frame(opt){
 const s=scenes[opt.scene],v=V[opt.look],w=opt.width,h=opt.height,T=makeTargets(w,h,opt.samples||samples),cam=camera(s.head.cam,w/h,opt.zoom),time=opt.time||0;
 const sky=skyTexture(opt.look,w/h),screen=v.mode===2&&opt.screenLines,scale=h/900;
 const common=(p)=>{gl.useProgram(p.p);gl.uniformMatrix4fv(p.u.uView,false,cam.view);if(p.u.uCam)gl.uniform3fv(p.u.uCam,cam.eye);if(p.u.uRes)gl.uniform2f(p.u.uRes,w,h);if(p.u.uHull)gl.uniform1f(p.u.uHull,0);};
 gl.bindVertexArray(s.vao);
 if(screen){const p=progs.pre;gl.bindFramebuffer(gl.FRAMEBUFFER,T.ndF);gl.viewport(0,0,w,h);gl.clearColor(0,0,0,0);gl.clear(gl.COLOR_BUFFER_BIT|gl.DEPTH_BUFFER_BIT);gl.enable(gl.DEPTH_TEST);gl.disable(gl.BLEND);common(p);drawMeshes(s,v,p,false);}
 gl.bindFramebuffer(gl.FRAMEBUFFER,T.ms.f);gl.viewport(0,0,w,h);gl.clearColor(0,0,0,1);gl.clear(gl.COLOR_BUFFER_BIT|gl.DEPTH_BUFFER_BIT);
 gl.disable(gl.DEPTH_TEST);gl.disable(gl.BLEND);gl.useProgram(progs.blit.p);gl.activeTexture(gl.TEXTURE0);gl.bindTexture(gl.TEXTURE_2D,sky);gl.uniform1i(progs.blit.u.uTex,0);gl.bindVertexArray(empty);gl.drawArrays(gl.TRIANGLES,0,3);
 /* stars behind everything */
 const fx=effects(s,v,cam,time);gl.bindVertexArray(fxVao);gl.bindBuffer(gl.ARRAY_BUFFER,fxBuf);gl.bufferData(gl.ARRAY_BUFFER,fx.data,gl.STREAM_DRAW);
 const pf=progs.fx;gl.useProgram(pf.p);gl.uniformMatrix4fv(pf.u.uView,false,cam.view);gl.uniform1f(pf.u.uHard,v.mode===2?1:0);gl.uniform1f(pf.u.uToday,v.mode===0?1:0);gl.uniform1f(pf.u.uTime,time);
 gl.enable(gl.BLEND);gl.blendFunc(gl.ONE,gl.ONE_MINUS_SRC_ALPHA);
 const stars=fx.groups[0];if(stars.count)gl.drawArrays(gl.TRIANGLES,stars.start,stars.count);
 /* solids */
 gl.disable(gl.BLEND);gl.enable(gl.DEPTH_TEST);gl.bindVertexArray(s.vao);
 const p=progs.main;common(p);gl.activeTexture(gl.TEXTURE0);gl.bindTexture(gl.TEXTURE_2D,matsFor(s,opt.look));gl.uniform1i(p.u.uMats,0);gl.uniform1i(p.u.uMode,v.mode);
 const set=(n,x)=>{if(p.u[n]===undefined)return;if(Array.isArray(x))gl.uniform3fv(p.u[n],x);else gl.uniform1f(p.u[n],x);};
 gl.uniform3fv(p.u.uSun,norm(v.mode===0?[.329,.819,.47]:v.sun));
 set('uSunCol',v.mode===0?SUN:lin(v.sunCol||'#ffffff'));set('uAmb0',AMB[0]);set('uAmb1',AMB[1]);set('uAmb2',AMB[2]);
 set('uShadow',lin(v.shadow||'#000000'));set('uMid',lin(v.mid||'#000000'));set('uDeep',lin(v.deep||'#000000'));set('uRim',lin(v.rim||'#8fd0ff'));set('uRimDir',v.rimDir||[1,0,0]);set('uEdge',lin(v.edge||'#ffffff'));
 set('uLine',lin(v.line||'#000000'));set('uShadowMul',lin(v.shadowMul||'#808080'));set('uFog',lin(v.fog||'#000000'));set('uFogK',v.fog?1:0);
 for(const [u,k] of [['uSunK','sunK'],['uRimK','rimK'],['uEdgeK','edgeK'],['uEdgeW','edgeW'],['uFold','fold'],['uBrush','brush'],['uHue','hue'],['uWear','wear'],['uGrime','grime'],['uGrad','grad'],['uGloss','gloss'],['uThr','thr'],['uShadowK','shadowK'],['uLight','light'],['uHatch','hatch'],['uDots','dots']])set(u,v[k]||0);
 set('uLineW',(v.lineW||0)*scale);set('uBaked',screen?0:1);set('uPx',cam.px/h);
 const lamps=s.head.lamps.slice(0,48),lp=new Float32Array(144),lc=new Float32Array(144),lr=new Float32Array(48),KIND={warm:['#ffcf9a',12],cool:['#cfe6ff',12],lab:['#e8f6ff',10],red:['#ff6a52',10],teal:['#62e3d2',10],lamp:['#ffcf86',3.5]};
 lamps.forEach((l,i)=>{const k=KIND[l.kind]||KIND.warm,r=k[1]/7.27;lp.set(l.pos,i*3);lc.set(lin(k[0]).map(c=>c*.0796*r*r),i*3);lr[i]=r;});
 gl.uniform1i(p.u.uLamps,lamps.length);if(lamps.length){gl.uniform3fv(p.u.uLampPos,lp);gl.uniform3fv(p.u.uLampCol,lc);gl.uniform1fv(p.u.uLampR,lr);}
 drawMeshes(s,v,p,false);
 if(v.mode===2&&!screen&&v.hull>0){              /* the silhouette: each model once more, pushed out, back faces only */
  gl.uniform1f(p.u.uHull,v.hull*scale*.75);gl.enable(gl.CULL_FACE);gl.cullFace(gl.FRONT);drawMeshes(s,v,p,true);gl.disable(gl.CULL_FACE);gl.uniform1f(p.u.uHull,0);}
 /* light effects */
 gl.bindVertexArray(fxVao);gl.useProgram(pf.p);gl.enable(gl.BLEND);gl.depthMask(false);
 for(const g of fx.groups.slice(1)){gl.uniform3fv(pf.u.uCore,g.core||[1,1,1]);gl.drawArrays(gl.TRIANGLES,g.start,g.count);}
 gl.depthMask(true);gl.disable(gl.BLEND);gl.disable(gl.DEPTH_TEST);
 gl.bindFramebuffer(gl.READ_FRAMEBUFFER,T.ms.f);gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER,T.colorF);gl.blitFramebuffer(0,0,w,h,0,0,w,h,gl.COLOR_BUFFER_BIT,gl.NEAREST);
 gl.bindVertexArray(empty);
 const bloom=v.bloom||0;
 if(bloom>0){const pd=progs.down;gl.useProgram(pd.p);gl.uniform1i(pd.u.uTex,0);let src=T.color,sw=w,sh=h;
  T.bloom.forEach((b,i)=>{gl.bindFramebuffer(gl.FRAMEBUFFER,b.f);gl.viewport(0,0,b.w,b.h);gl.bindTexture(gl.TEXTURE_2D,src);gl.uniform2f(pd.u.uStep,1/sw,1/sh);gl.uniform1f(pd.u.uThr,i?0:(v.mode===0?1:.98));gl.drawArrays(gl.TRIANGLES,0,3);src=b.t;sw=b.w;sh=b.h;});}
 const pc=progs.comp;gl.bindFramebuffer(gl.FRAMEBUFFER,opt.toScreen?null:T.out);gl.viewport(0,0,w,h);gl.useProgram(pc.p);
 [T.color,...T.bloom.map(b=>b.t),T.nd].forEach((t,i)=>{gl.activeTexture(gl.TEXTURE0+i);gl.bindTexture(gl.TEXTURE_2D,t);gl.uniform1i(pc.u[['uTex','uB1','uB2','uB3','uB4','uNd'][i]],i);});
 gl.uniform1i(pc.u.uMode,v.mode);gl.uniform1i(pc.u.uLines,screen?1:0);gl.uniform1f(pc.u.uBloom,bloom);gl.uniform1f(pc.u.uExpo,v.expo||1);gl.uniform1f(pc.u.uSat,v.sat||1);gl.uniform1f(pc.u.uVig,v.vig||0);gl.uniform1f(pc.u.uGrain,v.grain||0);
 gl.uniform1f(pc.u.uLineW,(v.lineW||1.6)*scale*1.3);gl.uniform2f(pc.u.uRes,w,h);gl.uniform3fv(pc.u.uLine,lin(v.line||'#000000'));gl.drawArrays(gl.TRIANGLES,0,3);gl.activeTexture(gl.TEXTURE0);
}

function init(c){
 canvas=c;gl=c.getContext('webgl2',{antialias:false,alpha:false,preserveDrawingBuffer:true,powerPreference:'high-performance'});
 if(!gl)throw new Error('This browser has no WebGL 2');
 hdr=!!(gl.getExtension('EXT_color_buffer_float')||gl.getExtension('EXT_color_buffer_half_float'));
 progs={main:program(VS,FS),pre:program(VS,PREFS),sky:program(QUAD,SKY),blit:program(QUAD,BLIT),fx:program(FXVS,FXFS),down:program(QUAD,DOWN),comp:program(QUAD,COMP)};
 empty=gl.createVertexArray();fxVao=gl.createVertexArray();fxBuf=gl.createBuffer();gl.bindVertexArray(fxVao);gl.bindBuffer(gl.ARRAY_BUFFER,fxBuf);
 for(const [i,n,off] of [[0,3,0],[1,2,12],[2,4,20]]){gl.enableVertexAttribArray(i);gl.vertexAttribPointer(i,n,gl.FLOAT,false,36,off);}
 gl.bindVertexArray(null);targets=null;skyCache={};scenes={};
}
/* milliseconds a frame takes on this device, screen refresh taken out: draw many, then wait for the last pixel */
async function bench(scene,look,screenLines,width,height,onStep){
 await load(scene);const px=new Uint8Array(4),opt={scene,look,width,height,samples:2,screenLines,toScreen:true};
 const sync=()=>gl.readPixels(0,0,1,1,gl.RGBA,gl.UNSIGNED_BYTE,px);
 for(let i=0;i<4;i++)frame(opt);sync();
 const times=[];
 for(let r=0;r<3;r++){await new Promise(res=>setTimeout(res,30));const n=12,t0=performance.now();for(let i=0;i<n;i++)frame({...opt,time:i/60});sync();times.push((performance.now()-t0)/n);if(onStep)onStep(r);}
 return times.sort((a,b)=>a-b)[1];
}
return {V,ORDER,init,load,frame,bench,get gl(){return gl;},get scenes(){return scenes;}};
})();
