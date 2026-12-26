#if UNITY_EDITOR
using System;
namespace TidevaleFlow {
internal sealed class FlowPaint {
    public const int Side=12, Pad=4, Size=Side*16, Stride=Side+2*Pad;
    readonly double[] wt=new double[100], f=new double[34];
    readonly byte[] pixels=new byte[Size*Size*4];
    byte[] land;
    int x0,y0;
    readonly BiomeSheet sheet;
    public FlowPaint(BiomeSheet art=null){sheet=art;for(int i=0;i<100;i++)wt[i]=Math.Exp(-i*i/376.0);}
    static int mod(int a,int b){return (a%b+b)%b;}
    static int div(int a,int b){return (a-mod(a,b))/b;}
    static double noise(int x,int y){
        unchecked {
            uint z=(uint)x*374761393u+(uint)y*668265263u;
            z=(z^(z>>13))*1274126177u;
            return (z^(z>>16))/4294967296.0;
        }
    }
    static double n(int x,int y,int k){
        int a=div(x,k),b=div(y,k);
        double u=(x-a*k)/(double)k,v=(y-b*k)/(double)k;
        return (1-v)*((1-u)*noise(a,b)+u*noise(a+1,b))+v*((1-u)*noise(a,b+1)+u*noise(a+1,b+1));
    }
    static double sat(double v){return v<0?0:v>1?1:v;}
    static int mix(int a,int b,double v){
        v=sat(v);int c=0;
        for(int i=0;i<=16;i+=8)c|=(int)(((a>>i)&255)*(1-v)+((b>>i)&255)*v)<<i;
        return c;
    }
    int cell(int x,int y){return land[(y+Pad)*Stride+x+Pad];}
    void put(int x,int y,int c,int t){
        if(x<0||x>=Size||y<0||y>=Size||cell(x/16,y/16)==12)return;
        int k=((Size-1-y)*Size+x)*4;
        for(int i=0;i<3;i++)pixels[k+i]=(byte)Math.Max(0,Math.Min(255,((c>>(16-8*i))&255)+t));
        pixels[k+3]=255;
    }
    public byte[] Render(byte[] input,int ox,int oy){
        land=input;x0=ox;y0=oy;
        Array.Clear(pixels,0,pixels.Length);
        for(int py=0;py<Size+3;py++)for(int px=-1;px<Size+1;px++){
            int x=x0+px,y=y0+py,a=div(px,16),b=div(py,16),kind=cell(a,b);
            if(kind==12)continue;
            int X=mod(x,16),Y=mod(y,16);
            double q=noise(x,y),m=n(x,y,5),l=n(x,y,23),r=n(x,y,71);
            double u=X+(m-.5)*2.6+(l-.5)*9,v=Y+(n(x+37,y,6)-.5)*3+(n(x,y+72,24)-.5)*9;
            double s=0;
            for(int i=0;i<34;i++)f[i]=0;
            for(int j=-3;j<=3;j++){
                double wy=wt[(int)Math.Abs(j*16+7.5-v)];
                for(int i=-3;i<=3;i++){
                    double w=wy*wt[(int)Math.Abs(i*16+7.5-u)];
                    int type=cell(a+i,b+j);
                    if(type==12)continue;
                    s+=w;f[type]+=w;
                }
            }
            for(int i=0;i<34;i++)f[i]/=s;
            double wet=f[0]+f[1],bridge=f[9]+f[11],road=f[7]+f[8]+bridge,g=f[2]+f[3]+f[4]+f[5]+.00001;
            double core=sat(1.15-Math.Sqrt((X-7.5)*(X-7.5)+(Y-7.5)*(Y-7.5))/8.0);
            if(kind<=1){
                double channel=core;
                if(cell(a+(X<8?-1:1),b)<=1)channel=Math.Max(channel,sat(1.06-Math.Abs(Y-7.5)/8.0));
                if(cell(a,b+(Y<8?-1:1))<=1)channel=Math.Max(channel,sat(1.06-Math.Abs(X-7.5)/8.0));
                wet=Math.Max(wet,channel*.73);
            }
            if(kind==7||kind==8)road=Math.Max(road,core*.74);
            int grass=mix(mix(0x89ba4c,0x4c974f,f[3]/g),0xc6ad47,f[4]/g);
            grass=mix(grass,0x9d897a,(f[5]/g-.18)*1.7+(m-.5)*.26);
            int t=(int)((m-.5)*11+(l-.5)*15+(r-.5)*23+(q-.5)*5);
            int c=grass;
            double biome=f[13]+f[14]+f[15]+f[16]+f[17]+f[18];
            if(biome>.01){
                double vein=Math.Abs(n(x+7,y,10)*.68+l*.32-.5);
                double cover=kind>=13?Math.Max(biome,core*.83):biome;
                int rock=mix(0x302b40,0x64576a,m*.64+r*.4);
                if(vein<.022)rock=0x261f32;
                else if(vein<.04)rock=0x807084;
                int soil=rock;
                double amount=f[13]+f[14]+.00001;
                soil=mix(soil,mix(0x76697c,0xb5a6ac,l),f[15]/(amount+=f[15]));
                soil=mix(soil,mix(0xabcbe8,0xf6fcff,.22+l*.84),f[16]/(amount+=f[16]));
                soil=mix(soil,mix(0x275c61,0x8a9f55,l*.6+m*.53),f[17]/(amount+=f[17]));
                soil=mix(soil,mix(0x963e35,0xe78e57,n(x,y*3,23)),f[18]/(amount+=f[18]));
                double heat=Math.Max(f[13],kind==13?core*.84:0)+(m-.5)*.19;
                if(heat>.05){
                    int fire=mix(0xbb2319,0xff6518,(heat-.38)*2.5);
                    fire=mix(fire,0xffdc57,(.13-vein)*9);
                    if(vein>.2&&m<.37)fire=0x852227;
                    soil=mix(soil,rock,heat*5);
                    soil=mix(soil,fire,(heat-.39)*9);
                }
                c=mix(c,soil,(cover-.14)*1.6+(m-.5)*.21);
            }
            if(f[19]>.01)c=mix(c,mix(0x72b74e,0xb1d961,l),(f[19]-.12)*1.6);
            if(f[20]>.01)c=mix(c,mix(0xd29854,0xffdd98,n(x,y*3,37)),(f[20]-.12)*1.6);
            if(f[21]>.01)c=mix(c,mix(0x515665,0x9ca486,l*.72+m*.39),(f[21]-.12)*1.6);
            if(sheet!=null){
                double total=0;int tint=0;
                for(int biomeId=22;biomeId<=33;biomeId++){
                    double weight=f[biomeId];
                    if(weight<.001)continue;
                    total+=weight;
                    int sample=sheet.Sample(biomeId-22,x+(int)((l-.5)*7),y+(int)((r-.5)*8));
                    tint=mix(tint,sample,weight/total);
                }
                if(total>0){
                    double strength=sat((total-.12)*1.38+(m-.5)*.14);
                    if(kind>=22)strength=Math.Max(strength,core*.91);
                    c=mix(c,tint,strength);
                    t=(int)(t*(1-.73*strength));
                }
            }
            if(f[6]>.02)c=mix(c,0xf3d38c,(f[6]+wet-.18)*1.65+(m-.5)*.28);
            double edge=road+.08*(q-.5)+.16*(m-.5);
            if(edge>.13){
                int dirt=mix(0xc39556,0xe9bc79,(edge-.22)*2.5);
                if(q>.978)dirt=0xc3955d;
                if(f[8]>.36+.14*(m-.5)){
                    int j=mod(y,5),i=mod(x+mod(div(y,5),2)*5,10);
                    dirt=mix(dirt,(i==0||j==0)?0xb69979:j==1?0xe1c69e:0xd1b38d,(f[8]-.36)*3);
                }
                c=mix(c,dirt,(edge-.16)*3.3);
            }
            double z=wet+.019*(q-.5);
            if(wet>.10)z+=bridge*sat(wet*3);
            if(kind>1&&kind!=9&&kind!=11)z=Math.Min(z,1-core*.86);
            if(z>.22){
                int sand=mix(0xf3d28a,0xe2b576,(z-.24)*4);
                c=mix(c,sand,(z-.22)*5);
                if(z>.46){
                    double wave=n(x,y*4,12);
                    c=mix(0x9ce6cb,0x38c4bc,(z-.46)*3.5);
                    c=mix(c,0x189fb5,(z-.7)*3.6);c=mix(c,0x246fa3,f[0]);
                    if(z<.51+.045*wave||wave>.90)c=0xe0f9da;
                    else if(wave>.81||Math.Abs(z-.64)<.013)c=mix(c,0xb3fbe8,.47);
                    t=(int)((wave-.5)*9+(r-.5)*11);
                }
            }
            if(kind==10){
                int h=X%8,j=Y%8;c=j<2?0x744634:0x9d5f37;
                if(Math.Abs(h-4)+Math.Abs(j-4)<4)c=j<4?0xbccd4c:0x5e862e;
                if(h==4&&j==5)c=0xff8736;
            }
            if(kind==9||kind==11){
                bool H=kind==9;int along=H?x:y,A=H?X:Y,B=H?Y:X;
                int i=mod(along,7);
                c=i==0?0x633b30:i==1?0xf5bc71:i==6?0x925035:0xbe7848;
                t+=(int)(noise(div(along,7),1)*20-10);
                int side=B<8?-1:1,front=A<8?-1:1;
                if(cell(a+(H?0:side),b+(H?side:0))!=kind){
                    int dist=Math.Min(B,15-B);
                    if(dist==6&&i==3)c=0x4a3435;
                    if(dist<4)c=dist==1?0xffc880:0x62362b;
                    if(mod(along,42)<7&&dist<7)c=dist==0||dist==6||mod(along,42)==0||mod(along,42)==6?0x593328:0xd79a59;
                }
                if(cell(a+(H?front:0),b+(H?0:front))!=kind&&Math.Min(A,15-A)<4)c=Math.Min(A,15-A)==2?0xe7b16c:0x774631;
            }else if(kind==7&&bridge>.015){
                int i=mod(x+mod(div(y,5),2)*5,11),j=mod(y,5);
                c=mix(c,(i==0||j==0)?0x9c7657:j==1?0xf3d294:0xd6ad7b,(bridge-.025)*3.7);
            }
            put(px,py,c,t);
            if(kind<22&&g>.57&&road<.37&&z<.16&&q>.987&&f[5]<.42&&kind!=10){
                put(px,py,grass,-22);put(px-1,py-1,grass,-18);put(px+1,py-1,grass,-21);put(px,py-2,grass,30);
                if(q>.998){put(px,py-2,0xffe58d,0);put(px-1,py-2,0xfff7cf,0);put(px,py-3,0xfff9ce,0);}
            }
        }
        return pixels;
    }
}
}
#endif
