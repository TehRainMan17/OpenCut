using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading.Tasks;
using System.Windows.Threading;
using System.Globalization;

record TraceStroke(bool Restore,double Diameter,Point[] Points,bool Add=false);
record TraceSource(Photo Image,int Level,bool Light,bool Isolate,int Mode,TraceStroke[] Strokes){
    public Geometry Render(){
        int w=Image.Width,h=Image.Height;
        if(w<1||h<1||w>1536||h>1536||Image.Pixels.Length!=w*h*4)throw new FormatException("Invalid source image.");
        int stride=w+2;
        var edits=new sbyte[stride*(h+2)];
        foreach(var stroke in Strokes){
            double r=stroke.Diameter/2;
            void Dab(Point c){
                for(int y=Math.Max(0,(int)(c.Y-r));y<Math.Min(h,c.Y+r);y++)
                for(int x=Math.Max(0,(int)(c.X-r));x<Math.Min(w,c.X+r);x++){
                    if((new Point(x+.5,y+.5)-c).LengthSquared>r*r)continue;
                    edits[(y+1)*stride+x+1]=stroke.Restore?(sbyte)0:stroke.Add?(sbyte)1:(sbyte)-1;
                }
            }
            if(stroke.Points.Length==0)continue;
            var prev=stroke.Points[0];Dab(prev);
            foreach(var p in stroke.Points.Skip(1)){
                var v=p-prev;int steps=(int)Math.Ceiling(v.Length/Math.Max(.5,r*.45));
                for(int i=1;i<=steps;i++)Dab(prev+v*((double)i/steps));
                prev=p;
            }
        }
        var result=Image.Contours(Level,Light,Isolate,Mode,edits);
        result.Freeze();return result;
    }
}

partial class TraceEditor:Window{
    readonly List<TraceStroke> edits;
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(180)};
    readonly Photo source;
    readonly Action<string,string,TraceSource,bool> accept;
    TraceSource? ready;
    double zoom=1;
    int revision;
    bool running,closed;
    internal TraceEditor(Studio studio,TraceSource initial,string name,Action<string,string,TraceSource,bool> done){
        InitializeComponent();Owner=studio;Resources=studio.Resources;accept=done;
        Width=Math.Min(Width,SystemParameters.WorkArea.Width);Height=Math.Min(Height,SystemParameters.WorkArea.Height);
        source=initial.Image;edits=initial.Strokes.ToList();
        int w=source.Width,h=source.Height;
        stage.Width=original.Width=w;stage.Height=original.Height=h;
        original.Source=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,source.Pixels,w*4);
        dimensions.Text=$"{w} × {h} pixels";
        titleBox.Text=name;level.Value=initial.Level;mode.SelectedIndex=initial.Mode;
        isolate.IsChecked=initial.Isolate;light.IsChecked=initial.Light;
        brush.Value=Math.Clamp(Math.Max(w,h)/50d,2,50);

        save.Checked+=(_,_)=>{titleBox.Focus();titleBox.SelectAll();Validate();};
        save.Unchecked+=(_,_)=>{Validate();};
        titleBox.TextChanged+=(_,_)=>Validate();
        auto.Click+=(_,_)=>level.Value=source.AutoThreshold();
        level.ValueChanged+=(_,_)=>Schedule();mode.SelectionChanged+=(_,_)=>Schedule();
        isolate.Click+=(_,_)=>Schedule();light.Click+=(_,_)=>Schedule();
        view.SelectionChanged+=(_,_)=>ShowView();
        undo.Click+=(_,_)=>{if(edits.Count>0)edits.RemoveAt(edits.Count-1);Schedule();};
        clear.Click+=(_,_)=>{edits.Clear();Schedule();};
        brush.ValueChanged+=(_,_)=>BrushSize();
        stage.MouseMove+=(_,e)=>{
            var p=e.GetPosition(stage);ring.Visibility=view.SelectedIndex==1?Visibility.Hidden:Visibility.Visible;
            Canvas.SetLeft(ring,p.X-brush.Value/2);Canvas.SetTop(ring,p.Y-brush.Value/2);
            if(stage.IsMouseCaptured)trail.Points.Add(p);
        };
        stage.MouseLeave+=(_,_)=>ring.Visibility=Visibility.Hidden;
        stage.MouseLeftButtonDown+=(_,e)=>{
            if(view.SelectedIndex==1)return;
            stage.CaptureMouse();trail.Stroke=erase.IsChecked==true?Brushes.Coral:paintInk.IsChecked==true?vector.Fill:Brushes.SkyBlue;
            trail.StrokeThickness=brush.Value;trail.Points.Add(e.GetPosition(stage));commit.IsEnabled=false;
        };
        stage.MouseLeftButtonUp+=(_,e)=>{
            if(!stage.IsMouseCaptured||trail.Points.Count==0)return;
            trail.Points.Add(e.GetPosition(stage));
            edits.Add(new(restore.IsChecked==true,brush.Value,trail.Points.ToArray(),paintInk.IsChecked==true));
            stage.ReleaseMouseCapture();Schedule();
        };
        stage.LostMouseCapture+=(_,_)=>{trail.Points.Clear();Validate();};
        plus.Click+=(_,_)=>Scale(zoom*1.5);minus.Click+=(_,_)=>Scale(zoom/1.5);fit.Click+=(_,_)=>Scale(1);
        scroll.SizeChanged+=(_,_)=>Scale(zoom);
        timer.Tick+=async (_,_)=>{timer.Stop();await Preview();};
        Closed+=(_,_)=>{closed=true;timer.Stop();};
        commit.Click+=(_,_)=>{
            if(ready==null||!commit.IsEnabled)return;
            try{
                var path=PathGeometry.CreateFromGeometry(vector.Data).ToString(CultureInfo.InvariantCulture);
                if(publishVector.IsChecked==true&&!studio.VectorDestination(this,titleBox.Text.Trim(),path,true))return;
                accept(titleBox.Text.Trim(),path,ready,save.IsChecked==true);
                DialogResult=true;
            }catch(Exception ex){message.Text=ex.Message;}
        };
        ShowView();Schedule();
    }
    void BrushSize(){
        brushLabel.Text=$"Brush size   {brush.Value:0} px";
        ring.Width=ring.Height=brush.Value;ring.StrokeThickness=1.5*stage.Width/Math.Max(1,double.IsNaN(zoomBox.Width)?stage.Width:zoomBox.Width);
    }
    void Scale(double amount){
        zoom=Math.Clamp(amount,1,16);
        double k=zoom*Math.Max(.01,Math.Min((scroll.ActualWidth-20)/stage.Width,(scroll.ActualHeight-20)/stage.Height));
        zoomBox.Width=stage.Width*k;zoomBox.Height=stage.Height*k;
        zoomLabel.Text=$"{zoom:0.#}×";BrushSize();
    }
    void ShowView(){
        original.Opacity=view.SelectedIndex==0?0:view.SelectedIndex==1?1:.52;
        vector.Opacity=view.SelectedIndex==1?0:view.SelectedIndex==0?1:.78;
        stage.Cursor=view.SelectedIndex==1?System.Windows.Input.Cursors.Arrow:System.Windows.Input.Cursors.Cross;
    }
    void Validate(){
        commit.IsEnabled=ready!=null&&(save.IsChecked!=true||!string.IsNullOrWhiteSpace(titleBox.Text));
        if(ready!=null)message.Text=!commit.IsEnabled?"Enter a title for My artwork.":"Brush adds ink. Restore returns the area to its original trace.";
    }
    void Schedule(){
        revision++;ready=null;Validate();timer.Stop();timer.Start();
        undo.IsEnabled=clear.IsEnabled=edits.Count>0;
        light.IsEnabled=isolate.IsChecked!=true;
        contrast.Text=$"Threshold   {level.Value:0}";message.Text="Tracing…";
    }
    async Task Preview(){
        if(running){timer.Start();return;}
        running=true;int version=revision;
        var state=new TraceSource(source,(int)level.Value,light.IsChecked==true,isolate.IsChecked==true,mode.SelectedIndex,edits.ToArray());
        try{
            var g=await Task.Run(state.Render);
            if(closed||version!=revision)return;
            vector.Data=g;Canvas.SetLeft(vector,-1);Canvas.SetTop(vector,-1);
            if(g.Bounds.IsEmpty||g.Bounds.Width<=0||g.Bounds.Height<=0)message.Text="No visible shapes. Adjust the threshold or restore a stroke.";
            else ready=state;
            Validate();
        }catch(Exception ex){if(version==revision)message.Text=ex.Message;}
        finally{running=false;}
    }
}

