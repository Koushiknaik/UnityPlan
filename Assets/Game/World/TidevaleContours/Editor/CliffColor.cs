using System;
namespace TidevaleContours {
internal static class CliffColor {
 static double sin(double x)=>Math.Sin(x);
 static double abs(double x)=>Math.Abs(x);
 static double floor(double x)=>Math.Floor(x);
 static double min(double x,double y)=>Math.Min(x,y);
 static double max(double x,double y)=>Math.Max(x,y);
 static double fract(double v)=>v-floor(v);
 static double hash(double x,double y)=>fract(sin(x*127.1+y*311.7)*43758.5453);
 // Returns RRGGBB plus a separate opacity. d is positive downhill.
 internal static int Shade(double x,double y,double s,double d,double half,double nx,double ny,double gate,int style,double rearScale,out int alpha,TidevaleFlow.BiomeSheet sheet=null) {
    double q=hash(x,y),grain=hash(floor(x/3),floor(y/3));
    // Project the face along its normal without fading the rock.
    double front=min(1,max(0,(ny+1)/1.65));
    front=front*front*(3-2*front);
    double scale=rearScale+(1-rearScale)*front;
    if(gate<0){
        if(ny<-.08){
            double run=max(8,(2*half+12)*scale);
            double depth=.5+d/run;
            if(depth<0||depth>=1){alpha=0;return 0;}
            // The near landing is broad. Successive horizontal surfaces
            // get shorter and narrower as they disappear behind the lip.
            double edge=-gate-depth*3;
            if(edge<0){alpha=0;return 0;}
            double phase=depth<.44?0:depth<.77?1:2;
            double tread=phase==0?depth/.44:phase==1?(depth-.44)/.33:(depth-.77)/.23;
            int stone=phase==0?0xdbc69f:phase==1?0xc1aa89:0xa08e79;
            if(tread<.16)stone=phase==0?0xf7e2b8:0xe0ccac;
            if(tread>.82)stone=0x766352;
            if(fract((s+phase*12)/24)<.045)stone=0x917960;
            if(edge<4)stone=edge<1?0x685044:edge<2.5?0xe4bc82:0x98734f;
            alpha=255;
            return stone;
        }
        if(abs(d)>=half+6){alpha=0;return 0;}
    }else{
        d/=scale;
    }
    double wobble=sin(s*.115)*2.5+sin(s*.32+d*.09)*1.1+sin(s*.33)*.8+(grain-.5)*1.6+(q-.5)*.8;
    double top=d+half+wobble,foot=d-half+wobble*.65;
    double z=top/(half*2);
    double light=-nx*15-ny*13;
    double tone=(q-.5)*13+(grain-.5)*7;
    int color=0;alpha=255;
    if(gate<0 && abs(d)<half+6){
        double t=d+half+6;
        double step=(half*2+12)/max(5,floor((2*half+12)/7));
        double k=fract(t/step);
        double slab=fract((s+floor(t/step)*12)/24);
        color=k<.14?0x59424a:k<.26?0xf9dfad:k<.62?0xc8b294:k<.79?0x9f806c:0x775959;
        if(slab<.055&&k>.19)color=0x796359;
        if(gate>-6)color=gate> -1||gate< -5?0x4a3742:gate> -3?0xf8d28f:0xa87549;
        if(gate>-8&&abs(d)>half-3)
            color=gate>-1||gate< -7||abs(d)>half+5||abs(d)<half-2?0x53393c:gate> -4?0xffdd9e:0xb98853;
        tone+=light*.37;
    }else if(top< -4){
        color=0xffe398;alpha=(int)max(0,38+top*2.3);
    }else if(foot>0){
        color=0x23142c;
        alpha=(int)max(0,158-foot*7.5+light*-1.2);
        if(foot<6&&grain>.56){color=q>.7?0xb69972:0x71584f;alpha=220;}
    }else{
        double u=s+d*.25+sin(s*.107+d*.09)*3+sin(s*.26+d*.23)*1.6+grain*1.35+sin(d*.14)*2;
        double col=floor(u/23),side=fract(u/23);
        double v=top+hash(col,17)*17+sin(s*.22)*2+grain*1.3+sin(s*.09)*3;
        double row=floor(v/19),seam=fract(v/19);
        color=style==0?0x927a6e:style==1?0x97715b:0xa1724f;
        tone+=light+26-z*72+(hash(col,row)-.5)*45;
        if(side<.08){color=0x473644;tone*=.38;}
        else if(side<.32)tone+=23;
        else if(side>.70)tone-=24;
        if(seam<.07&&hash(col,row+18)>.28){color=0x513940;tone*=.52;}
        else if(seam<.22)tone+=18;
        if(foot> -3)tone-=27;
        if(side>.42&&side<.51&&seam>.33)tone-=11;
        if(seam>.7&&side<.4)tone-=13;
        if(style>=3&&style<=6&&sheet!=null){
            // UV follows the distance around the rim and the projected face height.
            int face=style+9;
            int texel=sheet.Sample(face,(int)floor(s*1.35),(int)min(95,max(0,z*95)));
            color=texel;
            tone=light+17-54*z+(grain-.5)*9;
            if(foot> -4)tone-=26;
            if(style==5&&((texel>>16)&255)>162)tone+=34;
        }
        if(top<5)tone-=25;
        if(top<2+grain*4+max(0,sin(s*.37))*4){
            color=style==1?0x54762d:style==2?0x98632b:0x66545a;
            if(style>=3)color=style==3?0x91472b:style==4?0x78a5c9:style==5?0x372c3a:0x425424;
            tone*=.35;
        }
        if(top<2){
            color=style==1?0x88b851:style==2?0xd5ad46:0xb49c80;
            if(style>=3)color=style==3?0xf3b56b:style==4?0xe2faff:style==5?0x806363:0x9abb54;
            tone=light*.58+(q-.5)*23;
            if(top> -1)tone+=40;
            if(top< -2)alpha=155;
        }
    }
    if(ny<0&&gate>=0&&top>=-4&&foot<=0)alpha=255;
    int rgb=0;
    for(int i=0;i<=16;i+=8)rgb|=(int)min(255,max(0,((color>>i)&255)+tone))<<i;
    return rgb;
 }
}
}
