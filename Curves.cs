using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;

partial class Studio{
    // Bake the transform into all control points so SVG path data retains cubic curves.
    static PathGeometry CurvePath(Geometry geometry,Matrix matrix){
        var result=PathGeometry.CreateFromGeometry(geometry).Clone();
        result.Transform=Transform.Identity;
        foreach(var f in result.Figures){
            f.StartPoint=matrix.Transform(f.StartPoint);
            foreach(var segment in f.Segments){
                switch(segment){
                    case BezierSegment b:
                        b.Point1=matrix.Transform(b.Point1);b.Point2=matrix.Transform(b.Point2);b.Point3=matrix.Transform(b.Point3);break;
                    case LineSegment line:line.Point=matrix.Transform(line.Point);break;
                    case PolyBezierSegment bez:Map(bez.Points);break;
                    case PolyLineSegment lines:Map(lines.Points);break;
                    default:throw new InvalidOperationException("Unexpected photo trace segment.");
                }
            }
        }
        void Map(PointCollection points){for(int i=0;i<points.Count;i++)points[i]=matrix.Transform(points[i]);}
        return result;
    }
}
