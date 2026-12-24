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
 internal static int Shade(double x,double y,double s,double d,double half,double nx,double ny,double gate,int style,out int alpha) {
    double q=hash(x,y),grain=hash(floor(x/3),floor(y/3));
    double wobble=sin(s*.115)*2.5+sin(s*.32+d*.09)*1.1+sin(s*.33)*.8+(grain-.5)*1.6+(q-.5)*.8;
    double top=d+half+wobble,foot=d-half+wobble*.65;
    double z=top/(half*2);
    double light=-nx*15-ny*13;
    double tone=(q-.5)*13+(grain-.5)*7;
    int color=0;alpha=255;
    if(gate<0 && abs(d)<half+6){
        // Keep tread highlights above the risers on both sides of a hill.
        double t=(ny<0?-d:d)+half+6;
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
        if(top<5)tone-=25;
        if(top<2+grain*4+max(0,sin(s*.37))*4){
            color=style==1?0x54762d:style==2?0x98632b:0x66545a;
            tone*=.35;
        }
        if(top<2){
            color=style==1?0x88b851:style==2?0xd5ad46:0xb49c80;
            tone=light*.58+(q-.5)*23;
            if(top> -1)tone+=40;
            if(top< -2)alpha=155;
        }
    }
    // Viewed from the south, the far wall is occluded by the plateau.
    // Fade its exposed stone into a narrow contact shadow on the low side.
    if(ny<-.10 && gate>=0){
        double back=min(1,(-ny-.10)/.65);
        back=back*back*(3-2*back);
        double shade=max(0,min(1,(top-1)/max(3,half*1.8)));
        double coverage=top< -3?0:top<1?85:145*(1-shade)*(1-shade);
        int target=top<1?(style==1?0x6f993e:style==2?0xba8d44:0x998371):0x282032;
        int mixed=0;
        for(int bit=0;bit<=16;bit+=8){
            double channel=((color>>bit)&255)*(1-back)+((target>>bit)&255)*back;
            mixed|=(int)channel<<bit;
        }
        color=mixed;
        tone*=1-back;
        alpha=(int)(alpha*(1-back)+coverage*back);
    }
    int rgb=0;
    for(int i=0;i<=16;i+=8)rgb|=(int)min(255,max(0,((color>>i)&255)+tone))<<i;
    return rgb;
 }
}
}
