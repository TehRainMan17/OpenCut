using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

partial class Studio{
    record CutUnit(string Ink,Geometry Shape,int Group);
    bool LayerInks=>finish.SelectedIndex<=1&&(parts.Any(p=>!p.Hidden&&p.Ink!=null)||objects.Values.Any(o=>o.Id<0&&o.Pose.Ink!=null));
    bool MultiInk=>product<8&&LayerInks;
    int[] StackIds(){
        var list=Enumerable.Range(0,parts.Length).ToList();
        var sources=objects.Values.Where(o=>o.Id<0).Select((o,i)=>(o.Id,index:o.Pose.Stack??i));
        foreach(var source in sources.OrderBy(s=>s.index))
            list.Insert(Math.Clamp(source.index,0,list.Count),source.Id);
        return list.ToArray();
    }
    IEnumerable<BoardItem> StackObjects()=>StackIds().Where(objects.ContainsKey).Select(i=>objects[i]);
    IEnumerable<CutUnit> UnitsForCut(){
        var holes=objects.Values.Where(o=>o.Id>=0&&parts[o.Id].Hole).ToArray();
        foreach(var o in StackObjects()){
            Piece? p=o.Id>=0?parts[o.Id]:null;
            if(p?.Hole==true)continue;
            var g=o.Geometry;
            foreach(var hole in holes)if(g.Bounds.IntersectsWith(hole.Geometry.Bounds))g=Minus(g,hole.Geometry);
            if(!g.Bounds.IsEmpty)yield return new(p?.Ink??o.Pose.Ink??color,g,p?.Group??0);
        }
    }
    static PathGeometry MapCut(Geometry g,double s,double x,double y,bool flip=false){
        var path=g.GetFlattenedPathGeometry(.008,ToleranceType.Absolute).Clone();
        var m=path.Transform?.Value??Matrix.Identity;m.Scale(flip?-s:s,s);m.Translate(x,y);path.Transform=new MatrixTransform(m);
        return path.GetFlattenedPathGeometry(.008,ToleranceType.Absolute);
    }
    static XElement CutPath(XNamespace ns,Geometry path,string ink)=>new(ns+"path",
        new XAttribute("fill",ink),new XAttribute("fill-rule",path is PathGeometry pg&&pg.FillRule==FillRule.EvenOdd?"evenodd":"nonzero"),
        new XAttribute("d",path.ToString(Inv).Replace("F1","").Trim()));
    void ColorExport(XElement root){
        root.Elements().Where(e=>e.Name.LocalName=="path").Remove();
        double s=Millimeters()/cutBounds.Width;
        foreach(var u in UnitsForCut()){
            var g=MapCut(u.Shape,s,(Sign<0?cutBounds.Right:-cutBounds.Left)*s,-cutBounds.Top*s,Sign<0);
            root.Add(CutPath(root.Name.Namespace,g,u.Ink));
        }
    }
    IEnumerable<(string name,XElement svg)> MatFiles(){
        XNamespace ns="http://www.w3.org/2000/svg";
        double s=BoardScale;
        double matWidth=UsableW,matHeight=UsableH;
        var units=finish.SelectedIndex>=2?new[]{new CutUnit(color,cutShape!,0)}:UnitsForCut().ToArray();
        if(finish.SelectedIndex>=2)s=1;
        int page=0;
        foreach(var material in units.GroupBy(u=>u.Ink)){
            var shapes=material.Select((u,i)=>(u,key:u.Group==0?-i-1:u.Group))
                .GroupBy(a=>a.key).Select(group=>group.Select(a=>a.u.Shape).Aggregate(Join))
                .OrderByDescending(g=>g.Bounds.Height).ToArray();
            double margin=Math.Max(0,Math.Min(3,shapes.Min(g=>Math.Min(matWidth-g.Bounds.Width*s,matHeight-g.Bounds.Height*s))/2));
            double x=margin,y=margin,row=0;
            XElement Sheet()=>new(ns+"svg",new XAttribute("width",matWidth.ToString(Inv)+"mm"),
                new XAttribute("height",matHeight.ToString(Inv)+"mm"),new XAttribute("viewBox",FormattableString.Invariant($"0 0 {matWidth} {matHeight}")),new XElement(ns+"metadata",Credit()));
            var sheet=Sheet();
            string Name()=>$"Mat-{++page:00}-{new string(material.Key.Where(char.IsAsciiLetterOrDigit).ToArray())}.svg";
            foreach(var shape in shapes){
                var b=shape.Bounds;double w=b.Width*s,h=b.Height*s;
                if(w>matWidth+.001||h>matHeight+.001)throw new Exception("A layer exceeds the available cut area. Reduce the finished width.");
                if(x+w>matWidth-margin+.001){x=margin;y+=row+3;row=0;}
                if(y+h>matHeight-margin+.001){yield return(Name(),sheet);sheet=Sheet();x=y=margin;row=0;}
                bool flip=Sign<0&&finish.SelectedIndex<2;
                sheet.Add(CutPath(ns,MapCut(shape,s,x+(flip?b.Right:-b.Left)*s,y-b.Top*s,flip),material.Key));
                x+=w+3;row=Math.Max(row,h);
            }
            if(sheet.Elements(ns+"path").Any())yield return(Name(),sheet);
        }
    }
    void SaveMats(){
        if(!Inside())return;var files=MatFiles().ToArray();
        var dlg=new SaveFileDialog{Filter="SVG mats|*.zip",FileName=$"OpenCut - {files.Length} mats.zip"};
        if(dlg.ShowDialog(this)!=true)return;
        using var zip=new ZipArchive(File.Create(dlg.FileName),ZipArchiveMode.Create);
        foreach(var file in files){using var stream=zip.CreateEntry(file.name).Open();file.svg.Save(stream);}
        status.Text=$"Saved {files.Length} mats";
    }
}




