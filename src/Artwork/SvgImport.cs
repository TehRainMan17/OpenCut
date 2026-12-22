using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using System.Windows;
using System.Windows.Media;

partial class Studio{
    const string Numeric=@"[-+]?(?:\d+\.?\d*|\.\d+)(?:[eE][-+]?\d+)?";
    static double[] Numbers(string text)=>Regex.Matches(text,Numeric).Select(m=>double.Parse(m.Value,Inv)).ToArray();
    static Matrix SvgMatrix(string text){
        var result=Matrix.Identity;
        foreach(Match match in Regex.Matches(text,@"([a-zA-Z]+)\s*\(([^)]*)\)")){
            var n=Numbers(match.Groups[2].Value);var m=Matrix.Identity;
            switch(match.Groups[1].Value){
                case "translate":m.Translate(n[0],n.ElementAtOrDefault(1));break;
                case "scale":m.Scale(n[0],n.Length>1?n[1]:n[0]);break;
                case "rotate":m.RotateAt(n[0],n.ElementAtOrDefault(1),n.ElementAtOrDefault(2));break;
                case "matrix":m=new Matrix(n[0],n[1],n[2],n[3],n[4],n[5]);break;
                default:throw new FormatException("Expand transforms before importing.");
            }
            result.Prepend(m);
        }
        return result;
    }
    static double LengthMm(string? value){
        var m=Regex.Match(value??"","^("+Numeric+@")\s*(mm|cm|in|pt|px)?$");
        return m.Success?double.Parse(m.Groups[1].Value,Inv)*(m.Groups[2].Value switch{"mm"=>1,"cm"=>10,"in"=>25.4,"pt"=>25.4/72,_=>25.4/96}):0;
    }
    void ImportDrawing(string file,bool chooseDestination=false){
        using var reader=XmlReader.Create(file,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=8000000});
        var root=XElement.Load(reader);
        if(root.Name.LocalName!="svg")throw new FormatException("Choose an SVG file.");
        var vb=Numbers((string?)root.Attribute("viewBox")??"");
        double widthMm=LengthMm((string?)root.Attribute("width")),heightMm=LengthMm((string?)root.Attribute("height"));
        double mm=25.4/96;
        if(vb.Length==4){
            if(widthMm>0)mm=widthMm/vb[2];
            if(heightMm>0)mm=widthMm>0?Math.Min(mm,heightMm/vb[3]):heightMm/vb[3];
        }
        var list=new List<(Geometry g,string ink)>();Rect bounds=Rect.Empty;
        foreach(var node in root.Descendants()){
            if(node.AncestorsAndSelf().Any(a=>a.Name.LocalName is "defs" or "metadata" or "title" or "desc" or "namedview"))continue;
            string Attr(string key)=>node.Attribute(key)?.Value??"";
            string Style(string key,string fallback){
                foreach(var a in node.AncestorsAndSelf()){
                    var m=Regex.Match((string?)a.Attribute("style")??"",@"(?:^|;)\s*"+key+@"\s*:\s*([^;]+)");
                    if(m.Success)return m.Groups[1].Value.Trim();
                    if(a.Attribute(key) is XAttribute v)return v.Value;
                }
                return fallback;
            }
            double N(string key)=>Attr(key)==""?0:double.Parse(Attr(key).Replace("px",""),Inv);
            if(Style("display","")=="none"||Style("visibility","")=="hidden")continue;
            if(Style("clip-path","")!=""||Style("mask","")!="")throw new FormatException("Expand clipping paths and masks first.");
            Geometry g;
            switch(node.Name.LocalName){
                case "g":continue;
                case "path":g=Geometry.Parse((Style("fill-rule","nonzero")=="evenodd"?"F0 ":"F1 ")+Attr("d"));break;
                case "rect":g=Box(N("x"),N("y"),N("width"),N("height"),N("rx"));break;
                case "circle":g=Dot(N("cx"),N("cy"),N("r"));break;
                case "ellipse":g=new EllipseGeometry(new Point(N("cx"),N("cy")),N("rx"),N("ry"));break;
                case "polygon":g=Geometry.Parse("F1 M"+Attr("points")+" Z");break;
                default:throw new FormatException("Unsupported SVG element: "+node.Name.LocalName+". Convert to filled paths first.");
            }
            string fill=Style("fill","black");
            if(fill=="none"||Style("stroke","none")!="none")throw new FormatException("Expand strokes to filled paths before importing.");
            var c=(Color)ColorConverter.ConvertFromString(fill);
            if(c.A==0||g.Bounds.IsEmpty)continue;
            var matrix=Matrix.Identity;
            foreach(var a in node.AncestorsAndSelf())matrix.Append(SvgMatrix((string?)a.Attribute("transform")??""));
            g=g.Clone();g.Transform=new MatrixTransform(matrix);
            if(g.Bounds.Width<=0||g.Bounds.Height<=0)continue;
            bounds.Union(g.Bounds);list.Add((g,$"#{c.R:X2}{c.G:X2}{c.B:X2}"));
            if(list.Count>500)throw new FormatException("Import up to 500 filled shapes at once.");
        }
        if(list.Count==0||!(mm>0&&Math.Max(bounds.Width,bounds.Height)*mm<=2000))throw new FormatException("Use filled artwork up to 2,000 mm.");
        if(chooseDestination){
            var silhouette=new GeometryGroup{FillRule=FillRule.Nonzero};
            foreach(var shape in list)silhouette.Children.Add(shape.g);
            var path=silhouette.GetOutlinedPathGeometry().ToString(Inv);
            var title=System.IO.Path.GetFileNameWithoutExtension(file);
            if(!VectorDestination(this,title,path))return;
            if(!free){
                CommitTrace(new Piece(title,path,0,0,85,0,false,Curves:true));
                return;
            }
        }
        double s=BoardScale,k=mm/s;var center=CenterOf(bounds);
        int group=list.Count>1?parts.Select(p=>p.Group).DefaultIfEmpty().Max()+1:0;
        var added=list.Select((u,i)=>FromGeometry(MapCut(u.g,k,-center.X*k,-center.Y*k),"SVG "+(i+1),u.ink) with{Group=group}).ToArray();
        parts=parts.Concat(added).ToArray();automaticFit=true;ListParts(parts.Length-1);CommitBoard(s);
    }
}
