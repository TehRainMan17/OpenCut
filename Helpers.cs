using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Xml.Linq;
using Microsoft.Win32;
using InkPath=System.Windows.Shapes.Path;

partial class Studio{
    Window Dialog(string title,Panel body)=>new Window{Owner=this,Title=title,Width=565,Height=635,WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=body,Background=Background,FontFamily=FontFamily,FontSize=16,Foreground=Foreground};
    void Tips(){
        var topics=new(string name,string advice)[]{
            ("Words or layers moved","In Design Space, return to the canvas. Select the parts that must stay aligned on one mat, then choose Attach. Check Make again. Keep separate sheets separate."),
            ("The pen lines are being cut","Cancel before Go. Select just the dark artwork layer, set Operation to Draw → Pen, then Attach it to the paper shape. Leave the outside edge on Basic Cut."),
            ("My design looks backward","For iron-on, mirror exactly once. If OpenCut already shows reversed words, leave Design Space Mirror off. For ordinary outside vinyl or paper, keep both off."),
            ("The mat is crooked","Stop the job with the machine controls. Wait for movement to stop. Unload and smooth the sheet. Feed the mat under both guides, touching both rollers evenly. Never pull against moving rollers."),
            ("Paper tears or vinyl lifts","Test a small simple shape on a scrap. Check the selected material and blade. Use a clean mat with suitable grip and smooth out bubbles. For tiny details, enlarge the design or try Thicken thin lines."),
            ("It didn’t cut through","Verify the exact material setting, tool and blade housing in clamp B. Try a small scrap first. For adhesive vinyl the backing should normally stay intact."),
            ("My stencil loses letter centers","Cutting around an O leaves a loose middle. Keep the centers with transfer tape for adhesive masks. Try Keep centers attached under What should stay. Check the piece count and try a stencil font if any centers remain loose."),
            ("The photo is too noisy","Crop close before importing, use a plain background and try Find contrast. Remove plain background compares colors with the upper-left pixel. Move the slider to change tolerance. Check small islands before cutting."),
            ("How do I combine shapes?","Start blank. Pick a picture or type words. Keep this art turns it into a movable piece. Add a second shape. Put it over the first and check Cut this shape out for a hole. Color stays, white is removed. Use Undo to step back."),
            ("The machine won’t connect","OpenCut creates files. On the paired PC, choose Maker 4 in Design Space, verify Bluetooth is enabled and select the correct device. Check the USB cable if using a wired connection.")
        };
        var body=new DockPanel{Margin=new Thickness(24)};
        var title=new TextBlock{Text="What happened?",FontSize=25,Margin=new Thickness(0,0,0,16)};
        DockPanel.SetDock(title,Dock.Top);body.Children.Add(title);
        var box=new ListBox{ItemsSource=topics.Select(t=>t.name),Height=287};
        DockPanel.SetDock(box,Dock.Top);body.Children.Add(box);
        var result=new TextBlock{TextWrapping=TextWrapping.Wrap,LineHeight=24,Margin=new Thickness(0,18,0,0)};
        body.Children.Add(new ScrollViewer{Content=result,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        box.SelectionChanged+=(_,_)=>result.Text=topics[box.SelectedIndex].advice;
        box.SelectedIndex=0;Dialog("Craft help",body).ShowDialog();
    }
    static (PathGeometry? path,int count,bool rotated) Pack(Geometry shape,double widthMm,double heightMm){
        var b=shape.Bounds;
        var best=(path:(PathGeometry?)null,count:0,rotated:false);
        foreach(bool rotate in new[]{false,true}){
            double w=rotate?b.Height:b.Width,h=rotate?b.Width:b.Height;
            int cols=(int)Math.Floor((widthMm-12.7+3)/(w+3)),rows=(int)Math.Floor((heightMm-12.7+3)/(h+3));
            if(cols<1||rows<1)continue;
            int count=Math.Min(100,rows*cols);
            if(count<=best.count)continue;
            var batch=new GeometryGroup{FillRule=FillRule.Nonzero};
            for(int i=0;i<count;i++){
                var item=shape.Clone();
                var m=Matrix.Identity;m.Translate(-b.X,-b.Y);
                if(rotate){m.Rotate(90);m.Translate(b.Height,0);}
                m.Translate(i%cols*(w+3),i/cols*(h+3));
                item.Transform=new MatrixTransform(m);batch.Children.Add(item);
            }
            batch.FillRule=shape is PathGeometry pg?pg.FillRule:FillRule.Nonzero;
            best=(batch.GetFlattenedPathGeometry(.01,ToleranceType.Absolute),count,rotate);
        }
        return best;
    }
    void Scrap(){
        if(svg==null||product>=8)return;
        var panel=new DockPanel{Margin=new Thickness(22)};
        void Add(UIElement c,Dock where=Dock.Top){DockPanel.SetDock(c,where);panel.Children.Add(c);}
        Add(new TextBlock{Text="How big is the scrap?",FontSize=24});
        Add(new TextBlock{Text="Width and height in inches, up to 12 × 12. Leave the finished design size unchanged.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,10)});
        var fields=new StackPanel{Orientation=Orientation.Horizontal};
        TextBox Input(string label){
            fields.Children.Add(new Label{Content=label,VerticalAlignment=VerticalAlignment.Center});
            var input=new TextBox{Text="12",Width=85,Margin=new Thickness(8,0,18,0),Padding=new Thickness(6)};
            fields.Children.Add(input);return input;
        }
        var wide=Input("Width");var high=Input("Height");Add(fields);
        var summary=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,14,0,10)};Add(summary);
        var button=new Button{Content="Export all copies as one SVG",Padding=new Thickness(10),Background=Paint("#20594D"),Foreground=Brushes.White};
        Add(button,Dock.Bottom);
        Add(new TextBlock{Text="Place the scrap at the top left of the mat. Check the final layout and mirroring in Design Space. Allow ¼ inch around the edges and 3 mm between copies.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,12,0,12)},Dock.Bottom);
        var view=new Viewbox();Add(view);
        XDocument? batch=null;
        void Update(){
            button.IsEnabled=false;view.Child=null;
            if(!double.TryParse(wide.Text,out double w)||!double.TryParse(high.Text,out double h)||!(w>.5&&w<=12&&h>.5&&h<=12)){
                summary.Text="Use numbers larger than 0.5 and no more than 12.";return;
            }
            var (path,count,rotated)=Pack(preview.Data,w*25.4,h*25.4);
            if(path==null){summary.Text="No room. Try a larger scrap or reduce the design width.";return;}
            var canvas=new Canvas{Width=w*25.4,Height=h*25.4,Background=Brushes.White};
            var drawing=new InkPath{Data=path,Fill=Paint(color)};
            Canvas.SetLeft(drawing,6.35);Canvas.SetTop(drawing,6.35);canvas.Children.Add(drawing);view.Child=canvas;
            summary.Text=$"{count} copies   •   "+(rotated?"Quarter turn":"Upright")+"   •   Grid layout, maximum 100";
            batch=new XDocument(svg);
            var root=batch.Root!;
            root.SetAttributeValue("width",path.Bounds.Width.ToString(Inv)+"mm");
            root.SetAttributeValue("height",path.Bounds.Height.ToString(Inv)+"mm");
            root.SetAttributeValue("viewBox",FormattableString.Invariant($"0 0 {path.Bounds.Width} {path.Bounds.Height}"));
            root.Elements().Last().SetAttributeValue("d",PathData(path));
            button.IsEnabled=true;
        }
        wide.TextChanged+=(_,_)=>Update();high.TextChanged+=(_,_)=>Update();Update();
        var window=Dialog("Scrap saver",panel);
        button.Click+=(_,_)=>Attempt(()=>{
            var saveAs=new SaveFileDialog{Filter="SVG drawing|*.svg",FileName="Scrap layout.svg"};
            if(saveAs.ShowDialog(window)==true)batch!.Save(saveAs.FileName);
        });
        window.ShowDialog();
    }
}

