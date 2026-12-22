using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Text.Json;
using System.Threading.Tasks;

partial class Studio{
    void TestTraceEditor(){
        NewBlank();UpdateLayout();
        var pixels=new byte[180*180*4];
        for(int y=0;y<180;y++)for(int x=0;x<180;x++){
            int i=(y*180+x)*4;
            byte v=(x-90)*(x-90)+(y-90)*(y-90)<60*60||x>8&&x<20&&y>12&&y<25?(byte)0:(byte)255;
            pixels[i]=pixels[i+1]=pixels[i+2]=v;pixels[i+3]=255;
        }
        var recipe=new TraceSource(new Photo(180,180,pixels),130,false,false,1,new[]{new TraceStroke(false,26,new[]{new Point(14,19)})});
        var shape=recipe.Render();
        if(shape.FillContains(new Point(14,19))||!shape.FillContains(new Point(90,90)))throw new Exception("Erase");
        var restored=recipe with{Strokes=recipe.Strokes.Append(recipe.Strokes[0] with{Restore=true}).ToArray()};
        if(!restored.Render().FillContains(new Point(14,19)))throw new Exception("Restore");
        var add=new TraceStroke(false,8,new[]{new Point(90,8),new Point(90,45)},true);
        var painted=recipe with{Strokes=recipe.Strokes.Append(add).ToArray()};
        var spot=new Point(91,18);
        if(shape.FillContains(spot)||!painted.Render().FillContains(spot))throw new Exception("Brush adds ink");
        if(!(painted with{Mode=2,Isolate=true}).Render().FillContains(spot))throw new Exception("Brush survives cleanup");
        var reset=painted with{Strokes=painted.Strokes.Append(add with{Restore=true,Add=false}).ToArray()};
        if(reset.Render().FillContains(spot))throw new Exception("Restore painted background");
        recipe=painted;
        string data="";
        if(!IsVisible){Opacity=0;ShowInTaskbar=false;Show();}
        var popup=new TraceEditor(this,recipe,"Test circle",(name,path,state,save)=>{
            if(save)throw new Exception("Unexpected library save");
            data=path;
        });
        popup.ShowInTaskbar=false;popup.Opacity=0;
        popup.ContentRendered+=async (_,_)=>{
            var ok=(Button)popup.FindName("commit");
            for(int i=0;i<100&&!ok.IsEnabled;i++)await Task.Delay(40);
            if(!popup.IsVisible)return;
            var root=(FrameworkElement)popup.Content;
            root.UpdateLayout();
            var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap((int)root.ActualWidth,(int)root.ActualHeight,96,96,PixelFormats.Pbgra32);
            var visual=new DrawingVisual();
            using(var dc=visual.RenderOpen()){
                var rect=new Rect(0,0,root.ActualWidth,root.ActualHeight);
                dc.DrawRectangle(popup.Background,null,rect);
                dc.DrawRectangle(new VisualBrush(root),null,rect);
            }
            bmp.Render(visual);
            var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();
            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
            using(var output=File.Create("trace-studio.png"))encoder.Save(output);
            if(ok.IsEnabled)ok.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if(popup.IsVisible)popup.Close();
        };
        if(popup.ShowDialog()!=true||data.Length==0)throw new Exception("Trace window");
        CommitTrace(new Piece("Test circle",data,0,0,40,0,false,Curves:true,Trace:recipe));
        if(!svg!.Root!.Elements().Last().Attribute("d")!.Value.Contains("C")||!punch.IsEnabled||selected!=0)throw new Exception("Trace layer");
        LoadDesign(JsonSerializer.Deserialize<Design>(JsonSerializer.Serialize(Current()))!);
        if(!parts[0].Trace!.Render().FillContains(spot)||parts[0].Trace!.Render().FillContains(new Point(14,19)))throw new Exception("Trace source round trip");
        AddPiece("Base",Box(0,0,100,100));SelectObject(0);
        parts=parts.ToArray();parts[1]=parts[1] with{Width=130};Refresh();
        punch.IsChecked=true;Modify();
        if(!parts[0].Hole||cutShape==null||cutShape.FillContains(CenterOf(cutShape.Bounds)))throw new Exception("Trace punch");
        var dir=artDirectory;
        artDirectory=Path.Combine(AppContext.BaseDirectory,"test-art-"+Guid.NewGuid().ToString("N"));
        try{
            string key=StoreVector("Circle test",data);
            drawings.Remove(key);artCache.Remove(key);ReadVectors();
            NewBlank();category.SelectedItem=Mine;Gallery();
            if(!matches.Any(d=>d.Key==key))throw new Exception("My artwork filter");
            category.SelectedIndex=0;InsertGraphic(key,"Circle test",null);
            if(parts.Length!=1||parts[0].Trace!=null||!parts[0].Curves||svg==null)throw new Exception("Vector reuse");
            drawings.Remove(key);artCache.Remove(key);
            var shared=new PublicVector(987654321,"Test circle","artist",new[]{"roundtest"},data);
            if(!AddPublicVector(shared)||AddPublicVector(shared))throw new Exception("Duplicate community vector");
            category.SelectedItem=PublicArt;search.Text="roundtest";Gallery();
            if(matches.Single().Key!="community/987654321")throw new Exception("Community tag filter");
            NewBlank();InsertGraphic(matches.Single().Key,"Test circle",null);
            if(parts.Length!=1||!parts[0].Curves||svg==null)throw new Exception("Community vector reuse");
            drawings.Remove("community/987654321");artCache.Remove("community/987654321");
            category.SelectedIndex=0;search.Clear();Gallery();
            File.Delete(Path.Combine(artDirectory,key[5..]+".json"));Directory.Delete(artDirectory);
        }finally{artDirectory=dir;}
        NewBlank();
    }
}

