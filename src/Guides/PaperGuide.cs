using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

partial class Studio{
    void KitPreview(){
        int i=kitSheets.SelectedIndex-1;
        if(i>=layers.Count||layers.Count==0)return;
        mock.Content=PreviewPhoto>=0&&cutShape!=null?Thumbnail():DisplayKit(layers,product,i);
        var b=layers[Math.Max(0,i)].Cut.Bounds;
        double inch=Millimeters()/2540;
        info.Text=i<0?$"{layers.Count} sheets   •   {inch*b.Width:0.##} × {inch*b.Height/(Folded(product)?2:1):0.##} in finished":
            $"{inch*b.Width:0.##} × {inch*b.Height:0.##} in   •   "+(layers[i].Pen==null?"Cut only":"Pen + cut");
    }
    readonly System.Collections.Generic.List<int> sheetAt=new();
    void StartKit(){
        steps.Clear();sheetAt.Clear();step=0;
        editor.IsEnabled=false;guide.Visibility=Visibility.Visible;
        heatLink.Visibility=Visibility.Collapsed;
        saveCut.Content="Save cut files";
        guideTitle.Text=items[product].Name+"   /   Paper workshop";
        double inch=Millimeters()/2540;
        int page=0;
        void Add(string title,string body,string check){sheetAt.Add(page);steps.Add((title,body,check));}
        double limit=1150/layers.Max(l=>Math.Max(l.Cut.Bounds.Width,l.Cut.Bounds.Height));
        limit=Math.Min(11.5,limit);
        saveCut.IsEnabled=inch*100<=limit+.000001;
        if(!saveCut.IsEnabled){
            Add("Reduce the width",$"The first piece needs more than 11.5 inches of cutting room. Use a width of {Math.Floor(limit*100)/100:0.##} inches or less.","Return to the design before loading.");RenderStep();return;
        }
        string extras=product>=32?forms[product-32].Method:product switch{
            9 or 10 or 11=>"Narrow foam tape and a deep frame that fits your square.",
            12 or 17 or >=20 and <=23=>"A ruler and a bone folder for the middle fold.",
            31=>"Ribbon or cotton cord for the two hanging holes.",
            >=24=>"A frame or backing board. Optional foam tape for depth.",
            13 or 14 or 15=>"Ribbon or twine for hanging.",
            16=>"A gift card and thin double-sided tape.",
            18=>"A trimmed photo and narrow foam tape.",
            _=>"A door handle that fits through the opening."
        };
        Add("Gather the paper and tools",$"You’ll cut {layers.Count} sheets, one at a time. Use smooth 80 lb cardstock, a green 12 × 12 in StandardGrip mat, paper glue and a black Cricut 0.4 mm pen. "+extras+
            "\n\nSuggested order (colors can change)\n"+string.Join("\n",layers.Select((s,i)=>$"{i+1}. {s.Name}   •   {ColorName(s.Fill)}")),
            product switch{16=>$"Insert measures {82*inch:0.##} × {113*inch:0.##} in. Check the gift card fits before cutting.",19=>$"Opening diameter is {66*inch:0.##} in. Check the knob first.",18=>$"Plan a photo about {86*inch:0.##} × {79*inch:0.##} in.",_=>"Check the finished size. Test intricate details on a scrap first."});
        Add("Save the numbered files","Choose Save cut files below. Pick a folder on your PC. Open the new project folder inside it. The SVGs are numbered in cutting order.\n\nOpen Design Space, select Maker 4 and start a new canvas. Sign in and connect to the internet to upload if needed.",product>=20?"Open Assembly.html for a picture of each placement. Import only the numbered SVGs.":"Import one SVG at a time so each sheet keeps its size.");
        for(int i=0;i<layers.Count;i++){
            page=i;var s=layers[i];var b=s.Cut.Bounds;bool pen=s.Pen!=null;
            Add($"Sheet {i+1}   /   {s.Name}",(i>0?"Start a fresh canvas so the previous sheet won’t cut again. ":"")+
                $"Upload {i+1:00} {s.Name}.svg. Select the whole design and check the size is {b.Width*inch:0.###} × {b.Height*inch:0.###} in. Lock proportions. "+
                (pen?"The pen artwork and paper shape should be separate layers.":"Leave the shape on Basic Cut. Keep any inner cutouts together with the outside edge."),
                pen?"Wait before choosing Make. Set up the pen first.":"Keep Mirror off.");
            if(pen)Add("Set the artwork to Pen","Ungroup if necessary. Select just the dark artwork in Layers. Change Operation to Draw → Pen. Select the matching black pen. Keep the paper shape on Basic Cut. Select both and choose Attach.","Check the preview shows the writing inside the cut shape on one mat. The pen traces outlines.");
            Add("Prepare this mat",$"Choose Make → On Mat → 12 × 12 in, Mirror off. Choose Medium Cardstock (80 lb). Match the final Design Space preview.\n\nRemove the plastic cover. Smooth the {ColorName(s.Fill)} paper face up at the upper-left sticky grid corner. Cover every cut line. Leave clear space in front and behind.","The actual Make preview decides placement. The diagram suggests a starting point.");
            Add("Check the clamps and load","With the carriage still, check the Fine-Point housing in right clamp B and close it. "+
                (pen?"Open left clamp A. Support the adapter underneath, insert the uncapped pen tip down until seated and close A.":"No pen in A for this sheet.")+
                "\n\nHold the bottom center of the mat. Slide the top edge under both guides against the rollers and press Load. If it feeds crooked, unload and try again.","Keep hands clear. Check the machine prompts before pressing Go.");
            Add(pen?"Draw, then cut":"Cut this sheet",(pen?"Press flashing Go once. The pen outlines the design and the blade cuts the shape. Keep the mat loaded between operations.":"Press flashing Go once. Wait for the blade to finish all the lines.")+
                "\n\nWhen Design Space says complete, press Load/Unload. Turn the mat face down and peel it away from the paper."+(pen?" Let ink dry and recap the pen after removing it from the idle machine.":""),$"Set the {s.Name.ToLowerInvariant()} aside flat. Keep the part shown in color.");
        }
        page=-1;
        string[] assembly=product switch{
            >=20=>new[]{Folded(product)?$"Place the long base face down. Crease across its middle at {inch*100:0.###} inches. Fold it with the hinge at the top. Arrange the pieces on the outside front.":"Place the backing flat and dry-fit the pieces in numbered order. Use the finished arrangement to check orientation and spacing.",
                AssemblyText,
                Folded(product)?"Keep glue clear of the fold. Let the front dry flat before opening the card to write inside.":"Apply a thin coat of glue to the solid areas, working from the backing to the front. Leave the finished piece flat to dry."},
            9 or 10 or 11=>new[]{"Lay the sky flat. Dry-fit the horizon above it, then the darker foreground. Keep the straight ground edges at the bottom. Confirm you can see the sky through both openings.","Put narrow foam strips behind the solid border and land of the horizon. Keep tape out of open windows. Align corners and press onto the sky. Repeat for the foreground.","Glue the caption near the lower center. Let it set flat. Fit the stack inside the deep frame without crushing the spacers."},
            12 or 17=>new[]{$"Lay the long base face down vertically. Measure {layers[0].Cut.Bounds.Height*inch/2:0.###} inches from either short end. Use a ruler and bone folder to crease straight across the middle. Fold in half.", "Turn the folded base so the crease is at the top. Center the gold panel on the outside front. Glue it down, then center the pen panel on top.",product==12?"Open from the bottom and write your note inside.":"Stand the tent with the folded edge up and spread the two bottom edges until stable."},
            13=>new[]{"Match the points at the bottom. Glue the gold inset below the two holes. Center the cream shield on top.","Thread twine through the two holes, running the middle length behind the pennant. Tie a loop and hang."},
            14=>new[]{"Align the round holes at the top and glue the gold trim to the base. Glue the name panel just below the hole. Let dry flat.","Fold ribbon in half. Push its loop through the hole and pull both ends through the loop."},
            15=>new[]{"Keep the hanger tab at the top. Glue the gold circle in the center. Position the lace face so the writing is upright and the border even.","Apply glue only behind solid paper. Keep the small openings clear. Let dry before tying ribbon through the top hole."},
            16=>new[]{"Place the back upright. Align the front along its lower edge with the notch facing up. Apply thin tape only on the bottom and two sides, leaving the top open.","Write a note on the insert. Secure your gift card to it with a removable glue dot. Slide it into the pocket so it peeks out above the notch."},
            18=>new[]{$"Trim a photo to about {86*inch:0.##} × {79*inch:0.##} inches. Lay the U-shaped spacer on the backing, opening up. Stick narrow foam tape behind the sides and bottom only.","Center the window on the spacer and glue the solid edges. Leave the top slot open. Glue the caption on the bottom border.","After drying, slide the photo in from the top. If it catches, trim the photo slightly instead of forcing the slot."},
            _=>new[]{"Match the collar hole to the hanger opening. Glue around the solid ring. Center the message panel below it.","Let it dry flat, then slip it over the knob. Keep the latch and moving parts clear."}
        };
        for(int j=0;j<assembly.Length;j++)Add($"Assemble   /   {j+1} of {assembly.Length}",assembly[j],j==assembly.Length-1?"Your project is ready. Keep the editable file for next time.":"Check alignment before moving on.");
        RenderStep();
    }
    static string ColorName(string hex)=>hex switch{"#18334A"=>"midnight navy","#EFB84C"=>"honey gold","#167674"=>"teal","#95C9B5"=>"seafoam","#FFEFCE"=>"vanilla","#B63647"=>"crimson","#E88B97"=>"blush pink","#EB713C"=>"orange","#655088"=>"violet","#FEFCF2"=>"soft white","#A49CD1"=>"lavender","#633C32"=>"chocolate","#75B9D5"=>"sky blue","#25212A"=>"charcoal","#365B39"=>"moss","#143D3B"=>"deep pine","#943A59"=>"mulberry","#22475A"=>"slate blue","#263456"=>"midnight","#222E3A"=>"charcoal","#873F3A"=>"brick","#194E59"=>"petrol","#15394A"=>"ink blue","#193C59"=>"marine","#252F43"=>"midnight blue","#302E52"=>"indigo","#F7D6C4"=>"blush","#F9D7C5"=>"peach","#387361"=>"leaf green","#87BDAC"=>"mint","#E99498"=>"rose","#BF4453"=>"coral","#ED753E"=>"tangerine","#223A56"=>"deep blue","#327F92"=>"lagoon","#A2D4D3"=>"aqua","#988BC2"=>"lilac","#CD6049"=>"clay","#FFF3DC"=>"cream","#EFBD70"=>"gold","#81ACA0"=>"sage","#20594D"=>"pine","#853448"=>"berry","#1E344D"=>"navy","#80402D"=>"rust","#332736"=>"plum","#294938"=>"forest",_=>"accent"};
    void ShowSheet(){
        int i=sheetAt[step];bool assembling=i<0;
        assemblyView.Visibility=assembling?Visibility.Visible:Visibility.Collapsed;
        matPanel.Visibility=assembling?Visibility.Collapsed:Visibility.Visible;
        if(assembling){
            assemblyView.Content=DisplayKit(layers,product);
            toolList.Text="Finished arrangement   •   "+items[product].Name;return;
        }
        var s=layers[i];var b=s.Cut.Bounds;double f=Millimeters()/2540;
        DrawMat(b.Width*f,b.Height*f,b.Width*f<=11.50001&&b.Height*f<=11.50001,s.Pen!=null,false);
        toolList.Text=$"Sheet {i+1} of {layers.Count}   •   {s.Name}   •   {ColorName(s.Fill)}\nA   {(s.Pen==null?"Empty":"Black 0.4 mm pen")}      B   Fine-Point blade\n80 lb cardstock face up   •   StandardGrip";
    }
    void DrawSheet(){
        var s=layers[sheetAt[step]];var b=s.Cut.Bounds;double f=Millimeters()*30/2540;
        void Show(Geometry shape,bool pen){
            var g=shape.Clone();g.Transform=new MatrixTransform(f,0,0,f,-b.X*f,-b.Y*f);
            var path=new Path{Data=g,Fill=pen?null:Paint(s.Fill),Stroke=pen?Brushes.Black:Paint("#863729"),StrokeThickness=.7};
            Canvas.SetLeft(path,37.5);Canvas.SetTop(path,49.5);mat.Children.Add(path);
        }
        Show(s.Cut,false);if(s.Pen!=null)Show(s.Pen,true);
    }
}








