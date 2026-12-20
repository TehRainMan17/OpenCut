using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Collections.Generic;

partial class Studio{
    // Outlined geometry winds holes in the opposite direction to material.
    record Ring(Point[] Points,double Area,Rect Bounds);
    static List<Ring> Rings(Geometry g){
        var result=new List<Ring>();
        foreach(var f in g.GetOutlinedPathGeometry(.008,ToleranceType.Absolute).GetFlattenedPathGeometry().Figures){
            var points=new List<Point>{f.StartPoint};
            foreach(var s in f.Segments){
                if(s is PolyLineSegment lines)points.AddRange(lines.Points);
                else if(s is LineSegment line)points.Add(line.Point);
            }
            points.Add(f.StartPoint);
            double a=0;var bounds=Rect.Empty;
            for(int j=1;j<points.Count;j++){
                var p=points[j-1];var q=points[j];
                a+=p.X*q.Y-p.Y*q.X;bounds.Union(p);
            }
            if(Math.Abs(a)>.0001)result.Add(new(points.ToArray(),a,bounds));
        }
        return result.OrderByDescending(r=>Math.Abs(r.Area)).ToList();
    }
    static int SolidCount(List<Ring> rings)=>rings.Count(r=>r.Area*rings[0].Area>0);
    static IEnumerable<double> Crossings(Ring r,double y){
        if(y<r.Bounds.Top||y>r.Bounds.Bottom)yield break;
        for(int i=1;i<r.Points.Length;i++){
            var p=r.Points[i-1];var q=r.Points[i];
            if((p.Y>y)==(q.Y>y))continue;
            yield return p.X+(q.X-p.X)*(y-p.Y)/(q.Y-p.Y);
        }
    }
    static Geometry Bridge(Geometry g,double mm){
        var rings=Rings(g);
        if(rings.Count<2||rings.Count>300)return g;
        double thick=g.Bounds.Width*Math.Min(.035,1.4/mm);
        var links=new GeometryGroup{FillRule=FillRule.Nonzero};
        foreach(var r in rings.Skip(1).Where(r=>r.Area*rings[0].Area>0)){
            double y=r.Bounds.Top+r.Bounds.Height*.501;
            double left=Crossings(r,y).DefaultIfEmpty(double.NaN).Min();
            if(!double.IsFinite(left))continue;
            var before=rings.SelectMany(ring=>Crossings(ring,y)).Where(x=>x<left-.0001).OrderDescending().Take(2).ToArray();
            if(before.Length!=2)continue;
            double start=before[0]-Math.Min(thick/2,(before[0]-before[1])/2);
            links.Children.Add(Box(start,y-thick/2,left-start+Math.Min(r.Bounds.Width/3,thick/2),thick));
        }
        return links.Children.Count==0?g:Join(g,links);
    }
}
