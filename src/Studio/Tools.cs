using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.IO;
using System.Collections.Generic;

partial class Studio{
    record Piece(string Name,string Path,double X,double Y,double Width,double Rotation,bool Hole,string Source="",bool FlipX=false,bool FlipY=false,string? Label=null,string? Face=null,string? Ink=null,int Group=0,bool Locked=false,bool Hidden=false,string[]? Credits=null,TraceSource? Trace=null,bool Curves=false);
    Piece[] parts=Array.Empty<Piece>();
    bool free,updating;
    PathGeometry? sourceShape;
    static readonly string[] explanations={
        "Color stays. White areas are removed.",
        "Close outlines and merge overlapping areas. Separate islands can still come loose.",
        "Keep the rectangle and remove the design. Save loose letter centers for assembly.",
        "Keep the disc and remove the design. Separate centers may fall out.",
        "Add a little thickness and join touching lines. Check small holes before cutting."
    };
    void LoadTools(Design d){
        free=d.Blank;medium.SelectedIndex=Math.Clamp(d.Medium,0,2);bridges.IsChecked=d.Bridges;parts=d.Pieces??Array.Empty<Piece>();
        freeTools.Visibility=free?Visibility.Visible:Visibility.Collapsed;
        if(free){
            tip.Text="Build one piece at a time. Use Keep this art to move a picture or words and add another.";
            projects.Visibility=Visibility.Collapsed;
        }
        cutTools.Visibility=product>=8?Visibility.Collapsed:Visibility.Visible;
        scraps.Visibility=product>=8?Visibility.Collapsed:Visibility.Visible;
        finish.SelectedIndex=product>=8?0:Math.Clamp(d.Finish,0,4);
        explain.Text=explanations[finish.SelectedIndex];
        curve.Value=d.Bend;isolate.IsChecked=d.Isolate;ListParts(parts.Length-1);
    }
    void NewBlank(){
        LoadDesign(new(11,"","","Righteous",101.6,0,0,48,"#20594D",false,null,150,false,-1,1,Blank:true));
        EnterStudio();
    }
    void InitTools(){
        bridges.Click+=(_,_)=>Refresh();medium.SelectionChanged+=(_,_)=>Refresh();
        blank.Click+=(_,_)=>NewBlank();
        curve.ValueChanged+=(_,_)=>Refresh();straight.Click+=(_,_)=>curve.Value=0;
        isolate.Click+=(_,_)=>Refresh();
        autoTrace.Click+=(_,_)=>{if(photoData!=null){isolate.IsChecked=false;threshold.Value=photoData.AutoThreshold();Refresh();}};
        finish.SelectionChanged+=(_,_)=>{bridges.Visibility=finish.SelectedIndex is 2 or 3?Visibility.Visible:Visibility.Collapsed;explain.Text=explanations[finish.SelectedIndex];Refresh();};
        circle.Click+=(_,_)=>AddPiece("Circle",Dot(50,50,50));
        square.Click+=(_,_)=>AddPiece("Box",Box(0,0,100,100));
        star.Click+=(_,_)=>AddPiece("Star",Geometry.Parse("M50 0L62 35 100 36 70 59 81 96 50 74 19 96 30 59 0 36 38 35Z"));
        stamp.Click+=(_,_)=>{
            if(sourceShape==null)return;
            busy=true;
            try{
                var frozen=LiveArtwork();
                if(frozen==null)return;
                FreezePiece(words.Text.Length>0?words.Text:icon==""?"Sketch":icon,frozen,icon,0);
                words.Clear();Pick("");curve.Value=0;artPose=textPose=new();selected=parts.Length-1;
            }finally{busy=false;}
            Refresh();
        };
        pieces.SelectionChanged+=(_,_)=>{SelectPart();if(!busy&&pieces.SelectedIndex>=0){selected=pieces.SelectedIndex;DrawBoard();}};
        foreach(var slider in new[]{moveX,moveY,partSize,turn})slider.ValueChanged+=(_,_)=>Modify();
        punch.Click+=(_,_)=>Modify();
        duplicate.Click+=(_,_)=>{
            int i=pieces.SelectedIndex;if(i<0)return;
            double physical=ScaleBefore();parts=parts.Append(parts[i] with {X=Math.Min(500,parts[i].X+30)}).ToArray();
            ListParts(parts.Length-1);CommitBoard(physical);
        };
        remove.Click+=(_,_)=>{
            double physical=ScaleBefore();parts=parts.Where((_,j)=>j!=pieces.SelectedIndex).ToArray();
            ListParts(parts.Length-1);CommitBoard(physical);
        };
        help.Click+=(_,_)=>Tips();
        scraps.Click+=(_,_)=>Scrap();
    }
    void AddPiece(string label,Geometry g,bool stampArt=false){
        var path=g.GetFlattenedPathGeometry(.01,ToleranceType.Absolute);
        double physical=ScaleBefore();parts=parts.Append(new Piece(label,path.ToString(Inv),0,0,stampArt||parts.Length==0&&sourceShape==null?100:38,0,false,stampArt?icon:"")).ToArray();
        ListParts(parts.Length-1);CommitBoard(physical);
    }
    void ListParts(int select){
        var wasBusy=busy;busy=true;try{pieces.ItemsSource=parts.Select((p,i)=>$"{i+1}. {p.Name}").ToArray();
        pieceTools.Visibility=parts.Length==0?Visibility.Collapsed:Visibility.Visible;
        pieces.SelectedIndex=select;}finally{busy=wasBusy;}if(!busy){extra.Clear();selected=select;}
        SelectPart();
    }
    void SelectPart(){
        int i=pieces.SelectedIndex;if(i<0||i>=parts.Length)return;
        updating=true;
        var p=parts[i];moveX.Value=p.X;moveY.Value=p.Y;turn.Value=p.Rotation;partSize.Value=p.Width;punch.IsChecked=p.Hole;
        updating=false;
    }
    void Modify(){
        int i=pieces.SelectedIndex;
        if(updating||busy||i<0||parts[i].Locked)return;double physical=ScaleBefore();
        parts=parts.ToArray();
        parts[i]=parts[i] with {X=moveX.Value,Y=moveY.Value,Rotation=turn.Value,Width=partSize.Value,Hole=punch.IsChecked==true};CommitBoard(physical);
    }
    static Geometry BendWords(Geometry letters,double amount){
        var b=letters.Bounds;
        Point Map(Point p){
            double u=2*(p.X-b.X)/b.Width-1;
            return new Point(p.X,p.Y+u*u*b.Height*amount/60);
        }
        var g=letters.GetFlattenedPathGeometry(.25,ToleranceType.Absolute);
        var result=new StreamGeometry{FillRule=g.FillRule};
        using var writer=result.Open();
        foreach(var fig in g.Figures){
            var prev=fig.StartPoint;
            writer.BeginFigure(Map(prev),true,true);
            void Line(Point point){
                int n=Math.Max(1,(int)Math.Ceiling(Math.Abs(point.X-prev.X)*60/b.Width));
                for(int i=1;i<=n;i++)writer.LineTo(Map(prev+(point-prev)*(i/(double)n)),true,false);
                prev=point;
            }
            foreach(var segment in fig.Segments){
                if(segment is LineSegment l)Line(l.Point);
                if(segment is PolyLineSegment poly)foreach(var point in poly.Points)Line(point);
            }
            Line(fig.StartPoint);
        }
        return result;
    }
    PathGeometry? BuildCut(PathGeometry? source,double mm,out double height){
        height=0;
        int kind=finish.SelectedIndex;
        bool flip=mirror.IsChecked==true;
        Geometry? g=LiveArtwork();
        for(int i=0;i<parts.Length;i++){
            Piece p=parts[i];if(p.Hidden)continue;
            var raw=Geometry.Parse(p.Path);
            var b0=raw.Bounds;
            if(b0.IsEmpty||b0.Width<=0)continue;
            var local=p.Curves?LocalCurve(raw):Fit(raw,-50,-50*b0.Height/b0.Width,100,100*b0.Height/b0.Width);
            AddObject(i,local,new(p.X,p.Y,p.Width/100,p.Rotation,p.FlipX,p.FlipY));
        }
        foreach(var obj in objects.Values.Where(o=>o.Id>=0).OrderBy(o=>parts[o.Id].Hole)){
            if(parts[obj.Id].Hole){if(g!=null)g=Minus(g,obj.Geometry);}
            else g=g==null?obj.Geometry:Join(g,obj.Geometry);
        }
        if(g==null||g.Bounds.IsEmpty||g.Bounds.Width<.001)return null;
        bool curves=objects.Count==1&&objects.Keys.Any(i=>i==ArtId?photoData!=null||templateVector!=null:i>=0&&parts[i].Curves);
        if(kind>0&&!(kind==1&&curves))g=g.GetOutlinedPathGeometry(.008,ToleranceType.Absolute);
        if(g.Bounds.IsEmpty)return null;
        var b=g.Bounds;
        double pad=.08*b.Width;
        if(kind==2)g=Minus(Box(b.X-pad,b.Y-pad,b.Width+2*pad,b.Height+2*pad,2),g);
        if(kind==3)g=Minus(Dot(b.X+b.Width/2,b.Y+b.Height/2,Math.Sqrt(b.Width*b.Width+b.Height*b.Height)/2+pad),g);
        if(kind is 2 or 3&&bridges.IsChecked==true)g=Bridge(g,mm);
        if(kind==4)g=Join(g,g.GetWidenedPathGeometry(new Pen(Brushes.Black,b.Width*.012){LineJoin=PenLineJoin.Round}));
        b=g.Bounds;if(b.IsEmpty||b.Width<=0)return null;
        cutBounds=b;
        height=mm*b.Height/b.Width;
        if(height>2000)return null;
        var matrix=Matrix.Identity;matrix.Translate(-b.X,-b.Y);matrix.Scale(mm/b.Width,mm/b.Width);
        if(flip)matrix.ScaleAt(-1,1,mm/2,0);
        if(curves&&kind<=1){
            var transform=g.Transform.Value;transform.Append(matrix);
            return CurvePath(g,transform);
        }
        var result=g.GetFlattenedPathGeometry(.008,ToleranceType.Absolute).Clone();
        result.Transform=new MatrixTransform(matrix);
        result=result.GetFlattenedPathGeometry(.008,ToleranceType.Absolute).Clone();
        foreach(var fig in result.Figures)fig.IsClosed=true;
        return result;
    }
}
