using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Xml.Linq;
using System.Windows.Shapes;
using System.Diagnostics;

partial class Studio{
    Geometry? tagCombined,tagInk;
    static Geometry TagShape(double w){
        var rect=new RectangleGeometry(new Rect(0,0,w,w*.6),w*.045,w*.045);
        var hole=new EllipseGeometry(new Point(w*.08,w*.30),w*.026,w*.026);
        return Geometry.Combine(rect,hole,GeometryCombineMode.Exclude,null);
    }
    void AddTag(XElement root,PathGeometry path,double mm){
        var (cut,pen)=TagArt(tagStyle,mm,path);
        tagInk=pen;double h=cut.Bounds.Height;
        string Data(Geometry g)=>g.ToString(Inv).Replace("F1","").Trim();
        root.SetAttributeValue("height",h.ToString(Inv)+"mm");
        root.SetAttributeValue("viewBox",FormattableString.Invariant($"0 0 {mm} {h}"));
        var layer=root.Elements().Last();
        layer.SetAttributeValue("d",Data(tagInk));layer.SetAttributeValue("id","Pen-Outlines");
        if(tagStyle!=""){layer.SetAttributeValue("fill","none");layer.SetAttributeValue("stroke",color);layer.SetAttributeValue("stroke-width","0.35");}
        layer.AddBeforeSelf(new XElement(root.Name.Namespace+"path",new XAttribute("id","Basic-Cut-Tag"),new XAttribute("d",Data(cut)),new XAttribute("fill",Plan(tagStyle).Paper),new XAttribute("fill-rule","evenodd")));
        tagCombined=new GeometryGroup{FillRule=FillRule.EvenOdd,Children={cut,tagInk}};
    }
    readonly List<(string Title,string Body,string Check)> steps=new();
    int step;
    void InitGuide(){
        make.Click+=(_,_)=>StartGuide();
        closeGuide.Click+=(_,_)=>ExitGuide();
        saveCut.Click+=(_,_)=>SaveSvg();
        nextStep.Click+=(_,_)=>{if(step+1==steps.Count)ExitGuide();else{step++;RenderStep();}};
        previousStep.Click+=(_,_)=>{step--;RenderStep();};
        heatLink.Click+=(_,_)=>Attempt(()=>Process.Start(new ProcessStartInfo("https://cricut.com/heatguide"){UseShellExecute=true}));
    }
    void ExitGuide(){editor.IsEnabled=true;guide.Visibility=Visibility.Collapsed;}
    void RenderStep(){
        if(Kit)ShowSheet();stepCount.Text=$"STEP {step+1} OF {steps.Count}";progress.Maximum=steps.Count;progress.Value=step+1;
        (stepTitle.Text,stepBody.Text,checkStep.Text)=steps[step];
        nextStep.Content=step+1==steps.Count?"Finish":"Ready   →";
        previousStep.IsEnabled=step>0;stepsScroll.ScrollToTop();
    }
    void StartGuide(){
        if(svg==null)return;
        if(Kit){StartKit();return;}
        saveCut.Content="Export SVG";matPanel.Visibility=Visibility.Visible;assemblyView.Visibility=Visibility.Collapsed;
        bool paper=free&&medium.SelectedIndex==2;
        bool tag=product==8,heat=free?medium.SelectedIndex==1:product is 0 or 4 or 7 || product<0&&(projects.SelectedIndex==6||mirror.IsChecked==true);
        bool mirrored=mirror.IsChecked==true;
        double w=Millimeters()/25.4,h=preview.Data.Bounds.Height/25.4;
        bool fits=Inside();
        bool wrongMirror=mirrored&&!heat;
        string material=tag||paper?"Medium Cardstock • 80 lb (216 gsm)":heat?"Everyday Iron-On":"Premium Vinyl • Permanent";
        string face=paper?"Finished side up":tag?"Writing surface up":heat?"Shiny clear liner down, dull side up":"Paper liner down, color up";
        string name=product>=0?items[product].Name:paper?"Paper cutout":"Decal";
        guideTitle.Text=$"Maker 4   /   {name}   /   {w:0.##} × {h:0.##} in";
        toolList.Text=$"{material}\nGreen StandardGrip • 12 × 12 in\n{face}\nA    {(tag?"Cricut Fine Point pen (0.4 mm)":"No accessory needed")}\nB    Premium Fine-Point blade in housing";
        editor.IsEnabled=false;guide.Visibility=Visibility.Visible;heatLink.Visibility=heat?Visibility.Visible:Visibility.Collapsed;
        steps.Clear();step=0;
        void Add(string title,string body,string check)=>steps.Add((title,body,check));
        DrawMat(w,h,fits,tag,heat&&!mirrored);
        saveCut.IsEnabled=fits&&!wrongMirror;
        if(!fits||wrongMirror){
            if(!fits){
                double target=Math.Floor(w*11.49/Math.Max(w,h)*100)/100;
                Add("This design won’t fit",$"The usable cut area is 11.5 × 11.5 inches. Return to your design and change the width to {target:0.##} inches or smaller. Check the height again before cutting.","Leave the mat unloaded for now.");
            }else Add("Turn off mirroring","This project should read normally. Go back and clear Mirror for iron-on.","Words should read normally.");
            RenderStep();return;
        }
        Add("Gather your supplies", (paper?$"Use 80 lb cardstock on a green mat. Your cut has {SolidCount(Rings(preview.Data))} solid pieces. If you need one piece, check for separate centers and try Keep centers attached on an inverted cut.":tag?"Use smooth, light 80 lb cardstock, a compatible Maker pen, ribbon and a 12-inch square mat. The pen will trace hollow letter outlines, then the blade will cut the edge and hole.":
            heat?"Use a cotton blank suitable for heat, Everyday Iron-On, a weeder, pressing mat and compatible heat press. Prewash the fabric without softener and dry it. Check the care label.":
            "Use regular permanent adhesive vinyl, standard transfer tape, a weeder, scraper and a clean, smooth, dry surface. This guide assumes regular vinyl on a mat.")+
            "\n\nOnly the sheet on its mat goes into the machine. Keep the finished item on your table.", "Measure the real item. The project photo shows relative placement only.");
        Add("Send the file to Design Space","Choose Export SVG below. Save it where you can find it. In Design Space on the paired PC, select Maker 4, start a new project, choose Upload and add that SVG to the canvas. Sign in and go online for upload if needed."+
            $"\n\nCheck the overall width is {w:0.##} inches. Keep the proportions locked.",tag?"Look for two layers, a light tag and darker artwork.":"Check that your design is Basic Cut.");
        if(tag)Add("Tell the pen what to draw","In Layers, ungroup if necessary. Select only the dark words and picture. Change Operation to Draw → Pen and select the matching pen. Leave the pale tag, including its hole, as Basic Cut.\n\nSelect both layers and choose Attach so the drawing stays on the tag.","If the words still say Basic Cut, stop and change them to Pen.");
        Add("Check the mat preview","Choose Make, On Mat and 12 × 12 in. "+
            (tag?"Confirm the pen art sits inside the tag on one mat. If separated, return to Canvas and Attach both layers.":
            heat?mirrored?"Leave Mirror OFF in Design Space because the export is already reversed.":"Turn Mirror ON in Design Space. The shiny liner will be underneath.":"Keep Mirror OFF.")+
            "\n\nUse the Design Space preview as the final placement. If the design moved, drag it into the upper left of the usable grid. Keep all lines over the sheet.",
            heat?"The words should look backward exactly once.":"The words should read normally.");
        Add("Set up the clamps",$"Continue and choose the setting matching your sheet, {material}. Use the machine’s prompts and test on a scrap first.\n\nWith the carriage idle, confirm the blade housing is seated in right clamp B and the latch is closed. "+
            (tag?"Open left clamp A. Leave the adapter installed. Uncap the pen, support the adapter underneath and push the pen tip down until it clicks in. Close A.":"Leave left clamp A without a tool."),"Confirm the tool prompts agree with the installed tools.");
        Add("Place the sheet on the mat",$"Remove the clear mat protector. Keep the arrow at the top. Align the sheet with the top-left corner of the sticky numbered grid, inside the border.\n\n{face}. Smooth from the center to the edges. Cover the entire preview area, including the space before the cut.","No bubbles, lifted corners or lines outside the material.");
        Add("Feed the mat straight in","Clear space in front and behind for the mat to travel. Open the machine. Hold the mat at the bottom center. Slide the top edge under both guides until it touches the rollers. Apply gentle forward pressure and press the flashing Load button.\n\nLet the rollers take over. If crooked, unload and realign.","The mat is straight and the material is flat.");
        if(tag)Add("Watch the pen pass","When Go flashes, press it once. Watch the pen outline the artwork. Keep your hands clear. The machine can move on to cutting automatically.\n\nDo not unload, shift the cardstock or remove the pen between operations.","Keep the mat loaded until both operations are complete.");
        Add(tag?"Let the blade finish":"Cut the design",tag?"The blade in B cuts the outside and string hole. Follow any on-screen prompts. Wait for Design Space to report the job complete.":"When Go flashes, press it once. Keep hands clear and let the mat travel freely. Wait until Design Space reports the cut is complete.","Wait for the unload prompt before pressing Load/Unload.");
        Add("Unload and separate", "Press Load/Unload. Turn the mat face down on a clean surface and gently curl the mat away from the sheet."+
            (paper?" Lift each piece gently with a spatula. Keep small centers on the mat until you need them.":tag?" Let the ink dry. Remove the pen when idle and recap it.":" Use the weeder to lift unwanted material and letter centers. Leave the design on its backing."),tag?"Thread ribbon through the hole and tie it to your gift.":"Check the small centers of letters like a and o.");
        if(heat)Add("Press onto the fabric","Use the Cricut Heat Guide for your exact press, base fabric and Everyday Iron-On. Follow its preheat, time, pressure and peel instructions. Place the design with the shiny liner facing up and the adhesive on the fabric. Keep hands clear of the hot plate.","Check the letters read normally before pressing.");
        else if(!tag&&!paper)Add("Transfer to your item","Cover the weeded vinyl with transfer tape and rub firmly with a scraper. Peel the paper backing away slowly. Position on the clean surface, rub from the center out, then peel the tape back at a low angle."+(product is 1 or 5?" Keep vinyl outside and away from lips and food.":""),"If a letter lifts, lay the tape back down and rub again.");
        RenderStep();
    }
    void DrawMat(double w,double h,bool fits,bool tag,bool flip){
        mat.Children.Clear();
        void At(UIElement el,double x,double y){Canvas.SetLeft(el,x);Canvas.SetTop(el,y);mat.Children.Add(el);}
        void Box(double x,double y,double width,double height,string fill)=>At(new Rectangle{Width=width,Height=height,Fill=Paint(fill)},x,y);
        void Text(string s,double x,double y)=>At(new TextBlock{Text=s,FontWeight=FontWeights.SemiBold,FontSize=12},x,y);
        Box(8,0,404,440,"#87BE89");
        Box(0,-65,420,65,"#F8F5EF");
        Box(5,-23,410,10,"#818A8D");
        foreach(int x in new[]{24,375}){Box(x,-30,21,28,"#2A3B40");Box(x+5,-30,2,28,"#647779");}
        Box(83,-61,254,55,"#D1D8D6");
        Box(90,-48,99,34,"#FFFFFF");Box(195,-48,135,34,"#FFFFFF");
        Text("A   "+(tag?"Pen":"Empty"),105,-39);Text("B   Fine-point blade",202,-39);
        Text("↑     TOP OF MAT     ↑",147,3);
        Box(30,42,360,360,"#CDDFBE");
        double sw=Math.Min(12,Math.Ceiling((w+.5)*4)/4),sh=Math.Min(12,Math.Ceiling((h+.5)*4)/4);
        if(fits)Box(30,42,sw*30,sh*30,"#FFF8E5");
        for(int i=0;i<=12;i++){
            Box(30+30*i,42,1,360,"#557AB289");Box(30,42+30*i,360,1,"#557AB289");
            Text(i.ToString(),24+i*30,23);Text(i.ToString(),11,34+i*30);
        }
        Text("12 × 12 in     •     StandardGrip",117,410);
        matNote.Text=fits?$"Suggested sheet at top left    {sw:0.##} × {sh:0.##} in or larger\nConfirm placement in Design Space before loading.":"Design exceeds the usable grid.";
        if(!fits)return;if(Kit){DrawSheet();return;}
        if(tag){
            At(new Path{Data=TagArt(tagStyle,w*30,cutShape!).Cut,Stroke=Paint("#C84B35"),StrokeThickness=1.3},37.5,49.5);
            var pen=tagInk!.Clone();pen.Transform=new ScaleTransform(30/25.4,30/25.4);
            At(new Path{Data=pen,Stroke=Paint(color),StrokeThickness=.7},37.5,49.5);
            matNote.Text+="\nRed edge and hole = blade. Inside lines = pen.";
        }else{
            var drawing=new Path{Data=preview.Data,Width=w*30,Height=h*30,Stretch=Stretch.Fill,Fill=Paint(color)};
            if(flip)drawing.RenderTransform=new ScaleTransform(-1,1,w*15,0);
            At(drawing,37.5,49.5);
        }
    }
}





