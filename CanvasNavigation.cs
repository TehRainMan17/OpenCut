using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

partial class Studio{
    record Navigation(Point Start,Point Origin,bool Auto,bool Pan,bool Extend);
    Navigation? navigation;
    readonly Rectangle marquee=new(){
        IsHitTestVisible=false,Stroke=Paint("#007B71"),StrokeThickness=1.5,
        StrokeDashArray=new DoubleCollection{4,2},Fill=new SolidColorBrush(Color.FromArgb(40,0,123,113))
    };
    void BeginNavigation(Point p,bool pan,bool extend=false){
        navigation=new(p,focus,automaticFit,pan,extend);
        board.Cursor=pan?Cursors.Hand:Cursors.Cross;
        if(pan)automaticFit=false;
    }
    void UpdateNavigation(Point p){
        if(navigation is not {} n)return;
        var delta=p-n.Start;
        if(n.Pan){
            focus=n.Origin-new Vector(Sign*delta.X/Zoom,delta.Y/Zoom);
            DrawBoard();return;
        }
        var r=new Rect(n.Start,p);
        if(!board.Children.Contains(marquee))board.Children.Add(marquee);
        Canvas.SetLeft(marquee,r.Left);Canvas.SetTop(marquee,r.Top);
        marquee.Width=r.Width;marquee.Height=r.Height;
    }
    void FinishNavigation(Point? end){
        if(navigation is not {} n)return;
        if(end is Point p)UpdateNavigation(p);
        navigation=null;board.Children.Remove(marquee);
        board.ReleaseMouseCapture();board.Cursor=Cursors.Arrow;
        if(end==null){focus=n.Origin;automaticFit=n.Auto;DrawBoard();return;}
        if(n.Pan)return;
        var area=new Rect(WorldPoint(n.Start),WorldPoint(end.Value));
        if((end.Value-n.Start).Length<4||area.Width==0||area.Height==0){
            if(!n.Extend)SelectObject(None);
            return;
        }
        var region=new RectangleGeometry(area);
        var ids=n.Extend?Picked().ToHashSet():new System.Collections.Generic.HashSet<int>();
        foreach(var obj in objects.Values){
            if(obj.Id<0||Members(obj.Id).Any(Frozen)||!area.IntersectsWith(obj.Geometry.Bounds))continue;
            if(area.Contains(obj.Geometry.Bounds)||obj.Geometry.FillContainsWithDetail(region)!=IntersectionDetail.Empty)
                ids.UnionWith(Members(obj.Id));
        }
        if(ids.Count==0&&n.Extend)return;
        SelectObject(ids.LastOrDefault(None));extra.UnionWith(ids);DrawBoard();
    }
}
