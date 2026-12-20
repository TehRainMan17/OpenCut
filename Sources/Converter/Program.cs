using System;
using System.Linq;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using System.Windows;
using System.Windows.Media;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Collections.Generic;

class ConvertArt{
 static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
 record Input(string title,string author,string url,string[] tags,string[] keywords,string svg);
 static Matrix MatrixFor(string text){
    Matrix all=Matrix.Identity;
    foreach(Match match in Regex.Matches(text,@"(\w+)\s*\(([^)]*)\)")){
       var n=Regex.Matches(match.Groups[2].Value,@"[-+]?(?:\d+\.?\d*|\.\d+)(?:[eE][-+]?\d+)?").Select(x=>double.Parse(x.Value,Inv)).ToArray();
       Matrix m=Matrix.Identity;
       switch(match.Groups[1].Value){
         case "matrix":m=new Matrix(n[0],n[1],n[2],n[3],n[4],n[5]);break;
         case "translate":m.Translate(n[0],n.Length==1?0:n[1]);break;
         case "rotate":if(n.Length==1)m.Rotate(n[0]);else m.RotateAt(n[0],n[1],n[2]);break;
         case "scale":m.Scale(n[0],n.Length==1?n[0]:n[1]);break;
         default:throw new FormatException();
       }
       all.Prepend(m);
    }
    return all;
 }
 static string Style(XElement node,string name,string def){
    foreach(var p in node.AncestorsAndSelf()){
        var style=((string)p.Attribute("style")??"").Split(';').Select(t=>t.Split(':')).FirstOrDefault(a=>a[0].Trim()==name);
        if(style!=null)return style[1].Trim();
        if(p.Attribute(name)!=null)return (string)p.Attribute(name);
    }
    return def;
 }
 static double Number(string s,double fallback=0){
    if(string.IsNullOrEmpty(s))return fallback;
    return double.Parse(s.Trim().Replace("px",""),Inv);
 }
 static readonly Dictionary<string,double> shadeCache=new();
 static double Shade(string raw){
    if(raw=="none"||raw=="transparent")return -1;
    if(shadeCache.TryGetValue(raw,out var shade))return shade;
    Color c;
    if(raw.StartsWith("rgb(")){
        var channels=raw[4..^1].Split(',').Select(x=>x.Trim()).Select(x=>x.EndsWith("%")?(byte)Math.Round(Number(x[..^1])*2.55):byte.Parse(x)).ToArray();
        c=Color.FromRgb(channels[0],channels[1],channels[2]);
    }else c=(Color)ColorConverter.ConvertFromString(raw);
    return shadeCache[raw]=.299*c.R+.587*c.G+.114*c.B;
 }
 static Geometry Make(Input a){
    if(Regex.IsMatch(a.svg,@"<(style|filter|clipPath|animate|switch|symbol)\b|<!DOCTYPE|stroke-dasharray\s*[:=]\s*[""']?\d"))return null;
    var doc=XElement.Parse(a.svg);
    var paints=new List<(Geometry shape,double tone)>();
    double dark=255,light=0;
    foreach(var node in doc.Descendants().Where(e=>!e.Ancestors().Any(x=>x.Name.LocalName=="defs"))){
        var tag=node.Name.LocalName;
        if(tag is not ("path" or "rect" or "circle" or "ellipse" or "line" or "polygon" or "polyline"))continue;
        if(Style(node,"display","")=="none"||Style(node,"visibility","")=="hidden"||Number(Style(node,"opacity","1"))<.45)continue;
        double N(string name,double fb=0)=>Number((string)node.Attribute(name),fb);
        Geometry shape;
        switch(tag){
            case "rect":shape=new RectangleGeometry(new Rect(N("x"),N("y"),N("width"),N("height")),N("rx",N("ry")),N("ry",N("rx")));break;
            case "circle":case "ellipse":shape=new EllipseGeometry(new Point(N("cx"),N("cy")),N("rx",N("r")),N("ry",N("r")));break;
            case "line":shape=new LineGeometry(new Point(N("x1"),N("y1")),new Point(N("x2"),N("y2")));break;
            default:
                string d=tag=="path"?(string)node.Attribute("d"):"M"+(string)node.Attribute("points")+(tag=="polygon"?"Z":"");
                if(string.IsNullOrEmpty(d))continue;
                shape=Geometry.Parse((Style(node,"fill-rule","nonzero")=="evenodd"?"F0 ":"F1 ")+d).Clone();break;
        }
        Matrix m=Matrix.Identity;
        foreach(var p in node.AncestorsAndSelf())if(p.Attribute("transform")!=null)m.Append(MatrixFor((string)p.Attribute("transform")));
        void Paint(Geometry raw,string name,string fallback){
            double tone=Shade(Style(node,name,fallback).ToLowerInvariant());
            if(tone<0||Number(Style(node,name+"-opacity","1"))<.45)return;
            if(name=="stroke"){
                var w=Number(Style(node,"stroke-width","1"));if(w<=0)return;
                var pen=new Pen(Brushes.Black,w){LineJoin=PenLineJoin.Round};
                if(Style(node,"stroke-linecap","")=="round")pen.StartLineCap=pen.EndLineCap=PenLineCap.Round;
                raw=raw.GetWidenedPathGeometry(pen,Math.Max(.000001,w*.035),ToleranceType.Absolute);
            }
            var g=raw.Clone();g.Transform=new MatrixTransform(m);
            if(g.Bounds.IsEmpty||g.Bounds.Width<=0||g.Bounds.Height<=0)return;
            paints.Add((g,tone));dark=Math.Min(dark,tone);light=Math.Max(light,tone);
        }
        if(tag!="line")Paint(shape,"fill","black");
        Paint(shape,"stroke","none");
    }
    if(paints.Count==0||paints.Count>470)return null;
    if(paints.Count==1)return paints[0].shape;
    if(light-dark>18&&light-dark<58)return null;
    double threshold=light-dark<=18?256:Math.Min(light-1,dark+(light-dark)*.53);
    var bounds=Rect.Empty;foreach(var p in paints)bounds.Union(p.shape.Bounds);
    double tol=Math.Max(bounds.Width,bounds.Height)*.00017;
    Geometry merged=null;
    int runs=0;
    // Union adjacent regions of the same shade in a balanced tree.
    Geometry Combine(int start,int end){
        if(end-start==1)return paints[start].shape;
        int mid=(start+end)/2;
        return Geometry.Combine(Combine(start,mid),Combine(mid,end),GeometryCombineMode.Union,null,tol,ToleranceType.Absolute);
    }
    for(int i=0;i<paints.Count;){
        bool ink=paints[i].tone<=threshold;int j=i+1;
        while(j<paints.Count&&(paints[j].tone<=threshold)==ink)j++;
        if(++runs>120)return null;
        if(merged!=null||ink){
            Geometry part=Combine(i,j);
            merged=merged==null?part:Geometry.Combine(merged,part,ink?GeometryCombineMode.Union:GeometryCombineMode.Exclude,null,tol,ToleranceType.Absolute);
        }
        i=j;
    }
    return merged;
 }
 static string F(double d)=>d.ToString("0.###",Inv);
 static string Normalize(Geometry g){
    if(g==null)return null;
    var b=g.Bounds;
    if(b.IsEmpty||!(b.Width>.001&&b.Height>.001&&b.Width/b.Height<8&&b.Height/b.Width<8))return null;
    double scale=500/Math.Max(b.Width,b.Height);
    var flat=g.GetFlattenedPathGeometry(.135/scale,ToleranceType.Absolute);
    if(flat.Figures.Count==0||flat.Figures.Count>340)return null;
    if(flat.Figures.Count>35&&flat.Figures.Count(f=>new PathGeometry(new[]{f}).GetArea()*scale*scale<3)>flat.Figures.Count*.42)return null;
    var sb=new StringBuilder(flat.FillRule==FillRule.Nonzero?"F1 ":"F0 ");
    void PointTo(Point p){sb.Append(F((p.X-b.X)*scale)).Append(',').Append(F((p.Y-b.Y)*scale)).Append(' ');}
    foreach(var fig in flat.Figures){
        sb.Append('M');PointTo(fig.StartPoint);sb.Append('L');
        foreach(var s in fig.Segments){
            if(s is LineSegment l)PointTo(l.Point);
            if(s is PolyLineSegment poly)foreach(var p in poly.Points)PointTo(p);
        }
        sb.Append('Z');
    }
    if(sb.Length<1600||sb.Length>180000)return null;
    var geo=Geometry.Parse(sb.ToString());
    double density=geo.GetArea(.05,ToleranceType.Absolute)/(geo.Bounds.Width*geo.Bounds.Height);
    if(!(density>.042&&density<.80))return null;
    return sb.ToString();
 }
 public static void Main(string[] args){
    foreach(var file in args){
        var output=Path.ChangeExtension(file,"paths");
        if(File.Exists(output))continue;
        int n=0,errors=0;
        using(var writer=new StreamWriter(output+".tmp",false,new UTF8Encoding(false))){
            foreach(var line in File.ReadLines(file)){
                try{
                    var r=JsonSerializer.Deserialize<Input>(line);
                    var path=Normalize(Make(r));if(path==null)continue;
                    writer.WriteLine(JsonSerializer.Serialize(new{r.title,r.author,r.url,r.tags,r.keywords,path}));n++;
                }catch(Exception){errors++;}
            }
        }
        File.Move(output+".tmp",output);Console.WriteLine(file+" "+n+" skipped unsupported "+errors);
    }
 }
}

