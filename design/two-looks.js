/* Draws the game's own models (scene_<name>.js, from art/styles/pack.py) two ways: as the game does today (a port of
   GD/Model and data/light.json) and painted, lit by the star system's own star. WebGL 2, no libraries. */
'use strict';
window.Looks=(()=>{
const lin=h=>[1,3,5].map(i=>{const c=parseInt(h.slice(i,i+2),16)/255;return c<=.04045?c/12.92:Math.pow((c+.055)/1.055,2.4);});
const raw=h=>[1,3,5].map(i=>parseInt(h.slice(i,i+2),16)/255);
const linear=c=>c.map(v=>v<=.04045?v/12.92:Math.pow((v+.055)/1.055,2.4));
const hex=c=>'#'+c.map(v=>Math.round(Math.max(0,Math.min(1,v))*255).toString(16).padStart(2,'0')).join('');
const lum=c=>c[0]*.2126+c[1]*.7152+c[2]*.0722;
const mix=(a,b,t)=>a+(b-a)*t;
const norm=v=>{const l=Math.hypot(...v)||1;return v.map(x=>x/l);};

/* ------------------------------------------------ today's light, from data/light.json */
const SUN=lin('#ffe2b0').map(c=>c*3.4*.2),FILL=3.4*.8;
const AMB=(()=>{const S=raw('#cfd9f0').map(c=>c*FILL),E=raw('#6c7384').map(c=>c*FILL),G=raw('#1c2028').map(c=>c*FILL),f=[[0,0,0],[0,0,0],[0,0,0]];
 for(let l=0;l<3;l++)for(let c=0;c<3;c++){let s=0;const n=400,h=2/n;for(let i=0;i<n;i++){const u=-1+(i+.5)*h,P=l===0?1:l===1?u:(3*u*u-1)/2,L=u>=0?E[c]+(S[c]-E[c])*u:E[c]+(G[c]-E[c])*-u;s+=L*P*h;}f[l][c]=(2*l+1)/2*s;}
 return [f[0].map((v,c)=>v-f[2][c]/8),f[1].map(v=>v*2/3),f[2].map(v=>v*3/8)];})();

/* ------------------------------------------------ the looks */
const LAMPS={warm:['#ffcf9a',12],cool:['#cfe6ff',12],lab:['#e8f6ff',10],red:['#ff6a52',10],teal:['#62e3d2',10],lamp:['#ffcf86',3.5]};
/* the first painted round's "Company colours": the game's own colours, its light colours, the sky */
const PAINTED={mode:1,sun:[-.5,.72,-.48],sunCol:'#fff0d4',sunK:1.9,shadow:'#2c2a5c',mid:'#66688c',deep:'#241640',rim:'#46c8ff',rimK:.65,rimDir:[.75,.25,.6],edge:'#fff0d0',spec:'#ffd194',
 edgeK:.7,edgeW:.07,brush:.28,hue:.1,wear:.45,calm:0,grad:.22,gloss:.18,sat:1.06,bloom:.75,vig:.3,
 sky:{base:'#070a14',clouds:[['#1d3b66',.78,.18,.6,.85],['#3c2250',.14,.85,.55,.6]],dust:.6,stars:1},
 fx:{engine:['#2a8cff','#e8fbff'],enemy:['#ff5a2a','#ffe2b0'],mine:['#4dffb0','#ffffff'],bolt:['#ff3d4f','#ffd0d0']}};
const LIGHTS=['sunCol','shadow','mid','deep','rim','edge','spec'];
const lampsOf=grey=>Object.fromEntries(Object.entries(LAMPS).map(([k,[c,r]])=>[k,[lin(desat(c,grey)),r]]));
const desat=(h,k)=>{const c=raw(h),l=lum(c);return hex(c.map(v=>mix(v,l,k)));};
/* what one star does to a white light: its colour at full value, faded to white by 1-s, the brightness kept */
const tint=(h,s)=>{const c=raw(h),top=Math.max(...c)||1,t=linear(c.map(v=>mix(1,v/top,s))),l=Math.pow(lum(t),.85);return t.map(v=>v/l);};
const opposite=h=>{const c=raw(h),s=Math.max(...c)+Math.min(...c);return hex(c.map(v=>s-v));};
const times=(a,b)=>a.map((v,i)=>v*b[i]);
const V={
 today:{mode:0,bloom:.5,fx:{engine:['#6fd4f4','#e8fbff'],enemy:['#6fd4f4','#e8fbff'],mine:['#ff5a4a','#ffffff'],bolt:['#ff5a4a','#ffffff']},sky:{base:'#07080b',clouds:[],dust:0,stars:.7},lamps:lampsOf(0)},
 before:{...PAINTED,...Object.fromEntries(LIGHTS.map(k=>[k,lin(PAINTED[k])])),atmo:lin(PAINTED.rim),lamps:lampsOf(0)},
};
/* variant: c1 to c5, star: the system's colour, strength 0..1: how much of it, detail 0..1: from calm to the first round.
   Every light of the first round is first made half as coloured (c5: a fifth), then tinted. */
function combo(variant,star,strength,detail){
 const id=[variant,star,strength.toFixed(2),detail.toFixed(2)].join('|');if(V[id])return id;
 const grey=variant==='c5'?.8:.5,base=Object.fromEntries(LIGHTS.map(k=>[k,lin(desat(PAINTED[k],grey))])),v={...PAINTED,...base,atmo:lin(desat(PAINTED.rim,.25)),lamps:lampsOf(.5)};
 const rimIn=(h,s)=>tint(h,Math.min(1,s)).map(x=>x*Math.max(.3,lum(base.rim)));
 const key=s=>{const t=tint(star,s);v.sunCol=times(base.sunCol,t);v.spec=times(base.spec,t);v.edge=times(base.edge,t);};
 const shade=(h,s)=>{const t=tint(h,s);for(const k of ['shadow','mid','deep'])v[k]=times(base[k],t);};
 if(variant==='c1')key(strength);
 if(variant==='c2'){v.rim=rimIn(star,strength*1.8);v.rimK=1.1;}
 if(variant==='c3'){key(strength);shade(opposite(star),strength*.7);v.rim=rimIn(opposite(star),strength*1.2);}
 if(variant==='c4'){key(strength);shade(star,strength*.8);v.rim=rimIn(star,strength*1.4);
  /* each cloud takes the star's hue at its own lightness: mixing the two colours would give grey */
  const t=raw(star),k=Math.min(1,strength*1.7),cloud=c=>{const l=lum(raw(c));return hex(t.map(x=>mix(l,Math.min(1,x*l/Math.max(.05,lum(t))),k)));};
  v.sky={...PAINTED.sky,base:cloud(PAINTED.sky.base),clouds:PAINTED.sky.clouds.map(c=>[cloud(c[0]),...c.slice(1)])};}
 if(variant==='c5'){key(strength*.45);v.rim=rimIn(star,strength*.6);}
 /* calm: no thin bright edges or chips, and materials closer to each other in lightness */
 const d=Math.max(0,Math.min(1,detail));
 Object.assign(v,{edgeK:.7*Math.pow(d,1.3),wear:.45*Math.pow(d,1.6),brush:mix(.22,.28,d),hue:mix(.07,.1,d),calm:.55*(1-d),
  bloom:mix(.45,.75,d),edgeW:mix(.1,.07,d),sunK:mix(1.95,2.05,d),gloss:mix(.06,.18,d)});
 V[id]=v;return id;
}

/* ------------------------------------------------ shaders */
const BRUSH_TILE=8,BRUSH_SIZE=256;
const HEAD='#version 300 es\nprecision highp float;precision highp int;precision highp sampler2D;\n';
const NOISE=`
float h13(vec3 p){p=fract(p*.3183099+vec3(.71,.113,.419));p+=dot(p,p.yzx+19.19);return fract((p.x+p.y)*p.z);}
float n3(vec3 x){vec3 i=floor(x),f=fract(x);f=f*f*(3.-2.*f);
 return mix(mix(mix(h13(i),h13(i+vec3(1,0,0)),f.x),mix(h13(i+vec3(0,1,0)),h13(i+vec3(1,1,0)),f.x),f.y),mix(mix(h13(i+vec3(0,0,1)),h13(i+vec3(1,0,1)),f.x),mix(h13(i+vec3(0,1,1)),h13(i+1.),f.x),f.y),f.z);}`;
const VS=HEAD+`
layout(location=0)in vec3 aPos;layout(location=1)in vec3 aNrm;layout(location=2)in uvec4 aMat;layout(location=3)in vec4 aColour;
uniform mat4 uModel,uView;uniform mat3 uNormal;uniform float uScale;
out vec3 vW,vN,vE,vP,vF;out float vAo;flat out int vM;
/* vP, vF: the corner and its normal in the model's own space, so that the brush moves with a ship */
void main(){vec4 w=uModel*vec4(aPos,1.);vW=w.xyz;vN=uNormal*aNrm;vP=aPos*uScale;vF=aNrm;vM=int(aMat.x);vAo=aColour.r;vE=aColour.gba;gl_Position=uView*w;}`;
const FS=HEAD+NOISE+`
in vec3 vW,vN,vE,vP,vF;in float vAo;flat in int vM;out vec4 o;
uniform sampler2D uMats,uBrushes;uniform bool uLive;uniform vec3 uP1,uP2,uVein,uCam;uniform int uMode,uGroup;uniform float uPx;
uniform vec3 uSun,uSunCol,uAmb0,uAmb1,uAmb2,uShadow,uMid,uDeep,uRim,uRimDir,uEdge,uSpec,uAtmo;
uniform float uSunK,uRimK,uEdgeK,uEdgeW,uBrush,uHue,uWear,uCalm,uGrad,uGloss;
uniform int uLamps;uniform vec3 uLampPos[48],uLampCol[48];uniform float uLampR[48];
/* the brush: x broad patches, y strokes, z warm and cool drift, w fine grain (chips, rocks). One read of a small picture
   made once, or worked out per pixel to compare */
vec4 brush(){
 if(uLive){vec3 q=vP;return vec4(n3(q*1.15)*.65+n3(q*3.1)*.35,n3(vec3(q.x*1.6+q.z*.6,q.y*4.,q.z*7.5-q.x*2.)),n3(q*.42+7.),n3(q*5.5)*.7+n3(q*13.)*.3);}
 vec3 f=abs(vF);vec2 p=f.y>.5?vP.xz:f.x>f.z?vP.zy:vP.xy;return texture(uBrushes,mat2(.966,.259,-.259,.966)*p/${BRUSH_TILE}.);}
void main(){
 int mi=vM;vec4 a=texelFetch(uMats,ivec2(mi,0),0),b=texelFetch(uMats,ivec2(mi,1),0),c=texelFetch(uMats,ivec2(mi,2),0);
 vec3 base=a.rgb,emit=b.rgb;float metal=a.a,rough=b.a;int slot=int(c.r+.5),cls=int(c.g+.5);
 if(slot==1)base=uP1;else if(slot==2)base=mix(uP1,vec3(.0144,.0176,.0273),.3);else if(slot==3)base=uP2;else if(slot==4)base=mix(uP2,vec3(.0144,.0176,.0273),.3);
 else if(slot>=5){float k=slot==7?.55:1.;base=uVein*k;emit=uVein*(slot==6?3.5:slot==5?2.5:1.2);}
 vec3 n=normalize(vN),V=normalize(uCam-vW);if(!gl_FrontFacing)n=-n;
 if(cls==3){float ridge=1.-abs(n3(vP*1.25)*2.-1.);float lava=smoothstep(.72,.9,ridge);base=mix(mix(vec3(.022,.018,.02),uVein*.3,uCalm),uVein,lava);emit=uVein*lava*1.5;}
 bool glow=dot(emit,vec3(1))>0.;
 vec3 col;
 if(uMode==0){                                   /* the game today: GD/Model */
  vec3 alb=base*pow(clamp(vAo,0.,1.),3.);float r=max(rough*rough,.002),r2=r*r;
  vec3 diff=alb*.96*(1.-metal),f0=mix(vec3(.04),alb,metal);
  vec3 H=normalize(uSun+V);float nh=clamp(dot(n,H),0.,1.),lh=clamp(dot(uSun,H),0.,1.),dd=nh*nh*(r2-1.)+1.00001;
  float spec=r2/(dd*dd*max(.1,lh*lh)*(rough*rough*4.+2.));
  col=(diff+f0*spec)*uSunCol*clamp(dot(n,uSun),0.,1.);
  col+=max(uAmb0+uAmb1*n.y+uAmb2*n.y*n.y,0.)*diff;
  if(metal>.5){vec3 R=reflect(-V,n);float y=R.y,pr=rough,bl=rough*.35;
   vec3 env=mix(vec3(.051,.059,.102),vec3(.349,.502,.902),clamp(y,0.,1.))+vec3(1.,.941,.816)*exp(-pow((y-.15)/(.12+bl),2.))*(.12/(.12+bl))+exp(-pow((y-.9)/(.06+bl),2.))*(.06/(.06+bl))*clamp(.5+R.x,0.,1.);
   float fres=pow(1.-clamp(dot(n,V),0.,1.),4.);col+=env*2.9*(1./(r2+1.))*mix(f0,vec3(clamp(1.-pr+metal,0.,1.)),fres);}
  for(int i=0;i<uLamps;i++){vec3 L=uLampPos[i]-vW;float d2=dot(L,L),R2=uLampR[i]*uLampR[i];if(d2>R2)continue;float q=d2/R2,att=clamp(1.-q*q,0.,1.);vec3 l=L*inversesqrt(d2);col+=diff*uLampCol[i]*att*att/max(d2,.3)*clamp(dot(n,l),0.,1.);}
  col+=emit;
 }else{                                           /* painted */
  vec4 br=brush();float wob=br.x,stroke=cls==2?br.w:br.y,drift=br.z;
  /* distance to the nearest sharp edge, from the marks in the model's spare colour channels */
  vec3 away=vE/max(sqrt(dFdx(vE)*dFdx(vE)+dFdy(vE)*dFdy(vE)),vec3(1e-5));float dOut=min(away.x,min(away.y,away.z))*uPx;
  if(uCalm>0.&&uGroup!=5&&slot<5){float L=max(dot(base,vec3(.2126,.7152,.0722)),1e-4),s=mix(sqrt(L),.4,uCalm);base*=min(s*s/L,6.);}
  vec3 alb=base*(1.+(wob-.5)*uBrush*1.5+(stroke-.5)*uBrush);
  alb*=mix(vec3(1.-uHue*.7,1.,1.+uHue),vec3(1.+uHue,1.,1.-uHue),smoothstep(.3,.7,drift));
  alb*=1.+uGrad*(clamp(vW.y*.45,-.6,1.)-.35);
  float px1=max(uEdgeW,uPx*1.1);
  float hi=(1.-smoothstep(px1*.35,px1,dOut))*(cls==1?0.:cls==2?.4:1.);
  if(uWear>0.&&cls==0){float chip=smoothstep(.56,.68,br.w)*(1.-smoothstep(0.,px1*3.,dOut));alb=mix(alb,vec3(.62,.54,.42),chip*uWear*.85);}
  alb=mix(alb,alb*1.6+uEdge*.11,hi*uEdgeK);
  float half_=pow(dot(n,uSun)*.5+.5,1.7);
  vec3 light=mix(uShadow,uMid,smoothstep(0.,.34+uCalm*.2,half_));light=mix(light,uSunCol*uSunK,smoothstep(.3-uCalm*.2,.9+uCalm*.1,half_+(wob-.5)*.12));
  float occ=mix(smoothstep(.12,1.,vAo),1.,uCalm*.5);
  col=alb*mix(uDeep,light,occ);
  float fres=1.-clamp(dot(n,V),0.,1.);
  col+=uRim*smoothstep(.2,.9,fres+.2)*clamp(dot(n,normalize(uRimDir)),0.,1.)*uRimK*occ*(cls==2?.25:.7);
  float sp=pow(clamp(dot(n,normalize(uSun+V)),0.,1.),28.);
  col+=uSpec*sp*(metal>.5?.9*(1.-uCalm):uGloss)*occ*(cls==2?0.:1.);
  if(cls==1){float t=clamp(n.z*-.9+n.x*.4+.55+(stroke-.5)*.2,0.,1.);col=mix(vec3(.004,.012,.034),vec3(.11,.5,.66),smoothstep(.25,.9,t))+vec3(.9)*smoothstep(.9,.96,dot(n,normalize(uSun+V)))*(1.-uCalm);}
  for(int i=0;i<uLamps;i++){vec3 L=uLampPos[i]-vW;float d2=dot(L,L),R2=uLampR[i]*uLampR[i];if(d2>R2)continue;float q_=d2/R2,att=clamp(1.-q_*q_,0.,1.);vec3 l=L*inversesqrt(d2);col+=alb*uLampCol[i]*att*att/max(d2,.45)*(.25+.75*clamp(dot(n,l),0.,1.))*.55;}
  if(cls==2&&uGroup==5)col+=uAtmo*pow(fres,2.5)*.7;
  if(glow)col=emit*(slot<5?1.-.45*uCalm:1.)+alb*.3;
 }
 o=vec4(col,1.);}`;
const QUAD=HEAD+`out vec2 uv;void main(){vec2 p=vec2((gl_VertexID<<1)&2,gl_VertexID&2);uv=p;gl_Position=vec4(p*2.-1.,0,1);}`;
const SKY=HEAD+NOISE+`in vec2 uv;out vec4 o;uniform vec3 uBase,uCol[4];uniform vec4 uBlob[4];uniform int uCount;uniform float uDust,uAspect;
float fbm(vec2 p){float s=0.,a=.5;for(int i=0;i<6;i++){s+=a*n3(vec3(p,float(i)*1.7));p=p*2.03+11.3;a*=.55;}return s*.93;}
void main(){vec2 p=vec2(uv.x*uAspect,1.-uv.y)*3.;
 vec2 w=vec2(fbm(p+vec2(3.1,1.7)),fbm(p+vec2(8.3,2.8)))-.5;float f=fbm(p+w*2.6);
 float ridge=1.-abs(fbm(p*1.7+w.yx*3.)*2.-1.);vec3 col=uBase;
 for(int i=0;i<uCount;i++){float d=length(vec2((uv.x-uBlob[i].x)*uAspect,1.-uv.y-uBlob[i].y));float m=exp(-pow(d/uBlob[i].z,2.));
  float g=fbm(p*1.3+float(i)*5.+w);float shape=smoothstep(.34,.82,f*.6+g*.5)*m;
  col+=uCol[i]*(shape*uBlob[i].w+pow(ridge,6.)*m*smoothstep(.35,.7,g)*uBlob[i].w*.45);}
 col=mix(col,uBase,smoothstep(.5,.74,fbm(p*2.1+w*2.))*uDust);
 o=vec4(col,1.);}`;
const BLIT=HEAD+`in vec2 uv;out vec4 o;uniform sampler2D uTex;void main(){o=texture(uTex,uv);}`;
const FXVS=HEAD+`layout(location=0)in vec3 aPos;layout(location=1)in vec2 aUv;layout(location=2)in vec4 aCol;uniform mat4 uView;out vec2 vUv;out vec4 vC;void main(){vUv=aUv;vC=aCol;gl_Position=uView*vec4(aPos,1.);}`;
/* kind in vC.a: 0 flame, 1 beam, 2 round glow, 3 star */
const FXFS=HEAD+NOISE+`in vec2 vUv;in vec4 vC;out vec4 o;uniform float uToday,uTime;uniform vec3 uCore;
void main(){int k=int(vC.a+.5);float t=vUv.x,s=vUv.y;vec3 col=vC.rgb,c=vec3(0);float al=0.;
 if(k==0){float wob=uToday>0.?.5:n3(vec3(t*7.-uTime*9.,s*3.,1.));float half_=(.5+.55*sin(min(1.45,t*1.9+.35)))*pow(max(0.,1.-t),.55)*(.75+.5*wob);float r=abs(s)/max(half_,1e-3);
  if(uToday>0.){float a1=smoothstep(1.,.88,r),a2=smoothstep(.55,.43,r)*step(t,.62);c=mix(col,uCore,a2);al=a1*(t>.7?.45:1.);}
  else{float g=exp(-r*r*1.6)*pow(1.-t,.8),core=exp(-r*r*5.5)*pow(1.-t,1.7);float dia=1.+.5*pow(max(0.,sin(t*21.)),6.)*(1.-t);c=col*g*dia*1.5+uCore*core*1.7;al=1.;}}
 else if(k==1){float wob=1.+.2*sin(t*55.-uTime*20.);c=col*(exp(-pow(s*2.2/wob,2.))*.55+exp(-pow(s*5.5,2.))*1.3)+uCore*exp(-pow(s*13.,2.))*1.4;al=1.;}
 else if(k==2){float r=length(vec2(t,s));c=col*exp(-r*r*4.5)*1.3;al=1.;}
 else{float r=length(vec2(t,s));al=smoothstep(1.,.4,r);c=col;}
 o=vec4(c*al,uToday>0.?al:0.);}`;
const DOWN=HEAD+`in vec2 uv;out vec4 o;uniform sampler2D uTex;uniform vec2 uStep;uniform float uThr;
void main(){vec3 c=vec3(0);for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)c+=texture(uTex,uv+uStep*vec2(x,y)).rgb;c*=.25;
 if(uThr>0.){float l=max(c.r,max(c.g,c.b));float s=clamp(l-uThr+.5,0.,1.);s=s*s*.5;c*=max(s,l-uThr)/max(l,1e-4);}o=vec4(c,1.);}`;
const COMP=HEAD+`in vec2 uv;out vec4 o;uniform sampler2D uTex,uB1,uB2,uB3,uB4;uniform int uMode;uniform float uBloom,uSat,uVig;
vec3 neutral(vec3 x){const float a=.2,b=.29,c=.24,d=.272,e=.02,f=.3;vec3 w=vec3(5.3);vec3 ws=1./((w*(a*w+c*b)+d*e)/(w*(a*w+b)+d*f)-e/f);x*=ws;x=(x*(a*x+c*b)+d*e)/(x*(a*x+b)+d*f)-e/f;return x*ws;}
vec3 toLog(vec3 x){return mix(x*5.367655+.092809,.247190*log(5.555556*x+.052272)/log(10.)+.385537,step(.010591,x));}
vec3 fromLog(vec3 x){return mix((x-.092809)/5.367655,(pow(vec3(10.),(x-.385537)/.247190)-.052272)/5.555556,step(.1496582,x));}
vec3 srgb(vec3 c){c=clamp(c,0.,1.);return mix(c*12.92,1.055*pow(c,vec3(1./2.4))-.055,step(.0031308,c));}
void main(){vec3 c=texture(uTex,uv).rgb;
 c+=(texture(uB1,uv).rgb+texture(uB2,uv).rgb+texture(uB3,uv).rgb+texture(uB4,uv).rgb)*.25*uBloom*(uMode==0?1.6:2.4);
 if(uMode==0){c=neutral(max(c*pow(2.,.25),0.));c=fromLog((toLog(c)-.4135884)*1.25+.4135884);float l=dot(c,vec3(.2126,.7152,.0722));c=max(mix(vec3(l),c,1.25),0.);}
 else{vec3 k=vec3(.72);c=mix(c,k+(1.-k)*(1.-exp(-(c-k)/(1.-k))),step(k,c));float l=dot(c,vec3(.2126,.7152,.0722));c=max(mix(vec3(l),c,uSat),0.);}
 vec2 d=uv-.5;c*=1.-uVig*smoothstep(.12,.9,dot(d,d)*2.);
 o=vec4(srgb(c),1.);}`;

/* ------------------------------------------------ GL helpers */
let gl,progs,scenes={},targets=null,skyCache=new Map(),hdr=true,empty,fxVao,fxBuf,brushes;
function program(vs,fs){const p=gl.createProgram();for(const [t,s] of [[gl.VERTEX_SHADER,vs],[gl.FRAGMENT_SHADER,fs]]){const sh=gl.createShader(t);gl.shaderSource(sh,s);gl.compileShader(sh);if(!gl.getShaderParameter(sh,gl.COMPILE_STATUS))throw new Error(gl.getShaderInfoLog(sh));gl.attachShader(p,sh);}
 gl.linkProgram(p);if(!gl.getProgramParameter(p,gl.LINK_STATUS))throw new Error(gl.getProgramInfoLog(p));
 const u={},n=gl.getProgramParameter(p,gl.ACTIVE_UNIFORMS);for(let i=0;i<n;i++){const name=gl.getActiveUniform(p,i).name.replace('[0]','');u[name]=gl.getUniformLocation(p,name);}return {p,u};}
function texture(w,h,fmt,filter){const t=gl.createTexture();gl.bindTexture(gl.TEXTURE_2D,t);gl.texStorage2D(gl.TEXTURE_2D,1,fmt,w,h);for(const [k,v] of [[gl.TEXTURE_MIN_FILTER,filter],[gl.TEXTURE_MAG_FILTER,filter],[gl.TEXTURE_WRAP_S,gl.CLAMP_TO_EDGE],[gl.TEXTURE_WRAP_T,gl.CLAMP_TO_EDGE]])gl.texParameteri(gl.TEXTURE_2D,k,v);return t;}
function fbo(tex){const f=gl.createFramebuffer();gl.bindFramebuffer(gl.FRAMEBUFFER,f);gl.framebufferTexture2D(gl.FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.TEXTURE_2D,tex,0);return f;}
function makeTargets(w,h,n){
 if(targets&&targets.w===w&&targets.h===h&&targets.n===n)return targets;
 if(targets){gl.deleteFramebuffer(targets.ms);targets.buffers.forEach(b=>gl.deleteRenderbuffer(b));targets.tex.forEach(t=>gl.deleteTexture(t));targets.fbos.forEach(f=>gl.deleteFramebuffer(f));}
 const fmt=hdr?gl.RGBA16F:gl.RGBA8,samples=Math.min(n,gl.getParameter(gl.MAX_SAMPLES)),ms=gl.createFramebuffer(),buffers=[gl.createRenderbuffer(),gl.createRenderbuffer()];
 gl.bindFramebuffer(gl.FRAMEBUFFER,ms);
 [[fmt,gl.COLOR_ATTACHMENT0],[gl.DEPTH_COMPONENT24,gl.DEPTH_ATTACHMENT]].forEach(([f,at],i)=>{gl.bindRenderbuffer(gl.RENDERBUFFER,buffers[i]);gl.renderbufferStorageMultisample(gl.RENDERBUFFER,samples,f,w,h);gl.framebufferRenderbuffer(gl.FRAMEBUFFER,at,gl.RENDERBUFFER,buffers[i]);});
 const tex=[texture(w,h,fmt,gl.LINEAR)],fbos=[fbo(tex[0])],bloom=[];
 for(let i=1;i<=4;i++){const bw=Math.max(1,w>>i),bh=Math.max(1,h>>i),t=texture(bw,bh,fmt,gl.LINEAR),f=fbo(t);tex.push(t);fbos.push(f);bloom.push({t,f,w:bw,h:bh});}
 return targets={w,h,n,ms,buffers,tex,fbos,color:tex[0],colorF:fbos[0],bloom};
}

/* the brush picture: four noises that tile, one a channel, over BRUSH_TILE cells */
function brushPicture(){
 const n=BRUSH_SIZE,data=new Uint8Array(n*n*4);
 const at=(x,y,s)=>{let h=Math.imul(x,374761393)+Math.imul(y,668265263)+Math.imul(s,2147483629)|0;h=Math.imul(h^h>>>13,1274126177);return ((h^h>>>16)>>>0)/4294967295;};
 const noise=(u,v,px,py,s)=>{const x=u*px,y=v*py,i=Math.floor(x),j=Math.floor(y),fx=x-i,fy=y-j,a=fx*fx*(3-2*fx),b=fy*fy*(3-2*fy),c=(p,q)=>at(p%px,q%py,s);
  return mix(mix(c(i,j),c(i+1,j),a),mix(c(i,j+1),c(i+1,j+1),a),b);};
 for(let y=0;y<n;y++)for(let x=0;x<n;x++){const u=(x+.5)/n,v=(y+.5)/n;
  [noise(u,v,9,9,1)*.65+noise(u,v,25,25,2)*.35,noise(u,v,13,60,3),noise(u,v,3,3,4),noise(u,v,44,44,5)*.7+noise(u,v,104,104,6)*.3].forEach((c,k)=>data[(y*n+x)*4+k]=Math.round(c*255));}
 const t=gl.createTexture();gl.bindTexture(gl.TEXTURE_2D,t);gl.texStorage2D(gl.TEXTURE_2D,Math.log2(n)+1,gl.RGBA8,n,n);gl.texSubImage2D(gl.TEXTURE_2D,0,0,0,n,n,gl.RGBA,gl.UNSIGNED_BYTE,data);gl.generateMipmap(gl.TEXTURE_2D);
 gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MIN_FILTER,gl.LINEAR_MIPMAP_NEAREST);gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_WRAP_S,gl.REPEAT);gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_WRAP_T,gl.REPEAT);
 return t;
}

/* ------------------------------------------------ scenes */
async function load(name){
 if(scenes[name])return scenes[name];
 const s=window.SCENES[name],bytes=Uint8Array.from(atob(s.data),c=>c.charCodeAt(0));
 const buf=await new Response(new Blob([bytes]).stream().pipeThrough(new DecompressionStream('gzip'))).arrayBuffer();
 const vao=gl.createVertexArray(),vbo=gl.createBuffer();gl.bindVertexArray(vao);gl.bindBuffer(gl.ARRAY_BUFFER,vbo);gl.bufferData(gl.ARRAY_BUFFER,buf,gl.STATIC_DRAW);
 const f=(i,n,type,unit,off)=>{gl.enableVertexAttribArray(i);gl.vertexAttribPointer(i,n,type,unit,24,off);};
 f(0,3,gl.FLOAT,false,0);f(1,3,gl.BYTE,true,12);gl.enableVertexAttribArray(2);gl.vertexAttribIPointer(2,4,gl.UNSIGNED_BYTE,24,16);f(3,4,gl.UNSIGNED_BYTE,true,20);
 gl.bindVertexArray(null);
 const head=s.head,draws=head.draws.map(d=>{const m=d.m,a=[m[0],m[1],m[2]],b=[m[4],m[5],m[6]],c=[m[8],m[9],m[10]],cr=(u,v)=>[u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0]];
  const bc=cr(b,c),det=a[0]*bc[0]+a[1]*bc[1]+a[2]*bc[2],nm=[...bc,...cr(c,a),...cr(a,b)].map(x=>x/det);
  return {...d,range:head.meshes[d.mesh],model:new Float32Array(m),normal:new Float32Array(nm),flip:det<0,scale:Math.cbrt(Math.abs(det))};});
 const rows=head.mats,n=rows.length,d=new Float32Array(n*3*4);
 rows.forEach((m,i)=>{const cls=m.name==='ore_lava'?3:/window_glass|^glass/.test(m.name)?1:/rock|sand_|ocean|land|ice|moon|mars|wreck|basalt/.test(m.name)?2:0;
  d.set([...m.base,m.metal],i*4);d.set([...m.emit,m.rough],(n+i)*4);d.set([m.slot,cls,0,0],(2*n+i)*4);});
 const mats=texture(n,3,gl.RGBA32F,gl.NEAREST);gl.texSubImage2D(gl.TEXTURE_2D,0,0,0,n,3,gl.RGBA,gl.FLOAT,d);
 return scenes[name]={head,draws,vao,mats};
}

/* ------------------------------------------------ camera */
function camera(c,aspect){
 const t=c.target,tilt=c.tilt*Math.PI/180,eye=[t[0],t[1]+Math.cos(tilt)*c.dist,t[2]+Math.sin(tilt)*c.dist];
 const fov=c.fov*Math.PI/180,f=1/Math.tan(fov/2),near=1,far=600;
 const z=norm([eye[0]-t[0],eye[1]-t[1],eye[2]-t[2]]),x=[1,0,0],y=[z[1]*x[2]-z[2]*x[1],z[2]*x[0]-z[0]*x[2],z[0]*x[1]-z[1]*x[0]];
 const dot=(a,b)=>a[0]*b[0]+a[1]*b[1]+a[2]*b[2];
 const view=[x[0],y[0],z[0],0,x[1],y[1],z[1],0,x[2],y[2],z[2],0,-dot(x,eye),-dot(y,eye),-dot(z,eye),1];
 const sx=aspect>=16/9?f/aspect:f/(16/9),sy=sx*aspect;   /* narrower than 16:9 keeps the width */
 const proj=[sx,0,0,0,0,sy,0,0,0,0,(far+near)/(near-far),-1,0,0,2*far*near/(near-far),0],m=new Float32Array(16);
 for(let i=0;i<4;i++)for(let j=0;j<4;j++){let s=0;for(let k=0;k<4;k++)s+=proj[k*4+j]*view[i*4+k];m[i*4+j]=s;}
 return {view:m,eye,right:x,up:y,px:2*c.dist*Math.tan(fov/2)};
}

/* ------------------------------------------------ effects: flames, beams, glows, stars */
function effects(s,v,cam,time){
 const data=[],fx=s.head.fx,add=(p,uv,col,k)=>data.push(...p,...uv,...col,k);
 const toEye=p=>norm([cam.eye[0]-p[0],cam.eye[1]-p[1],cam.eye[2]-p[2]]);
 const cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
 const ribbon=(a,b,w,col,k)=>{const d=[b[0]-a[0],b[1]-a[1],b[2]-a[2]],side=norm(cross(d,toEye(a))).map(x=>x*w);
  const q=(p,t,sg)=>add([p[0]+side[0]*sg,p[1]+side[1]*sg,p[2]+side[2]*sg],[t,sg],col,k);
  q(a,0,-1);q(b,1,-1);q(b,1,1);q(a,0,-1);q(b,1,1);q(a,0,1);};
 const dot=(p,r,col,k)=>{const q=(u,w)=>add([0,1,2].map(i=>p[i]+cam.right[i]*u*r+cam.up[i]*w*r),[u,w],col,k);q(-1,-1);q(1,-1);q(1,1);q(-1,-1);q(1,1);q(-1,1);};
 const today=v.mode===0,groups=[];
 const group=(core,draw)=>{const start=data.length/9;draw();groups.push({start,count:data.length/9-start,core});};
 let seed=7;const rnd=()=>(seed=(seed*16807)%2147483647)/2147483647;
 const t=s.head.cam.target;
 group(null,()=>{for(let i=0;i<520*v.sky.stars;i++){const p=[t[0]+(rnd()-.5)*150,-28-rnd()*14,t[2]+(rnd()-.5)*100],b=rnd()**4*.9+.05,warm=rnd()<.02;dot(p,.07+.1*b,warm?[b,b*.8,b*.55]:[b*.7,b*.8,b],3);}});
 for(const f of fx.flames||[]){const c=v.fx[f.c],core=lin(c[1]),col=lin(c[0]),len=today?.8:1;
  const d=[f.b[0]-f.a[0],f.b[1]-f.a[1],f.b[2]-f.a[2]];group(core,()=>ribbon(f.a,[f.a[0]+d[0]*len,f.a[1]+d[1]*len,f.a[2]+d[2]*len],f.w*(today?.85:1.25),col,0));
  if(!today)group(core,()=>dot(f.a,f.w*2.4,col.map(x=>x*.55),2));}
 for(const b of fx.beams||[]){const c=v.fx[b.c];group(lin(c[1]),()=>ribbon(b.a,b.b,b.w*(today?1.4:2.6),lin(c[0]),1));}
 if(fx.hit){const c=v.fx.mine,h=fx.hit;group(lin(c[1]),()=>{dot(h,1.7,lin(c[0]),2);dot(h,.5,[1,1,1],2);
  if(!today)for(let i=0;i<16;i++){const a=i*2.4,r0=.3+(i%3)*.25,r1=1+(i%5)*.4;ribbon([h[0]+Math.cos(a)*r0,h[1]+.3,h[2]+Math.sin(a)*r0],[h[0]+Math.cos(a)*r1,h[1]+.3,h[2]+Math.sin(a)*r1],.07,lin('#ffb850'),1);}});}
 return {data:new Float32Array(data),groups};
}

/* ------------------------------------------------ one frame */
function skyTexture(v,aspect){
 const key=JSON.stringify(v.sky)+aspect.toFixed(2);if(skyCache.has(key))return skyCache.get(key);
 if(skyCache.size>=16){const [old,t]=skyCache.entries().next().value;gl.deleteTexture(t);skyCache.delete(old);}
 const sky=v.sky,w=1600,h=Math.round(w/aspect),t=texture(w,h,hdr?gl.RGBA16F:gl.RGBA8,gl.LINEAR),f=fbo(t),p=progs.sky;
 gl.viewport(0,0,w,h);gl.disable(gl.DEPTH_TEST);gl.useProgram(p.p);
 const col=new Float32Array(12),blob=new Float32Array(16);
 sky.clouds.forEach((c,i)=>{col.set(lin(c[0]),i*3);blob.set([c[1],c[2],c[3],c[4]],i*4);});
 gl.uniform3fv(p.u.uBase,lin(sky.base));gl.uniform3fv(p.u.uCol,col);gl.uniform4fv(p.u.uBlob,blob);gl.uniform1i(p.u.uCount,sky.clouds.length);gl.uniform1f(p.u.uDust,sky.dust);gl.uniform1f(p.u.uAspect,aspect);
 gl.bindVertexArray(empty);gl.drawArrays(gl.TRIANGLES,0,3);gl.deleteFramebuffer(f);skyCache.set(key,t);return t;
}
/* opt: {scene, look, width, height, samples, time} */
function frame(opt){
 const s=scenes[opt.scene],v=V[opt.look],w=opt.width,h=opt.height,T=makeTargets(w,h,opt.samples||4),cam=camera(s.head.cam,w/h),time=opt.time||0;
 const sky=skyTexture(v,w/h);
 gl.bindFramebuffer(gl.FRAMEBUFFER,T.ms);gl.viewport(0,0,w,h);gl.clearColor(0,0,0,1);gl.clear(gl.COLOR_BUFFER_BIT|gl.DEPTH_BUFFER_BIT);
 gl.disable(gl.DEPTH_TEST);gl.disable(gl.BLEND);gl.useProgram(progs.blit.p);gl.activeTexture(gl.TEXTURE0);gl.bindTexture(gl.TEXTURE_2D,sky);gl.uniform1i(progs.blit.u.uTex,0);gl.bindVertexArray(empty);gl.drawArrays(gl.TRIANGLES,0,3);
 /* stars behind everything */
 const fx=effects(s,v,cam,time);gl.bindVertexArray(fxVao);gl.bindBuffer(gl.ARRAY_BUFFER,fxBuf);gl.bufferData(gl.ARRAY_BUFFER,fx.data,gl.STREAM_DRAW);
 const pf=progs.fx;gl.useProgram(pf.p);gl.uniformMatrix4fv(pf.u.uView,false,cam.view);gl.uniform1f(pf.u.uToday,v.mode===0?1:0);gl.uniform1f(pf.u.uTime,time);
 gl.enable(gl.BLEND);gl.blendFunc(gl.ONE,gl.ONE_MINUS_SRC_ALPHA);
 const [stars,...lights]=fx.groups;if(stars.count)gl.drawArrays(gl.TRIANGLES,stars.start,stars.count);
 /* solids */
 gl.disable(gl.BLEND);gl.enable(gl.DEPTH_TEST);gl.bindVertexArray(s.vao);
 const p=progs.main;gl.useProgram(p.p);gl.uniformMatrix4fv(p.u.uView,false,cam.view);gl.uniform3fv(p.u.uCam,cam.eye);gl.activeTexture(gl.TEXTURE0);gl.bindTexture(gl.TEXTURE_2D,s.mats);gl.uniform1i(p.u.uMats,0);gl.uniform1i(p.u.uMode,v.mode);
 const set=(n,x)=>{if(p.u[n]===undefined)return;if(Array.isArray(x))gl.uniform3fv(p.u[n],x);else gl.uniform1f(p.u[n],x);};
 set('uSun',norm(v.mode===0?[.329,.819,.47]:v.sun));set('uSunCol',v.mode===0?SUN:v.sunCol);set('uAmb0',AMB[0]);set('uAmb1',AMB[1]);set('uAmb2',AMB[2]);
 if(v.mode===1){
  for(const [u,k] of [['uShadow','shadow'],['uMid','mid'],['uDeep','deep'],['uRim','rim'],['uRimDir','rimDir'],['uEdge','edge'],['uSpec','spec'],['uAtmo','atmo']])set(u,v[k]);
  for(const [u,k] of [['uSunK','sunK'],['uRimK','rimK'],['uEdgeK','edgeK'],['uEdgeW','edgeW'],['uBrush','brush'],['uHue','hue'],['uWear','wear'],['uCalm','calm'],['uGrad','grad'],['uGloss','gloss']])set(u,v[k]);}
 set('uPx',cam.px/h);gl.activeTexture(gl.TEXTURE1);gl.bindTexture(gl.TEXTURE_2D,brushes);gl.uniform1i(p.u.uBrushes,1);gl.uniform1i(p.u.uLive,v.live?1:0);gl.activeTexture(gl.TEXTURE0);
 const lamps=s.head.lamps.slice(0,48),lp=new Float32Array(144),lc=new Float32Array(144),lr=new Float32Array(48);
 lamps.forEach((l,i)=>{const [colour,range]=v.lamps[l.kind]||v.lamps.warm,r=range/7.27;lp.set(l.pos,i*3);lc.set(colour.map(c=>c*.0796*r*r),i*3);lr[i]=r;});
 gl.uniform1i(p.u.uLamps,lamps.length);if(lamps.length){gl.uniform3fv(p.u.uLampPos,lp);gl.uniform3fv(p.u.uLampCol,lc);gl.uniform1fv(p.u.uLampR,lr);}
 for(const d of s.draws){
  gl.uniformMatrix4fv(p.u.uModel,false,d.model);gl.uniformMatrix3fv(p.u.uNormal,false,d.normal);gl.uniform1f(p.u.uScale,d.scale);
  gl.uniform1i(p.u.uGroup,d.group);gl.uniform3fv(p.u.uP1,d.p1||[0,0,0]);gl.uniform3fv(p.u.uP2,d.p2||[0,0,0]);gl.uniform3fv(p.u.uVein,d.vein||[1,1,1]);
  gl.frontFace(d.flip?gl.CW:gl.CCW);gl.drawArrays(gl.TRIANGLES,d.range[0],d.range[1]);}
 gl.frontFace(gl.CCW);
 /* light effects */
 gl.bindVertexArray(fxVao);gl.useProgram(pf.p);gl.enable(gl.BLEND);gl.depthMask(false);
 for(const g of lights){gl.uniform3fv(pf.u.uCore,g.core);gl.drawArrays(gl.TRIANGLES,g.start,g.count);}
 gl.depthMask(true);gl.disable(gl.BLEND);gl.disable(gl.DEPTH_TEST);
 gl.bindFramebuffer(gl.READ_FRAMEBUFFER,T.ms);gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER,T.colorF);gl.blitFramebuffer(0,0,w,h,0,0,w,h,gl.COLOR_BUFFER_BIT,gl.NEAREST);
 gl.bindVertexArray(empty);
 const pd=progs.down;gl.useProgram(pd.p);gl.uniform1i(pd.u.uTex,0);let src=T.color,sw=w,sh=h;
 T.bloom.forEach((b,i)=>{gl.bindFramebuffer(gl.FRAMEBUFFER,b.f);gl.viewport(0,0,b.w,b.h);gl.bindTexture(gl.TEXTURE_2D,src);gl.uniform2f(pd.u.uStep,1/sw,1/sh);gl.uniform1f(pd.u.uThr,i?0:(v.mode===0?1:.98));gl.drawArrays(gl.TRIANGLES,0,3);src=b.t;sw=b.w;sh=b.h;});
 const pc=progs.comp;gl.bindFramebuffer(gl.FRAMEBUFFER,null);gl.viewport(0,0,w,h);gl.useProgram(pc.p);
 [T.color,...T.bloom.map(b=>b.t)].forEach((t,i)=>{gl.activeTexture(gl.TEXTURE0+i);gl.bindTexture(gl.TEXTURE_2D,t);gl.uniform1i(pc.u[['uTex','uB1','uB2','uB3','uB4'][i]],i);});
 gl.uniform1i(pc.u.uMode,v.mode);gl.uniform1f(pc.u.uBloom,v.bloom);gl.uniform1f(pc.u.uSat,v.sat||1);gl.uniform1f(pc.u.uVig,v.vig||0);gl.drawArrays(gl.TRIANGLES,0,3);gl.activeTexture(gl.TEXTURE0);
}

function init(c){
 gl=c.getContext('webgl2',{antialias:false,alpha:false,preserveDrawingBuffer:true,powerPreference:'high-performance'});
 if(!gl)throw new Error('This browser has no WebGL 2');
 hdr=!!(gl.getExtension('EXT_color_buffer_float')||gl.getExtension('EXT_color_buffer_half_float'));
 progs={main:program(VS,FS),sky:program(QUAD,SKY),blit:program(QUAD,BLIT),fx:program(FXVS,FXFS),down:program(QUAD,DOWN),comp:program(QUAD,COMP)};
 empty=gl.createVertexArray();fxVao=gl.createVertexArray();fxBuf=gl.createBuffer();gl.bindVertexArray(fxVao);gl.bindBuffer(gl.ARRAY_BUFFER,fxBuf);
 for(const [i,n,off] of [[0,3,0],[1,2,12],[2,4,20]]){gl.enableVertexAttribArray(i);gl.vertexAttribPointer(i,n,gl.FLOAT,false,36,off);}
 gl.bindVertexArray(null);targets=null;skyCache=new Map();scenes={};brushes=brushPicture();
}
/* milliseconds a frame takes on this device, screen refresh taken out: draw many, then wait for the last pixel */
async function bench(scene,look,width,height){
 await load(scene);const px=new Uint8Array(4),opt={scene,look,width,height,samples:2};
 const sync=()=>gl.readPixels(0,0,1,1,gl.RGBA,gl.UNSIGNED_BYTE,px);
 for(let i=0;i<4;i++)frame(opt);sync();
 const times=[];
 for(let r=0;r<3;r++){await new Promise(res=>setTimeout(res,30));const n=12,t0=performance.now();for(let i=0;i<n;i++)frame({...opt,time:i/60});sync();times.push((performance.now()-t0)/n);}
 return times.sort((a,b)=>a-b)[1];
}
const live=id=>{V[id+'|live']={...V[id],live:true};return id+'|live';};
return {init,load,frame,bench,combo,live,get gl(){return gl;},get scenes(){return scenes;}};
})();
