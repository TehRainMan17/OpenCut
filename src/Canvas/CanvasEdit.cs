using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

partial class Studio{
    const int ArtId=-2,TextId=-1,None=-3;
    record Pose(double X=0,double Y=0,double Scale=1,double Angle=0,bool FlipX=false,bool FlipY=false,int? Stack=null,string? Ink=null);
    record BoardItem(int Id,Geometry Raw,Pose Pose,Geometry Geometry);
    record Gesture(BoardItem Original,Point Start,int Grip,Rect Bounds,double PhysicalScale);
    readonly Dictionary<int,BoardItem> objects=new();
    readonly Dictionary<int,Point> grips=new();
    Pose artPose=new(),textPose=new();
    Gesture? drag;
    int selected=ArtId;
    Rect cutBounds=Rect.Empty;
    Geometry? cutShape;
    double span;
    Point focus;
    bool automaticFit=true;
    int previousFinish=1;
    double Sign=>mirror.IsChecked==true?-1:1;
    double Zoom=>Math.Max(.001,Math.Min(board.ActualWidth,board.ActualHeight)/Math.Max(1,span));
    Point ScreenPoint(Point p)=>new(board.ActualWidth/2+Sign*(p.X-focus.X)*Zoom,board.ActualHeight/2+(p.Y-focus.Y)*Zoom);
    Point WorldPoint(Point p)=>new(focus.X+Sign*(p.X-board.ActualWidth/2)/Zoom,focus.Y+(p.Y-board.ActualHeight/2)/Zoom);
    static Point CenterOf(Rect b)=>new(b.X+b.Width/2,b.Y+b.Height/2);
    static Point Corner(Rect b,int n)=>new(n==1||n==4?b.Left:b.Right,n<=2?b.Top:b.Bottom);
    void RestoreBoard(Design d){
        artPose=d.ArtPose??new();textPose=d.TextPose??new();
        selected=d.Icon!=""||d.Image!=null||d.Vector!=null?ArtId:d.Words!=""?TextId:(d.Pieces?.Length??0)-1;
        previousFinish=1;automaticFit=true;span=0;focus=new();
    }
    static Geometry TransformArt(Geometry geometry,Pose pose){
        var c=CenterOf(geometry.Bounds);
        var matrix=Matrix.Identity;
        matrix.Translate(-c.X,-c.Y);
        matrix.Scale((pose.FlipX?-1:1)*pose.Scale,(pose.FlipY?-1:1)*pose.Scale);
        matrix.Rotate(pose.Angle);
        matrix.Translate(c.X+pose.X,c.Y+pose.Y);
        var result=geometry.Clone();result.Transform=new MatrixTransform(matrix);
        return result;
    }
    void AddObject(int id,Geometry raw,Pose pose)=>objects[id]=new(id,raw,pose,TransformArt(raw,pose));
    void CaptureSource(int id,Geometry raw)=>AddObject(id,raw,id==ArtId?artPose:textPose);
    Geometry? LiveArtwork(){
        Geometry? live=null;
        foreach(var item in objects.Values.Where(x=>x.Id<0)){
            if(live==null)live=item.Geometry;
            else if(live.Bounds.IntersectsWith(item.Geometry.Bounds))live=Join(live,item.Geometry);
            else live=new GeometryGroup{FillRule=FillRule.Nonzero,Children={live,item.Geometry}};
        }
        return live;
    }
    void FreezePiece(string name,Geometry g,string key,double offset){
        var bounds=g.Bounds;var center=CenterOf(bounds);
        var flatPath=g.GetFlattenedPathGeometry(.008,ToleranceType.Absolute);
        parts=parts.Append(new Piece(name,flatPath.ToString(Inv),center.X+offset,center.Y+offset,bounds.Width,0,false,key)).ToArray();
        selected=parts.Length-1;ListParts(selected);
    }
    void SelectObject(int id){
        extra.Clear();selected=id;
        if(id>=0&&id<parts.Length)pieces.SelectedIndex=id;
        DrawBoard();
    }
    void SetPose(int id,Pose value){
        if(id==ArtId)artPose=value;
        else if(id==TextId)textPose=value;
        else if(id>=0&&id<parts.Length){
            parts=parts.ToArray();
            parts[id]=parts[id] with {X=value.X,Y=value.Y,Width=value.Scale*100,Rotation=value.Angle,FlipX=value.FlipX,FlipY=value.FlipY};
            SelectPart();
        }
    }
    void InitBoard(){
        board.SizeChanged+=(_,_)=>DrawBoard();
        board.MouseDown+=(_,e)=>{
            if(e.ChangedButton!=MouseButton.Middle||navigation!=null||drag!=null||span<=0)return;
            board.Focus();BeginNavigation(e.GetPosition(board),true);
            if(!board.CaptureMouse())FinishNavigation(null);
            e.Handled=true;
        };
        board.MouseUp+=(_,e)=>{
            if(e.ChangedButton==MouseButton.Middle&&navigation?.Pan==true){
                FinishNavigation(e.GetPosition(board));e.Handled=true;
            }
        };
        board.MouseLeftButtonDown+=(_,e)=>{
            if(navigation!=null)return;
            board.Focus();var p=e.GetPosition(board);
            if(GripAt(p)==0&&ObjectAt(p)==None){
                BeginNavigation(p,false,(Keyboard.Modifiers&(ModifierKeys.Shift|ModifierKeys.Control))!=0);
                if(!board.CaptureMouse())FinishNavigation(null);
                e.Handled=true;
            }else if(BeginGesture(p)){board.CaptureMouse();e.Handled=true;}
        };
        board.MouseMove+=(_,e)=>{
            var p=e.GetPosition(board);
            if(navigation!=null){UpdateNavigation(p);return;}
            if(drag!=null){MoveGesture(p);return;}
            int hit=GripAt(p);
            board.Cursor=hit==5?Cursors.Hand:hit>0?(hit is 1 or 3?Cursors.SizeNWSE:Cursors.SizeNESW):ObjectAt(p)!=None?Cursors.SizeAll:Cursors.Arrow;
        };
        board.MouseLeftButtonUp+=(_,e)=>{
            if(navigation?.Pan==false){FinishNavigation(e.GetPosition(board));e.Handled=true;return;}
            if(drag==null)return;
            MoveGesture(e.GetPosition(board));EndGesture(false);e.Handled=true;
        };
        board.LostMouseCapture+=(_,_)=>{FinishNavigation(null);if(drag!=null)EndGesture(true);};
        board.KeyDown+=(_,e)=>{
            if(navigation!=null){if(e.Key==Key.Escape)FinishNavigation(null);e.Handled=true;return;}
            if(e.Key==Key.Escape){if(drag!=null)EndGesture(true);else SelectObject(None);e.Handled=true;return;}
            if(drag!=null)return;
            if(e.Key==Key.A&&Keyboard.Modifiers.HasFlag(ModifierKeys.Control)){
                var all=objects.Keys.Where(i=>i>=0&&!Frozen(i)).ToArray();
                SelectObject(all.LastOrDefault(None));extra.UnionWith(all);DrawBoard();e.Handled=true;return;
            }
            if(e.Key==Key.Delete){DeleteObject();e.Handled=true;return;}
            if(e.Key is Key.Left or Key.Right or Key.Up or Key.Down){
                double unit=Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)?5:1;
                ChangePose(p=>p with {X=p.X+Sign*unit*(e.Key==Key.Left?-1:e.Key==Key.Right?1:0),Y=p.Y+unit*(e.Key==Key.Up?-1:e.Key==Key.Down?1:0)});
                e.Handled=true;
            }
        };
        flipH.Click+=(_,_)=>ChangePose(p=>p with{FlipX=!p.FlipX,Angle=-p.Angle});
        flipV.Click+=(_,_)=>ChangePose(p=>p with{FlipY=!p.FlipY,Angle=-p.Angle});
        negative.Click+=(_,_)=>{
            if(finish.SelectedIndex is 2 or 3)finish.SelectedIndex=previousFinish;
            else{previousFinish=finish.SelectedIndex;finish.SelectedIndex=2;}
        };
        fitArt.Click+=(_,_)=>{automaticFit=true;DrawBoard();};
        dropArt.Click+=(_,_)=>DeleteObject();
        copyArt.Click+=(_,_)=>{
            if(!objects.TryGetValue(selected,out var item)||Blocked)return;
            if(selected>=0){
                var p=parts[selected];InsertLayer(p,new Point(p.X+14,p.Y+14));return;
            }
            var key=selected==ArtId?icon:selected==TextId?"":parts[selected].Source;
            var label=selected==ArtId?"Art":selected==TextId?words.Text:parts[selected].Name;
            var physical=ScaleBefore();
            FreezePiece(label+" copy",item.Geometry,key,14);CommitBoard(physical);
        };
        words.GotKeyboardFocus+=(_,_)=>{if(objects.ContainsKey(TextId))SelectObject(TextId);};
        words.TextChanged+=(_,_)=>{if(!busy&&objects.ContainsKey(TextId))SelectObject(TextId);};
        board.MouseWheel+=(_,e)=>{
            if(navigation!=null||drag!=null)return;
            var anchor=e.GetPosition(board);var before=WorldPoint(anchor);
            automaticFit=false;span=Math.Clamp(span*Math.Pow(1.15,-e.Delta/120d),4,5000);
            focus+=before-WorldPoint(anchor);DrawBoard();e.Handled=true;
        };
    }
    void DeleteObject(){
        if(Blocked||!objects.ContainsKey(selected))return;
        if(selected>=0){
            var ids=Picked();double s=BoardScale;
            parts=parts.Where((_,i)=>!ids.Contains(i)).ToArray();extra.Clear();
            selected=parts.Length-1;ListParts(selected);CommitBoard(s);return;
        }
        double physical=ScaleBefore();
        busy=true;
        try{
            if(selected==ArtId){Pick("");artPose=new();}
            else if(selected==TextId){words.Clear();textPose=new();}
            else{parts=parts.Where((p,i)=>i!=selected).ToArray();ListParts(parts.Length-1);}
            selected=ArtId;
        }finally{busy=false;}
        CommitBoard(physical);
    }
    double ScaleBefore()=>product>=8||cutBounds.IsEmpty?0:Millimeters()/cutBounds.Width;
    void ChangePose(Func<Pose,Pose> change){
        if(Blocked||!objects.TryGetValue(selected,out var obj))return;
        if(Picked().Length>1){
            var ids=Picked();var center=CenterOf(BoundsOf(ids));var scale=BoardScale;
            foreach(int i in ids){
                var o=objects[i];var p=o.Pose;var q=change(p);var v=CenterOf(o.Geometry.Bounds)-center;
                SetPose(i,q with{X=q.X-(p.FlipX!=q.FlipX?2*v.X:0),Y=q.Y-(p.FlipY!=q.FlipY?2*v.Y:0)});
            }
            CommitBoard(scale);return;
        }
        double physical=ScaleBefore();
        automaticFit=false;SetPose(selected,change(obj.Pose));CommitBoard(physical);
    }
    void CommitBoard(double scale){
        var before=replaying;
        replaying=true;
        try{
            Refresh();
            if(scale>0&&!cutBounds.IsEmpty){
                double target=Math.Clamp(cutBounds.Width*scale,1,2000);
                if(Math.Abs(target-Millimeters())>.0005)
                    width.Text=(target/(units.SelectedIndex==0?25.4:1)).ToString("0.#####");
            }
        }finally{replaying=before;}
        Record();
    }
    int GripAt(Point p){
        int grip=0;double distance=11;
        foreach(var entry in grips){
            double d=(p-entry.Value).Length;if(d<distance){grip=entry.Key;distance=d;}
        }
        return grip;
    }
    int ObjectAt(Point screen){
        var p=WorldPoint(screen);
        var list=StackObjects().Reverse().Where(o=>o.Geometry.Bounds.Contains(p)).ToArray();
        return list.FirstOrDefault(o=>o.Geometry.FillContains(p))?.Id??list.FirstOrDefault()?.Id??None;
    }
    bool BeginGesture(Point point){
        var handle=GripAt(point);
        if(handle==0){
            int hit=ObjectAt(point);
            if((Keyboard.Modifiers&(ModifierKeys.Shift|ModifierKeys.Control))!=0){ChooseLayer(hit);return false;}
            if(!Picked().Contains(hit)||hit>=0&&parts[hit].Group!=0&&extra.Count==0)SelectObject(hit);
        }
        if(Blocked)return false;
        if(!objects.TryGetValue(selected,out var item))return false;
        automaticFit=false;
        moving=Picked().Select(i=>objects[i]).ToArray();
        drag=new(item,WorldPoint(point),handle,moving.Length>1?BoundsOf(Picked()):item.Geometry.Bounds,ScaleBefore());
        return true;
    }
    static Pose DragPose(Gesture d,Point point){
        var delta=point-d.Start;var pose=d.Original.Pose;
        if(d.Grip==0)return pose with{X=pose.X+delta.X,Y=pose.Y+delta.Y};
        var center=CenterOf(d.Bounds);
        if(d.Grip==5){
            if((point-center).Length<.001)return pose;
            return pose with{Angle=Math.IEEERemainder(pose.Angle+Vector.AngleBetween(d.Start-center,point-center),360)};
        }
        var anchor=Corner(d.Bounds,(d.Grip+1)%4+1);
        var diagonal=Corner(d.Bounds,d.Grip)-anchor;
        double scale=Math.Clamp(1+(delta*diagonal)/diagonal.LengthSquared,Math.Min(1,.02/pose.Scale),Math.Max(1,5/pose.Scale));
        var shift=(center-anchor)*(scale-1);
        return pose with{Scale=pose.Scale*scale,X=pose.X+shift.X,Y=pose.Y+shift.Y};
    }
    BoardItem[] moving=Array.Empty<BoardItem>();
    void MoveGesture(Point point){
        if(drag==null)return;
        var pose=DragPose(drag,WorldPoint(point));
        var item=drag.Original;
        var center=CenterOf(drag.Bounds);
        var shift=new Vector(pose.X-item.Pose.X,pose.Y-item.Pose.Y);
        if(free&&drag.Grip==0&&snapGrid.IsChecked==true&&shift.Length>.0001){
            var step=(MatUnit==1?5:6.35)/BoardScale;
            var v=center+shift-Material().TopLeft;
            shift+=new Vector(Math.Round(v.X/step)*step-v.X,Math.Round(v.Y/step)*step-v.Y);
            pose=pose with{X=item.Pose.X+shift.X,Y=item.Pose.Y+shift.Y};
        }
        if(moving.Length>1){
            var m=Matrix.Identity;double ratio=pose.Scale/item.Pose.Scale,angle=pose.Angle-item.Pose.Angle;
            m.Scale(ratio,ratio);m.Rotate(angle);
            foreach(var o in moving){
                var v=new Point(o.Pose.X,o.Pose.Y)-center;
                var c=center+m.Transform(v)+shift;
                AddObject(o.Id,o.Raw,o.Pose with{X=c.X,Y=c.Y,Scale=o.Pose.Scale*ratio,Angle=o.Pose.Angle+angle});
            }
        }else AddObject(item.Id,item.Raw,pose);
        DrawBoard();
    }
    void EndGesture(bool cancel){
        if(drag==null)return;
        var d=drag;drag=null;
        board.ReleaseMouseCapture();
        var item=objects[d.Original.Id];
        if(cancel||item.Pose==d.Original.Pose){objects[item.Id]=d.Original;foreach(var o in moving)objects[o.Id]=o;DrawBoard();return;}
        if(moving.Length>1){foreach(var o in moving)SetPose(o.Id,objects[o.Id].Pose);}else SetPose(item.Id,item.Pose);CommitBoard(d.PhysicalScale);
    }
    void DrawBoard(){
        if(busy||board==null)return;
        board.Children.Clear();grips.Clear();
        var active=objects.GetValueOrDefault(selected);
        if(active==null&&!Frozen(selected)&&selected!=None&&objects.Count>0){active=objects.Values.Last();selected=active.Id;}
        flipH.IsEnabled=flipV.IsEnabled=dropArt.IsEnabled=copyArt.IsEnabled=active!=null&&!Blocked;copyArt.IsEnabled&=Picked().Length<=1;
        negative.IsEnabled=objects.Count>0;
        negative.Content=finish.SelectedIndex is 2 or 3?"◑ Restore":"◐ Invert";
        if(drag==null&&navigation==null)SyncLayers();
        centerLayer.IsEnabled=active!=null&&!Blocked;
        board.Background=Paint(free?"#DDE7E3":"#FFFFFF");
        if(board.ActualWidth<=1||board.ActualHeight<=1)return;
        var extents=cutBounds;if(free||extents.IsEmpty)extents.Union(Material());
        foreach(var obj in objects.Values)extents.Union(obj.Geometry.Bounds);
        if(automaticFit||span<=0){
            span=free?Math.Max(extents.Width,extents.Height)*1.12:Math.Max(140,Math.Max(extents.Width,extents.Height)*1.44);
            focus=CenterOf(extents);
            if(extents.Left>=-span*.36&&extents.Right<=span*.36&&extents.Top>=-span*.36&&extents.Bottom<=span*.36)focus=new();
        }
        void Put(UIElement element,double x=0,double y=0){
            element.IsHitTestVisible=false;Canvas.SetLeft(element,x);Canvas.SetTop(element,y);board.Children.Add(element);
        }
        void Line(Point a,Point b,Brush brush,double stroke=1){
            Put(new Line{X1=a.X,Y1=a.Y,X2=b.X,Y2=b.Y,Stroke=brush,StrokeThickness=stroke});
        }
        var origin=ScreenPoint(new Point());
        if(free){
            var mat=Material();
            var r=new Rect(ScreenPoint(mat.TopLeft),ScreenPoint(mat.BottomRight));
            var safe=SafeArea();safe.Inflate(.001,.001);
            bool outside=!cutBounds.IsEmpty&&!safe.Contains(cutBounds);
            Put(new Rectangle{Width=r.Width,Height=r.Height,Fill=Brushes.White,Stroke=Paint(outside?"#BE492E":"#95B1A8"),StrokeThickness=2},r.Left,r.Top);
            if(drag==null&&cutShape!=null){
                info.Text=info.Text.Replace("  •  Outside canvas","");
                if(outside)info.Text+="  •  Outside canvas";
            }
        }
        double gap=free?Zoom*(matUnit.SelectedIndex==0?25.4:10)/BoardScale:Zoom*10;while(gap<16)gap*=2;
        var grid=Paint("#EDF1EE");

        var gridStart=free?new Rect(ScreenPoint(Material().TopLeft),ScreenPoint(Material().BottomRight)).TopLeft:origin;
        for(double x=gridStart.X%gap;x<board.ActualWidth;x+=gap)Line(new(x,0),new(x,board.ActualHeight),grid);
        for(double y=gridStart.Y%gap;y<board.ActualHeight;y+=gap)Line(new(0,y),new(board.ActualWidth,y),grid);
        var ink=Paint(color);var teal=Paint("#007B71");
        if(free){
            var sheet=new Rect(ScreenPoint(Material().TopLeft),ScreenPoint(Material().BottomRight));
            double step=MatUnit==1?10:1;
            while(step*MatUnit*Zoom/BoardScale<32)step*=2;
            for(int axis=0;axis<2;axis++){
                double length=axis==0?matWidth:matHeight;
                for(double n=0;n*MatUnit<length-.00001;n+=step){
                    double d=n*MatUnit*Zoom/BoardScale;
                    Put(new TextBlock{Text=n.ToString("0.#"),Foreground=teal,FontSize=10},axis==0?sheet.Left+d+2:sheet.Left-20,axis==0?sheet.Top-15:sheet.Top+d+1);
                }
            }
        }
        if(LayerInks&&drag==null){
            foreach(var u in UnitsForCut())Put(new Path{Data=u.Shape,Fill=Paint(u.Ink),RenderTransform=new ScaleTransform(Sign*Zoom,Zoom)},origin.X,origin.Y);
        }else if(drag==null&&cutShape!=null&&!cutBounds.IsEmpty){
            var pos=ScreenPoint(Sign>0?cutBounds.TopLeft:cutBounds.TopRight);
            var scale=cutBounds.Width*Zoom/cutShape.Bounds.Width;
            Put(new Path{Data=cutShape,Fill=ink,RenderTransform=new ScaleTransform(scale,scale)},pos.X,pos.Y);
        }else{
            foreach(var obj in StackObjects()){
                var g=obj.Geometry;
                Put(new Path{Data=g,Fill=obj.Id>=0&&parts[obj.Id].Hole?Paint("#CE6546"):obj.Id>=0?Paint(parts[obj.Id].Ink??color):Paint(obj.Pose.Ink??color),Opacity=obj.Id==selected?.82:.48,RenderTransform=new ScaleTransform(Sign*Zoom,Zoom)},origin.X,origin.Y);
            }
        }
        if(free){
            var safe=SafeArea();var limits=new Rect(ScreenPoint(safe.TopLeft),ScreenPoint(safe.BottomRight));
            Put(new Rectangle{Width=limits.Width,Height=limits.Height,Stroke=Paint("#7A958D"),StrokeDashArray=new DoubleCollection{4,4}},limits.Left,limits.Top);
            if(drag==null&&cutShape!=null&&!Inside()){
                var outside=new CombinedGeometry(GeometryCombineMode.Exclude,new RectangleGeometry(new Rect(0,0,board.ActualWidth,board.ActualHeight)),new RectangleGeometry(limits));
                var top=ScreenPoint(Sign>0?cutBounds.TopLeft:cutBounds.TopRight);
                var zoom=Zoom*cutBounds.Width/cutShape.Bounds.Width;
                var layer=new Canvas{Clip=outside};
                var spill=new Path{Data=cutShape,Fill=Paint("#E03B25"),RenderTransform=new ScaleTransform(zoom,zoom)};
                Canvas.SetLeft(spill,top.X);Canvas.SetTop(spill,top.Y);layer.Children.Add(spill);Put(layer);
            }
        }
        if(active==null||Blocked)return;
        var bounds=Picked().Length>1?BoundsOf(Picked()):active.Geometry.Bounds;
        var rect=new Rect(ScreenPoint(bounds.TopLeft),ScreenPoint(bounds.BottomRight));
        var frame=new Rectangle{Width=rect.Width,Height=rect.Height,Stroke=teal,StrokeThickness=1.5};
        Put(frame,rect.X,rect.Y);
        for(int i=1;i<=4;i++){
            var p=ScreenPoint(Corner(bounds,i));grips[i]=p;
            Put(new Rectangle{Width=13,Height=13,RadiusX=3,RadiusY=3,Stroke=teal,StrokeThickness=2,Fill=Brushes.White},p.X-6.5,p.Y-6.5);
        }
        double middle=rect.Left+rect.Width/2;
        bool below=rect.Top<36;var edge=below?rect.Bottom:rect.Top;
        var knob=new Point(middle,edge+(below?24:-24));
        grips[5]=knob;Line(new(middle,edge),knob,teal,1.5);
        Put(new Ellipse{Width=19,Height=19,Stroke=teal,StrokeThickness=2,Fill=Brushes.White},knob.X-9.5,knob.Y-9.5);
        Put(new TextBlock{Text="↻",Foreground=teal,FontSize=14,FontWeight=FontWeights.Bold},knob.X-6,knob.Y-10);
        if(drag!=null){
            var sizeText=drag.Grip==5?$"{active.Pose.Angle:0}°":drag.PhysicalScale>0?$"{bounds.Width*drag.PhysicalScale/25.4:0.##} × {bounds.Height*drag.PhysicalScale/25.4:0.##} in":"Position artwork";
            Put(new Border{Background=teal,CornerRadius=new CornerRadius(6),Padding=new Thickness(8,4,8,4),Child=new TextBlock{Text=sizeText,Foreground=Brushes.White,FontSize=13}},6,6);
        }
    }
}
