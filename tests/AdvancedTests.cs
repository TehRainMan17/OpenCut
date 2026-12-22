using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Xml.Linq;
using System.Text.Json;

partial class Studio{
    void TestAdvanced(){
        void Check(bool ok,string name){if(!ok)throw new Exception("Workshop: "+name);}
        void Click(Button button)=>button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        NewBlank();UpdateLayout();
        LoadDesign(ideas.First(i=>i.Design.Product==12).Design);
        width.Text="9";
        Check(!Inside()&&!export.IsEnabled,"unfolded card too tall");
        FitToCut();Check(Inside(),"folded card resize");NewBlank();
        InsertGraphic("heart","Heart",new Point(0,0));
        width.Text="12";
        Check(!make.IsEnabled&&!export.IsEnabled&&!mats.IsEnabled&&save.IsEnabled&&fitWarning.Visibility==Visibility.Visible,"oversize gate");
        FitToCut();Check(Inside()&&make.IsEnabled,"resize to machine");
        matW.Text="5";matH.Text="4";ApplyDimensions();
        Check(!Inside(),"small canvas");FitToCut();Check(Inside(),"fit custom canvas");
        ChangePose(p=>p with{X=p.X+35});Check(!Inside()&&!make.IsEnabled,"off sheet");Snapshot("cut-warning.png");
        FitToCut();Check(Inside(),"recenter");
        NewBlank();UpdateLayout();
        var file=Path.Combine(AppContext.BaseDirectory,"drawing-test.svg");
        try{
            File.WriteAllText(file,"""<svg xmlns="http://www.w3.org/2000/svg" width="100mm" viewBox="0 0 100 60"><g transform="translate(5 5)"><rect width="50" height="50" fill="#EE3300"/><circle cx="65" cy="25" r="25" fill="navy"/></g></svg>""");
            ImportDrawing(file);
        }finally{File.Delete(file);}
        Check(Picked().Length==2&&Math.Abs(Millimeters()-90)<.01,"import "+Millimeters());
        Check(MatFiles().Count()==2,"material count");
        void MoveFromMenu(int id,string command){
            var hit=ObjectAt(ScreenPoint(CenterOf(objects[id].Geometry.Bounds)));
            Check(hit==id,"right-click target");
            var entry=LayerOrderMenu(hit).Items.OfType<MenuItem>().Single(m=>Equals(m.Header,command));
            Check(entry.IsEnabled,command+" enabled for grouped SVG");
            entry.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        }
        MoveFromMenu(1,"Down one");
        Check(parts[1].Ink=="#EE3300"&&Picked().Length==2,"lower inside SVG group");
        MoveFromMenu(0,"Up one");
        Check(parts[0].Ink=="#EE3300"&&Picked().Length==2,"raise inside SVG group");
        foreach(var sheet in MatFiles()){
            var b=Geometry.Parse(sheet.svg.Elements().Last().Attribute("d")!.Value).Bounds;
            Check(Math.Abs(b.Left-3)<.1&&Math.Abs(b.Width-50)<.1,"mat "+b);
        }
        var old=parts[0].X;
        var point=ScreenPoint(CenterOf(objects[0].Geometry.Bounds));
        Check(BeginGesture(point),"start group drag");
        MoveGesture(point+new Vector(25,10));EndGesture(false);
        Check(parts[0].X>old&&Math.Abs(parts[1].X-parts[0].X-40/1.016)<.1,"group movement");
        Click(lockBtn);Check(Blocked,"lock");Click(lockBtn);
        Click(hideBtn);Check(objects.Count==0&&save.IsEnabled,"hide");Click(hideBtn);
        Check(objects.Count==2,"restore");
        Click(groupBtn);SelectObject(1);extra.Add(0);AlignLayers(4);
        Check(Math.Abs(objects[0].Geometry.Bounds.Top-objects[1].Geometry.Bounds.Top)<.01,"align");
        var state=Current();
        foreach(int mode in new[]{1,2,3,4,5}){
            LoadDesign(state);SelectObject(1);extra.Add(0);CombineLayers(mode);
            Check(parts.Length==(mode==5?4:mode==4?3:1)&&svg!=null,"combine "+mode);
        }
        LoadDesign(JsonSerializer.Deserialize<Design>(JsonSerializer.Serialize(state))!);
        Check(parts[0].Ink=="#EE3300"&&MatFiles().Count()==2,"color project");
        SelectObject(0);Reorder(true);Check(parts[1].Ink=="#EE3300","bring front");Reorder(false);
        SelectObject(1);extra.Add(0);DrawBoard();Snapshot("workbench.png");
        NewBlank();UpdateLayout();
        foreach(double x in new[]{-70d,15d,70d})InsertGraphic("leaf","Leaf",new Point(x,0));
        SelectObject(0);extra.Add(1);
        var originalOrder=parts.ToArray();
        Reorder(true,true);
        Check(parts.SequenceEqual(new[]{originalOrder[2],originalOrder[0],originalOrder[1]})&&Picked().SequenceEqual(new[]{1,2}),"step selection forward");
        Reorder(false,true);
        Check(parts.SequenceEqual(originalOrder)&&Picked().SequenceEqual(new[]{0,1}),"step selection backward");
        SelectObject(2);
        var before=svg!.ToString();
        var origin=ScreenPoint(new Point());
        BeginNavigation(origin,true);FinishNavigation(origin+new Vector(30,-22));
        Check((ScreenPoint(new Point())-origin-new Vector(30,-22)).Length<.001&&svg!.ToString()==before,"pan");
        BeginNavigation(ScreenPoint(new Point(30,80)),false);
        FinishNavigation(ScreenPoint(new Point(-110,-80)));
        Check(Picked().SequenceEqual(new[]{0,1}),"reverse box select");
        BeginNavigation(ScreenPoint(new Point(54,-80)),false,true);
        FinishNavigation(ScreenPoint(new Point(120,80)));
        Check(Picked().Length==3,"extend selection");
        AlignLayers(7);
        Check(Math.Abs(parts[1].X)<.01,"space evenly");
        snapGrid.IsChecked=true;SelectObject(0);
        var hit=ScreenPoint(CenterOf(objects[0].Geometry.Bounds));
        Check(BeginGesture(hit),"snap start");
        MoveGesture(hit+new Vector(13,16));EndGesture(false);
        var steps=(parts[0].X-Material().Left)*BoardScale/6.35;
        Check(Math.Abs(steps-Math.Round(steps))<.001,"snap");
        snapGrid.IsChecked=false;
        NewBlank();
        var pixels=new byte[256*256*4];
        for(int y=0;y<256;y++)for(int x=0;x<256;x++){
            double d=Math.Sqrt((x-128)*(x-128)+(y-128)*(y-128));
            if(d<100&&d>32||x==5&&y>50&&y<120)pixels[(y*256+x)*4+3]=255;
        }
        photoData=new Photo(256,256,pixels);Refresh();
        var trace=photoData.Trace(150,false);
        Check(trace.FillContains(new Point(6.5,70))&&!trace.FillContains(new Point(128,128))&&trace.FillContains(new Point(70,128)),"trace detail");
        Check(svg!.Root!.Elements().Last().Attribute("d")!.Value.Contains('C'),"SVG curves");
        Check(Math.Abs(cutShape!.Bounds.Width-Millimeters())<.01,"curve dimensions");
        foreach(int mode in new[]{0,1,2}){
            var shape=photoData.Trace(150,false,false,mode);
            Check(!shape.FillContains(new Point(128,128))&&shape.FillContains(new Point(70,128)),"smooth mode "+mode);
        }
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen()){
            dc.DrawRectangle(Brushes.White,null,new Rect(0,0,800,320));
            dc.PushClip(new RectangleGeometry(new Rect(0,0,390,320)));
            for(int y=20;y<60;y++)for(int x=60;x<110;x++)
                if(pixels[(y*256+x)*4+3]>0)dc.DrawRectangle(Paint("#20594D"),null,new Rect((x-60)*8,(y-20)*8,8,8));
            dc.Pop();dc.PushClip(new RectangleGeometry(new Rect(410,0,390,320)));
            dc.PushTransform(new MatrixTransform(8,0,0,8,410-61*8,-21*8));dc.DrawGeometry(Paint("#20594D"),null,trace);
        }
        var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap(800,320,96,96,PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var png=new System.Windows.Media.Imaging.PngBitmapEncoder();
        png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        using var stream=File.Create("trace-detail.png");png.Save(stream);
    }
}










