using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Xml.Linq;
using Microsoft.Win32;
using PathShape=System.Windows.Shapes.Path;

partial class Studio:Window {
    static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
    static readonly string folder=Path.Combine(AppContext.BaseDirectory,"Assets");
    readonly Dictionary<string,string> icons=JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(Path.Combine(folder,"icons.json")))!;
    readonly (string title,string text,string icon,string font,double inches,string hint)[] recipes={
        ("Christmas gift decal","Merry & Bright","tree","Berkshire Swash",4,"Personalize a gift box with a name or a festive greeting."),
        ("Coffee mug","Mama","mug-hot","Pacifico",3,"Measure the flat space between the handle and the front."),
        ("Pantry label","Flour","wheat-awn","Righteous",3,"Change the word for each jar and keep the same style."),
        ("Pet supply bin","Biscuit","paw","Lobster",5,"Try your pet’s name on a treat jar or toy basket."),
        ("Water bottle","Olivia","heart","Courgette",2.5,"Choose a short name for easy-to-cut letters."),
        ("Family sign","The Millers","house","Cinzel Decorative",10,"Measure your board and leave a border on both sides."),
        ("Tote bag","Book Club","book-open","Amatic SC",8,"If using iron-on, mirror the design once before cutting."),
        ("Holiday window","Let it snow","snowflake","Great Vibes",7,"Try a white vinyl decal on a dark window."),
        ("Garden marker","Basil","leaf","Caveat Brush",2,"Use bold letters so little details are easier to weed."),
        ("Birthday card decal","Make a wish","cake-candles","Cookie",4,"Use the front of your card as a guide for width."),
        ("Kids’ storage","Toys","rocket","Bangers",6,"Try a different picture for each bin."),
        ("Just lettering","Your name","","Sacramento",5,"For a picture alone, clear the words and choose artwork.")
    };
    readonly Dictionary<string,string> groups=new(){
        ["Favorites"]="tree snowflake heart paw gift mug-hot star leaf cat dog music sun moon house crown feather dragon car butterfly fish mountain bolt rainbow ghost",
        ["Christmas"]="tree gift gifts snowflake snowman sleigh candy-cane bell holly-berry star church mitten cookie socks fire dove",
        ["Animals"]="paw cat dog horse fish dragon frog hippo otter dove crow spider worm mosquito bugs cow shrimp kiwi-bird locust",
        ["Outdoors"]="leaf tree seedling mountain sun moon cloud snowflake water fire feather camping tent camp oasis umbrella beach wind rainbow clover",
        ["Kitchen"]="mug-hot wine-glass martini-glass pizza-slice apple-whole cookie lemon cheese carrot utensils blender pepper-hot bowl-rice jar egg wheat-awn",
        ["All graphics"]=""
    };
    string icon="",color="#20594D";

    Photo? photoData;
    XDocument? svg;
    bool busy=true;
    static Brush Paint(string hex)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
    public record TypefaceChoice(FontFamily Family,string Name);
    Studio(){
        InitializeComponent();
        libraryTabs.SelectionChanged+=(_,e)=>{
            if(e.OriginalSource==libraryTabs && community.IsSelected && communityHost.Content==null)ShowCommunity();
        };
        library.Click+=(_,_)=>refreshShare?.Invoke();
        shareProject.Click+=(_,_)=>{
            library.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            libraryTabs.SelectedItem=community;
            requestShare?.Invoke();
        };
        var custom=Fonts.GetFontFamilies(new Uri(folder+Path.DirectorySeparatorChar)).ToList();
        fonts.ItemsSource=custom.Concat(Fonts.SystemFontFamilies.OrderBy(f=>f.Source)).Select(f=>new TypefaceChoice(f,f.FamilyNames.Values.FirstOrDefault()??f.Source)).ToList();
        projects.ItemsSource=recipes.Select(r=>r.title);
        projects.SelectionChanged+=(_,_)=>{if(!busy)Preset();};
        InitArt();
        clear.Click+=(_,_)=>Pick("");
        foreach(var hex in new[]{"#20594D","#222436","#B34F43","#965176","#436EB0","#BA8325"}){
            var btn=new Button{Background=Paint(hex),Width=28,Height=28,Margin=new Thickness(0,0,6,0),ToolTip=hex};
            btn.Click+=(_,_)=>{color=hex;Refresh();};
            colors.Children.Add(btn);
        }
        units.SelectedIndex=0;
        units.SelectionChanged+=(_,_)=>{
            if(!busy && double.TryParse(width.Text,out double n))
                width.Text=(units.SelectedIndex==0?n/25.4:n*25.4).ToString("0.#####");
            Refresh();
        };
        width.TextChanged+=(_,_)=>Refresh();
        words.TextChanged+=(_,_)=>Refresh();
        fonts.SelectionChanged+=(_,_)=>Refresh();
        layout.SelectionChanged+=(_,_)=>Refresh();
        size.ValueChanged+=(_,_)=>Refresh();
        threshold.ValueChanged+=(_,_)=>Refresh();
        mirror.Click+=(_,_)=>Refresh();
        invert.Click+=(_,_)=>Refresh();
        photo.Click+=(_,_)=>Attempt(()=>{
            var d=new OpenFileDialog{Filter="Photos and drawings|*.jpg;*.jpeg;*.png;*.bmp"};
            if(d.ShowDialog(this)!=true)return;
            var image=Photo.Read(d.FileName);
            TraceWindow(new TraceSource(image,image.AutoThreshold(),false,false,1,Array.Empty<TraceStroke>()),Path.GetFileNameWithoutExtension(d.FileName));
        });
        export.Click+=(_,_)=>SaveSvg();
        save.Click+=(_,_)=>Attempt(()=>SaveProjectCopy(Current()));
        open.Click+=(_,_)=>Attempt(()=>{
            var d=new OpenFileDialog{Filter="OpenCut project|*.opencut"};
            if(d.ShowDialog(this)==true){LoadDesign(JsonSerializer.Deserialize<Design>(File.ReadAllText(d.FileName))!);EnterStudio();}
        });
        projects.SelectedIndex=0;
        Preset();Gallery();InitLibrary();InitTools();InitBoard();InitLayers();InitWorkshop();editTrace.Click+=(_,_)=>Attempt(EditTrace);fitCut.Click+=(_,_)=>FitToCut();smoothness.SelectionChanged+=(_,_)=>Refresh();
    }
    void SaveSvg()=>Attempt(()=>{
            if(!Inside())return;if(Kit){SaveKit();return;}
            var d=new SaveFileDialog{Filter="SVG drawing|*.svg",FileName="My decal.svg"};
            if(d.ShowDialog(this)==true)svg!.Save(d.FileName);
        });
    string? SaveProjectCopy(Design design){
        var dialog=new SaveFileDialog{Filter="OpenCut project|*.opencut",FileName="My design.opencut"};
        if(dialog.ShowDialog(this)!=true)return null;
        File.WriteAllText(dialog.FileName,JsonSerializer.Serialize(Portable(design)));
        return dialog.FileName;
    }
    void Attempt(Action work){
        try{work();}catch(Exception ex){MessageBox.Show(this,ex.Message,"Couldn’t finish this step");}
    }
    void Pick(string key){
        if(Personal(key)){CommitTrace(new Piece(drawings[key].Name,Artwork(key).ToString(Inv),0,0,85,0,false,key,Curves:true));return;}
        templateVector=null;extra.Clear();selected=ArtId;photoData=null;icon=key;traceTools.Visibility=Visibility.Collapsed;Refresh();
    }
    record Design(int Project,string Words,string Icon,string Font,double Millimeters,int Unit,int Layout,double Size,string Color,bool Mirror,Photo? Image,double Threshold,bool Light,int Product=-1,int Finish=0,double Bend=0,Piece[]? Pieces=null,bool Isolate=false,bool Blank=false,bool Bridges=false,int Medium=0,Pose? ArtPose=null,Pose? TextPose=null,double MatWidth=304.8,double MatHeight=304.8,int Smooth=1,double LastScale=1.016,string Tag="",int Edition=0,Piece? Vector=null,int? BackgroundId=null,ProjectAssets? Assets=null);
    Design Current()=>new(projects.SelectedIndex,words.Text,icon,((TypefaceChoice)fonts.SelectedItem).Name,Millimeters(),units.SelectedIndex,layout.SelectedIndex,size.Value,color,mirror.IsChecked==true,photoData,threshold.Value,invert.IsChecked==true,product,finish.SelectedIndex,curve.Value,parts,isolate.IsChecked==true,free,bridges.IsChecked==true,medium.SelectedIndex,artPose,textPose,matWidth,matHeight,smoothness.SelectedIndex,lastScale,tagStyle,edition,templateVector,PreviewPhoto>=0?PreviewPhoto:null,projectAssets);
    double Millimeters()=>double.TryParse(width.Text,NumberStyles.AllowDecimalPoint,CultureInfo.CurrentCulture,out double val)?val*(units.SelectedIndex==0?25.4:1):0;
    void Preset(){
        var r=recipes[projects.SelectedIndex];
        LoadDesign(new(projects.SelectedIndex,r.text,r.icon,r.font,r.inches*25.4,units.SelectedIndex,0,46,color,false,null,150,false));
    }
    void LoadDesign(Design d){
        if(d.Project<0||d.Project>=recipes.Length||d.Icon==null||(d.Icon!=""&&!drawings.ContainsKey(d.Icon)&&d.Assets?.Art.ContainsKey(d.Icon)!=true)||
            d.Unit is <0 or >1 || d.Layout is <0 or >2 || d.Image is Photo img && (img.Width is <1 or >1536 || img.Height is <1 or >1536 || img.Pixels.Length!=img.Width*img.Height*4))throw new InvalidDataException();
        Paint(d.Color);foreach(var p in d.Pieces??Array.Empty<Piece>())if(p.Ink!=null)Paint(p.Ink);
        busy=true;
        try{
            projectAssets=d.Assets;
            templateVector=d.Vector;edition=d.Edition;tagStyle=d.Tag;free=d.Blank;RestoreBoard(d);RestoreMat(d);kitSheets.SelectedIndex=-1;product=d.Product>=0&&d.Product<items.Length?d.Product:-1;
            productChoice.SelectedIndex=product+1;
            sceneChoice.SelectedIndex=d.BackgroundId is int id&&id>=0&&id<backgrounds.Length?id+1:0;
            projects.SelectedIndex=d.Project;tip.Text=product<0?recipes[d.Project].hint:items[product].Hint;
            export.ToolTip=Kit?"Save the cut file kit":"Save an SVG drawing";
            kitSheets.Visibility=Kit?Visibility.Visible:Visibility.Collapsed;
            ShowMock(product>=0||PreviewPhoto>=0);mirror.Visibility=product>=8?Visibility.Collapsed:Visibility.Visible;
            words.Text=d.Words;icon=d.Icon;color=d.Color;
            var match=fonts.Items.Cast<TypefaceChoice>().FirstOrDefault(f=>f.Name==d.Font);
            fonts.SelectedItem=match??fonts.Items[0];
            LoadTools(d);
            if(match==null){
                if(projectAssets?.Lettering is Outline outline&&outline.Text==d.Words){
                    projectAssets=projectAssets with{Lettering=outline with{Face=((TypefaceChoice)fonts.SelectedItem).Name}};
                    tip.Text="Showing the original lettering outlines. Editing text will use the selected replacement font.";
                }else tip.Text="Font unavailable on this computer. Choose a replacement.";
            }
            units.SelectedIndex=d.Unit;width.Text=(d.Millimeters/(d.Unit==0?25.4:1)).ToString("0.#####");
            layout.SelectedIndex=d.Layout;size.Value=d.Size;mirror.IsChecked=d.Mirror;
            smoothness.SelectedIndex=Math.Clamp(d.Smooth,0,2);photoData=d.Image;threshold.Value=d.Threshold;invert.IsChecked=d.Light;
            traceTools.Visibility=photoData==null?Visibility.Collapsed:Visibility.Visible;
        }finally{busy=false;}
        Refresh();
    }

    static PathGeometry? Compose(Design d,Geometry art,FontFamily family,out double height,Action<int,Geometry>? capture=null){
        double mm=d.Millimeters;
        height=0;
        var letters=d.Assets?.Lettering is Outline o&&o.Text==d.Words&&o.Face==d.Font
            ?Geometry.Parse(o.Path):LetterGeometry(d.Words,family);
        if(d.Bend!=0&&!letters.Bounds.IsEmpty)letters=BendWords(letters,d.Bend);
        bool a=!art.Bounds.IsEmpty&&art.Bounds.Width>0,t=!letters.Bounds.IsEmpty&&letters.Bounds.Width>0;
        if(!a&&d.Image!=null)return null;
        if(!a&&!t)return null;
        if(d.Edition is >=2 and <=5&&a&&d.Image==null&&d.Vector==null)art=Emblem(d.Edition,art);
        double aw=!a?0:!t?1000:10*d.Size,ah=a?aw*art.Bounds.Height/art.Bounds.Width:0;
        double tw=t?1000:0,th=t?tw*letters.Bounds.Height/letters.Bounds.Width:0;
        double gap=a&&t?55:0;
        bool side=d.Layout==1;
        double w=side?aw+tw+gap:Math.Max(aw,tw),h=side?Math.Max(ah,th):ah+th+gap;
        double factor=mm/w;
        height=factor*h; if(height>2000&&capture==null)return null;
        var group=new GeometryGroup{FillRule=FillRule.Nonzero};
        void Place(Geometry source,double x,double y,double span){
            var b=source.Bounds;
            var m=Matrix.Identity;
            m.Translate(-b.X,-b.Y);m.Scale(span/b.Width,span/b.Width);m.Translate(x,y);
            if(d.Mirror)m.ScaleAt(-1,1,w/2,0);
            m.Scale(factor,factor);
            var g=source.Clone();g.Transform=new MatrixTransform(m);
            if(capture!=null){
                m.Translate(-mm/2,-h*factor/2);m.Scale(100/mm,100/mm);
                var obj=source.Clone();obj.Transform=new MatrixTransform(m);
                capture(ReferenceEquals(source,art)?ArtId:TextId,(d.Image!=null||d.Vector!=null)&&ReferenceEquals(source,art)?CurvePath(source,m):obj.GetFlattenedPathGeometry(.008,ToleranceType.Absolute));
            }
            group.Children.Add(g);
        }
        if(a)Place(art,side?0:(w-aw)/2,side?(h-ah)/2:d.Layout==2?th+gap:0,aw);
        if(t)Place(letters,side?aw+gap:(w-tw)/2,side?(h-th)/2:d.Layout==2?0:ah+gap,tw);
        return group.GetFlattenedPathGeometry(.012,ToleranceType.Absolute);
    }

    void Refresh(){
        if(busy)return;
        objects.Clear();cutBounds=Rect.Empty;cutShape=null;saveThumbnail.IsEnabled=false;
        try{Rebuild();CheckArea();}finally{DrawBoard();}
    }
    void Rebuild(){
        emptyHint.Visibility=free?Visibility.Visible:Visibility.Collapsed;
        stamp.IsEnabled=false;scraps.IsEnabled=false;make.IsEnabled=false;svg=null;save.IsEnabled=export.IsEnabled=false;preview.Data=null;mock.Content=null;preview.Fill=null;preview.Stroke=null;preview.StrokeThickness=0;
        double mm=Millimeters();
        if(!(mm>=1&&mm<=2000)){info.Text="Choose a width from 1 to 2,000 mm (0.04 to 78.74 inches).";return;}
        var art=templateVector!=null?Geometry.Parse(templateVector.Path):photoData?.Trace(threshold.Value,invert.IsChecked==true,isolate.IsChecked==true,smoothness.SelectedIndex)??ProjectArt(icon);
        var path=Compose(Current() with {Mirror=false},art,((TypefaceChoice)fonts.SelectedItem).Family,out double actualHeight,CaptureSource);
        sourceShape=path;
        stamp.IsEnabled=path!=null;
        if(path!=null||parts.Length>0)path=BuildCut(path,mm,out actualHeight);
        if(path==null&&actualHeight>2000){info.Text="Too tall for the cut area. Reduce the finished width.";return;}
        if(path==null){if(free&&parts.All(p=>p.Hidden)&&photoData==null&&icon==""&&string.IsNullOrWhiteSpace(words.Text))Record();if(free&&parts.Length>0)save.IsEnabled=true;info.Text=photoData==null?"Add artwork or words, or reduce the size.":"Adjust the slider or reverse light and dark.";return;}
        cutShape=path;saveThumbnail.IsEnabled=PreviewPhoto>=0||product>=0;if(free)lastScale=mm/cutBounds.Width;
        emptyHint.Visibility=Visibility.Collapsed;
        scraps.IsEnabled=product<8;
        string data=path.ToString(Inv).Replace("F1","").Trim();
        XNamespace ns="http://www.w3.org/2000/svg";
        var root=new XElement(ns+"svg",new XAttribute("width",mm.ToString(Inv)+"mm"),new XAttribute("height",(actualHeight).ToString(Inv)+"mm"),
            new XAttribute("viewBox",FormattableString.Invariant($"0 0 {mm} {actualHeight}")),
            new XElement(ns+"path",new XAttribute("fill",color),new XAttribute("fill-rule",path.FillRule==FillRule.EvenOdd?"evenodd":"nonzero"),new XAttribute("d",data)));
        if(Credit().Length>0)root.AddFirst(new XElement(ns+"metadata",Credit()));
        svg=new XDocument(root);if(MultiInk)ColorExport(root);if(product==8)AddTag(root,path,mm);make.IsEnabled=true;
        if(Kit){
            layers=Pattern(product,path,color,edition,projectAssets);
            var prior=kitSheets.SelectedIndex;
            kitSheets.ItemsSource=new[]{"Assembled project"}.Concat(layers.Select((s,i)=>$"{i+1}. {s.Name}"));
            kitSheets.SelectedIndex=Math.Clamp(prior,0,layers.Count);
            KitPreview();Record();save.IsEnabled=export.IsEnabled=true;
            return;
        }
        preview.Fill=Paint(color);preview.Data=path;if(product>=0||PreviewPhoto>=0)mock.Content=Thumbnail();
        info.Text=$"{mm/25.4:0.##} × {actualHeight/25.4:0.##} in    •    {mm:0.##} × {actualHeight:0.##} mm";
        if(product<8&&finish.SelectedIndex is 2 or 3){
            int n=SolidCount(Rings(path));
            explain.Text=n==1?"Connected outline. Check the narrow joins before cutting.":$"{n} separate pieces. Check loose centers or simplify your design.";
        }
        Record();save.IsEnabled=export.IsEnabled=true; if(product==8){preview.Data=tagCombined;preview.Stroke=Paint(color);preview.Fill=null;preview.StrokeThickness=mm*.002;info.Text=$"Tag   {mm/25.4:0.##} × {tagCombined!.Bounds.Height/25.4:0.##} in    •    Pen outlines + cut";}
    }

    void Test(){
        foreach(var pair in icons)if(Geometry.Parse("F1 "+pair.Value).Bounds.IsEmpty)throw new Exception(pair.Key);
        void Check(){
            var path=Geometry.Parse(svg!.Root!.Elements().Last().Attribute("d")!.Value);
            if(Math.Abs(path.Bounds.Width-Millimeters())>.1)throw new Exception(info.Text);
        }
        for(int i=0;i<recipes.Length;i++){
            projects.SelectedIndex=i;Check();
            if(tip.Text!=recipes[i].hint)throw new Exception(recipes[i].font);
        }
        words.Text="B8";Check();
        if(((PathGeometry)preview.Data).Figures.Count<6)throw new Exception("Missing holes");
        var pixels=new byte[32*32*4];
        for(int i=0;i<1024;i++)if(i%32<7||i%32>24||i/32<7||i/32>24)pixels[i*4+3]=255;
        photoData=new Photo(32,32,pixels);words.Text="";
        LoadDesign(JsonSerializer.Deserialize<Design>(JsonSerializer.Serialize(Current()))!);Check();
        if(preview.Data.FillContains(new Point(Millimeters()/2,Millimeters()/2)))throw new Exception("Trace hole");
        width.Text="0";if(export.IsEnabled)throw new Exception("Validation");
        projects.SelectedIndex=0;
        TestCommunity();TestLibrary();TestHistory();TestCanvas();TestAdvanced();TestTraceEditor();TestWorkshop();LoadDesign(ideas.First(i=>i.Design.Product==8).Design);Snapshot("library.png");scroll.ScrollToEnd();UpdateLayout();ProjectRows();if(!shown.ContainsKey(filtered.Count-1))throw new Exception("Project scroll");scroll.ScrollToTop();EnterStudio();Snapshot("designer.png");StartGuide();step=4;RenderStep();Snapshot("guide.png");}
    void Snapshot(string filename){
        var surface=(FrameworkElement)Content;surface.Width=1112;surface.Height=744;surface.Measure(new Size(1160,780));surface.Arrange(new Rect(0,0,1160,780));surface.UpdateLayout();
        var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap(1160,780,96,96,PixelFormats.Pbgra32);
        var paper=new DrawingVisual();using(var dc=paper.RenderOpen()){dc.DrawRectangle(Background,null,new Rect(0,0,1160,780));dc.DrawRectangle(new VisualBrush(surface){AutoLayoutContent=false,ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(24,18,1112,744)},null,new Rect(24,18,1112,744));}bitmap.Render(paper);
        var png=new System.Windows.Media.Imaging.PngBitmapEncoder();
        png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        using var file=File.Create(filename);png.Save(file);
    }
    [STAThread] static int Main(string[] args){
        try{
            var app=new Application();
            var window=new Studio();
#if DEBUG
            if(args.Contains("--test-community-service")){window.TestCommunityService();return 0;}
#endif
            if(args.Contains("--project-pack"))window.ProjectPack();else if(args.Contains("--collection")){window.ProofCollection(false,false,true);window.ProofCollection(true);window.ProofCollection(false);window.ProofCollection(false,true);window.TestLibrary();}else if(args.Contains("--review"))window.ReviewAll();else if(args.Contains("--test"))window.Test();else {window.InitHistory();window.StartVectorFeed();app.Run(window);}
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
