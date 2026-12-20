using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

record Photo(int Width,int Height,byte[] Pixels){
    public static Photo Read(string file){
        var source=new BitmapImage();
        source.BeginInit();
        source.UriSource=new Uri(file);
        source.CacheOption=BitmapCacheOption.OnLoad;
        using(var fileStream=System.IO.File.OpenRead(file)){
            var frame=BitmapDecoder.Create(fileStream,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None).Frames[0];
            if(Math.Max(frame.PixelWidth,frame.PixelHeight)>1536){
                if(frame.PixelWidth>=frame.PixelHeight)source.DecodePixelWidth=1536;
                else source.DecodePixelHeight=1536;
            }
        }
        source.EndInit();
        BitmapSource image=source;
        if(source.PixelHeight>1536){
            double scale=1536d/source.PixelHeight;
            image=new TransformedBitmap(source,new ScaleTransform(scale,scale));
        }
        var bitmap=new FormatConvertedBitmap(image,PixelFormats.Bgra32,null,0);
        int w=bitmap.PixelWidth,h=bitmap.PixelHeight;
        var pixels=new byte[w*h*4];
        bitmap.CopyPixels(pixels,w*4,0);
        return new Photo(w,h,pixels);
    }

    public int AutoThreshold(){
        int[] bins=new int[256];
        for(int i=0;i<Pixels.Length;i+=4)if(Pixels[i+3]>100)bins[(Pixels[i]*114+Pixels[i+1]*587+Pixels[i+2]*299)/1000]++;
        double sum=0,left=0,best=0;int n=bins.Sum(),m=0,result=128;
        for(int i=0;i<256;i++)sum+=bins[i]*i;
        for(int i=0;i<255;i++){
            left+=bins[i]*i;m+=bins[i];if(m==0||m==n)continue;
            double delta=left/m-(sum-left)/(n-m);
            double score=(double)m*(n-m)*delta*delta;
            if(score>best){result=(int)Math.Round((left/m+(sum-left)/(n-m))/2);best=score;}
        }
        return Math.Clamp(result,1,254);
    }
    Geometry? cached;
    (double,bool,bool,int) last;
    public Geometry Trace(double threshold,bool light,bool isolate=false,int smooth=1){
        var key=(threshold,light,isolate,smooth);
        if(cached!=null&&last==key)return cached;
        var result=Contours(threshold,light,isolate,smooth);
        result.Freeze();last=key;return cached=result;
    }
    internal Geometry Contours(double threshold,bool light,bool isolate,int smooth,sbyte[]? edits=null){
        int stride=Width+2;
        var mask=new bool[stride*(Height+2)];
        for(int y=1;y<=Height;y++)
        for(int x=1;x<=Width;x++){
            int i=((y-1)*Width+x-1)*4;
            double value=Pixels[i]*.114+Pixels[i+1]*.587+Pixels[i+2]*.299;
            if(isolate){
                int diff=Math.Max(Math.Abs(Pixels[i]-Pixels[0]),Math.Max(Math.Abs(Pixels[i+1]-Pixels[1]),Math.Abs(Pixels[i+2]-Pixels[2])));
                mask[y*stride+x]=Pixels[i+3]>100 && (Pixels[3]<100||diff>(255-threshold)*.65);
            }else mask[y*stride+x]=Pixels[i+3]>100 && (light? value>threshold:value<threshold);
        }
        var clean=new bool[mask.Length];
        for(int y=1;y<=Height;y++)
        for(int x=1;x<=Width;x++){
            int p=y*stride+x,hits=0;
            for(int j=-1;j<=1;j++) for(int i=-1;i<=1;i++)
                if(mask[p+j*stride+i]) hits++;
            clean[p]=smooth==2?hits>=5:mask[p]&&hits>=2;
            if(edits!=null&&edits[p]!=0)clean[p]=edits[p]>0;
        }
        // Walk exposed pixel edges clockwise around ink, keeping holes.
        var edges=new Dictionary<int,List<int>>();
        void Edge(int a,int b){
            if(!edges.TryGetValue(a,out var list))edges[a]=list=new();
            list.Add(b);
        }
        for(int p=stride;p<clean.Length-stride;p++){
            if(!clean[p])continue;
            if(!clean[p-stride])Edge(p,p+1);
            if(!clean[p+1])Edge(p+1,p+1+stride);
            if(!clean[p+stride])Edge(p+1+stride,p+stride);
            if(!clean[p-1])Edge(p+stride,p);
        }
        var result=new StreamGeometry{FillRule=FillRule.EvenOdd};
        using var ctx=result.Open();
        foreach(int start in edges.Keys){
            while(edges[start].Count>0){
                int p=start;
                var ring=new List<Point>();
                do{
                    ring.Add(new Point(p%stride,p/stride));
                    var list=edges[p];
                    p=list[^1]; list.RemoveAt(list.Count-1);
                }while(p!=start);

                if(ring.Count<(smooth==2?14:8)){
                    if(edits==null||!ring.Any(pt=>{
                        int i=(int)pt.Y*stride+(int)pt.X;
                        return edits[i]!=0||edits[i-1]!=0||edits[i-stride]!=0||edits[i-stride-1]!=0;
                    }))continue;
                    ctx.BeginFigure(ring[0],true,true);
                    ctx.PolyLineTo(ring.Skip(1).ToArray(),true,false);
                    continue;
                }
                FitRing(ctx,ring,smooth);
            }
        }
        return result;
    }

    static void FitRing(StreamGeometryContext ctx,List<Point> raw,int mode){
        int n=raw.Count;
        Point At(int i)=>raw[(i+n)%n];
        var pts=new Point[n+1];
        var corners=new List<int>();
        for(int i=0;i<n;i++){
            var p=raw[i];
            var a=p-At(i-3);var b=At(i+3)-p;
            // Keep long straight runs meeting at a hard turn.
            if(a.LengthSquared==9&&b.LengthSquared==9&&a*b==0){
                corners.Add(i);pts[i]=p;continue;
            }
            var v=(At(i-1)-p)+(At(i+1)-p);
            pts[i]=mode==0?p+v*.2:p+v*.25+((At(i-2)-p)+(At(i+2)-p))*.1;
        }
        pts[n]=pts[0];
        Vector Unit(Vector v)=>v.Length<1e-8?new Vector():v/v.Length;
        Vector Tangent(int i)=>Unit(pts[(i+2)%n]-pts[(i+n-2)%n]);
        double tolerance=mode==0?.38:mode==1?.72:1.15;
        // Fit control distances by least squares along the endpoint tangents.
        void Fit(int lo,int hi,Vector left,Vector right,int depth){
            var p=pts[lo];var q=pts[hi];var chord=q-p;
            if(hi-lo<3||depth>24){for(int i=lo+1;i<=hi;i++)ctx.LineTo(pts[i],true,false);return;}
            double aa=0,ab=0,bb=0,ac=0,bc=0;
            for(int i=lo+1;i<hi;i++){
                double t=(double)(i-lo)/(hi-lo),u=1-t;
                var a=left*(3*t*u*u);var b=right*(3*t*t*u);
                var residual=pts[i]-p-chord*(t*t*(3-2*t));
                aa+=a*a;ab+=a*b;bb+=b*b;ac+=a*residual;bc+=b*residual;
            }
            double det=aa*bb-ab*ab;
            double x=(ac*bb-bc*ab)/det,y=(bc*aa-ac*ab)/det;
            if(!(x>0&&y>0&&x<=chord.Length&&y<=chord.Length))x=y=chord.Length/3;
            var c1=p+left*x;var c2=q+right*y;
            double worst=tolerance*tolerance;int split=-1;
            for(int i=lo+1;i<hi;i++){
                double t=(double)(i-lo)/(hi-lo),u=1-t;
                var diff=pts[i]-p-chord*(t*t*(3-2*t))-left*(3*t*u*u*x)-right*(3*u*t*t*y);
                if(diff.LengthSquared>worst){worst=diff.LengthSquared;split=i;}
            }
            if(split<0){ctx.BezierTo(c1,c2,q,true,false);return;}
            var tangent=Tangent(split);
            Fit(lo,split,left,-tangent,depth+1);Fit(split,hi,tangent,right,depth+1);
        }
        ctx.BeginFigure(pts[0],true,true);
        bool sharp=corners.Contains(0);
        corners.Remove(0);
        int start=0;
        foreach(int end in corners.Append(n)){
            var left=start==0&&!sharp?Tangent(0):Unit(pts[start+1]-pts[start]);
            var right=end==n&&!sharp?-Tangent(0):Unit(pts[end-1]-pts[end]);
            Fit(start,end,left,right,0);start=end;
        }
    }
}

