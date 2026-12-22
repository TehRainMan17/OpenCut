using System;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Xml.Linq;
partial class Studio{
    void TestCanvas(){
        NewBlank();
        words.Text="Ray";
        UpdateLayout();
        board.Measure(new Size(600,600));
        board.Arrange(new Rect(0,0,600,600));
        SelectObject(TextId);
        history.Clear();history.Add(Current());cursor=0;tracking=true;
        var start=Millimeters();
        var p=grips[3];
        var delta=(p-grips[1])*.25;
        if(!BeginGesture(p))throw new Exception("No handle");
        MoveGesture(p+delta*.5);MoveGesture(p+delta);EndGesture(false);
        if(cursor!=1||Math.Abs(Millimeters()-start*1.25)>.01)throw new Exception("Resize");
        Navigate(-1);
        if(textPose!=new Pose()||Math.Abs(Millimeters()-start)>.01)throw new Exception("Undo resize");
        Navigate(1);
        AddPiece("Box",Box(0,0,100,100));
        SelectObject(0);
        var center=ScreenPoint(CenterOf(objects[0].Geometry.Bounds));
        int prior=cursor;
        if(!BeginGesture(center))throw new Exception("No drag");
        MoveGesture(center+new Vector(90,20));EndGesture(false);
        if(cursor!=prior+1||parts[0].X<=0||Math.Abs(textPose.Scale-1.25)>.00001)throw new Exception($"Drag piece {cursor} {prior} {parts[0].X} {textPose.Scale}");
        SelectObject(TextId);
        flipH.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        negative.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var saved=svg!.ToString();
        LoadDesign(JsonSerializer.Deserialize<Design>(JsonSerializer.Serialize(Current()))!);
        if(!textPose.FlipX||finish.SelectedIndex!=2||saved!=svg!.ToString())throw new Exception("Canvas SVG round trip");
        NewBlank();UpdateLayout();
        matW.Text="12";matH.Text="8";ApplyDimensions();
        InsertGraphic("leaf","Leaf",new Point(-70,-35));
        var scale=ScaleBefore();
        InsertGraphic("heart","Heart",new Point(70,-35));
        addLabel.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));labelText.Text="Jane";
        ChangePose(p=>p with{X=-65,Y=38});
        addLabel.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));labelText.Text="Ray";
        ChangePose(p=>p with{X=65,Y=38});
        SelectObject(2);labelText.Text="June";
        if(parts.Length!=4||parts[2].Label!="June"||parts[3].Label!="Ray"||Math.Abs(ScaleBefore()-scale)>.001)throw new Exception($"Independent layers {parts.Length} {parts[2].Label} {parts[3].Label} {ScaleBefore()} {scale} {selected}");
        var xml=svg!.ToString();
        LoadDesign(JsonSerializer.Deserialize<Design>(JsonSerializer.Serialize(Current()))!);
        if(matHeight!=8*25.4||xml!=svg!.ToString()||objects.Count!=4)throw new Exception("Layer round trip");
        SelectObject(3);Snapshot("layers.png");
        tracking=false;autosave.Stop();
    }
    void TestWorkshop(){
        void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
        LoadDesign(ideas.First(i=>i.Design.Product==0).Design);
        ShowMock(false);
        var original=Current();
        InsertGraphic("sun","Sun",new Point(12,9));
        Check(parts.Length==1&&parts[0].X==12&&icon==original.Icon&&words.Text==original.Words&&layerIds.Contains(0),"Prefab vector layer");
        var prefabWidth=Millimeters();
        var fits=Inside();
        SelectObject(0);ApplyInk("#C13489");
        Check(Millimeters()==prefabWidth&&Inside()==fits&&MultiInk,"Prefab color preserves size");
        Check(board.Children.OfType<System.Windows.Shapes.Path>().Any(p=>p.Fill?.ToString()=="#FFC13489"),"Prefab canvas ink");
        Check(StackIds().Length>1&&stepBackward.IsEnabled,"Prefab base behind vector");
        Reorder(false);
        Check(StackIds().First()==0&&UnitsForCut().First().Ink=="#C13489","Prefab send back");
        LoadDesign(Current());
        Check(StackIds().First()==0&&svg!.ToString().Contains("#C13489"),"Saved prefab order and ink");
        SelectObject(0);Reorder(true,true);
        Check(StackIds()[1]==0,"Prefab step forward");
        NewBlank();
        InsertGraphic("sun","Sun",null);
        var graphic=parts.Single();
        var beforeScene=svg!.ToString();
        sceneChoice.SelectedIndex=7;
        Check(free&&product==-1&&mock.Content!=null&&svg.ToString()==beforeScene,"Notebook preview preserves cuts");
        LoadDesign(Current());
        Check(PreviewPhoto==6&&ThumbnailBitmap().PixelWidth==1200,"Saved notebook thumbnail");
        ShowMock(false);
        var notebook=ProjectThumbnail(Current());
        sceneChoice.SelectedIndex=5;
        Check(!notebook.SequenceEqual(ProjectThumbnail(Current())),"Community thumbnail reflects background");
        Check(PreviewPhoto==4&&svg!.ToString()==beforeScene,"Shirt preview preserves cuts");
        sceneChoice.SelectedIndex=0;
        productChoice.SelectedIndex=13;
        Check(product==12&&Kit&&parts.Single()==graphic&&svg!=null,"Scratch to folded card");
        productChoice.SelectedIndex=0;
        Check(free&&product==-1&&parts.Single()==graphic,"Return to canvas");
        productChoice.SelectedIndex=13;
        var cardWidth=Millimeters();
        var cardFit=Inside();
        SelectObject(0);ApplyInk("#54A8D1");
        Check(Millimeters()==cardWidth&&Inside()==cardFit&&LayerInks,"Card ink preserves physical size");
        NewBlank();
        AddPiece("Back",Box(0,0,100,100));SelectObject(0);ApplyInk("#AA1122");
        parts=parts.Append(parts[0] with{Name="Front",Ink="#2211AA"}).ToArray();
        ListParts(1);Refresh();
        string TopInk(){
            var hit=ObjectAt(ScreenPoint(CenterOf(objects[0].Geometry.Bounds)));
            var fill=board.Children.OfType<System.Windows.Shapes.Path>().Last(p=>p.Fill!=null).Fill;
            Check(fill.ToString()=="#FF"+parts[hit].Ink![1..],"Canvas and hit test agree");
            return parts[hit].Ink!;
        }
        Check(TopInk()=="#2211AA","Front initially selected");
        var down=LayerOrderMenu(1).Items.OfType<MenuItem>().Single(m=>Equals(m.Header,"Down one"));
        down.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Check(TopInk()=="#AA1122","Lowering exposes back vector");
        int files=0;
        foreach(var idea in ideas.Where(i=>i.Design.Product>=9)){
            LoadDesign(idea.Design);
            StartGuide();
            Check(steps.Count>=16&&saveCut.IsEnabled,idea.Key);
            if(product>=20){
                // Check contact in the relevant part of the scene. A tail touching
                // the perch doesn't mean the bird's feet are supported.
                void Contact(string subject,string ground,double left,double right){
                    var a=layers.Single(l=>l.Name==subject);
                    var b=layers.Single(l=>l.Name==ground);
                    var overlap=Geometry.Combine(a.Cut,b.Cut,GeometryCombineMode.Intersect,null);
                    Check(overlap.FillContainsWithDetail(new RectangleGeometry(new Rect(left,0,right-left,100)))!=IntersectionDetail.Empty,
                        idea.Key+" missing contact between "+subject+" and "+ground+" at "+left+"–"+right);
                }
                if(edition==115)Contact("Silhouette 5","bough 2",32,45);
                if(edition==105){
                    Contact("Silhouette 3","pasture 5",10,23);
                    Contact("Silhouette 3","pasture 5",43,55);
                    Contact("Silhouette 4","pasture 5",59,68);
                    Contact("Silhouette 4","pasture 5",74,84);
                }
                if(edition==103){
                    Contact("Silhouette 3","wave 4",38,58);
                    Check(layers.Single(l=>l.Name=="Silhouette 3").Fill!=layers.Single(l=>l.Name=="wave 4").Fill,idea.Key+" camouflage");
                }
                var guidePage=AssemblyGuide();
                Check(guidePage.Split("<article>").Length==layers.Count+1,idea.Key+" assembly steps");
                Check(layers.Any(s=>s.Pen!=null),idea.Key+" pen layer");
                Check(guidePage.Contains("Pen + cut"),idea.Key+" guide operation");
            }
            foreach(var s in layers){
                if(product>=20){
                    if(product>=32&&s.Name=="Inset"&&s.Pen!=null)Check(!layers.SkipWhile(l=>l!=s).Skip(1).Any(l=>l.Cut.FillContainsWithDetail(s.Pen)!=IntersectionDetail.Empty),idea.Key+" hidden caption");
                    var region=layers[0].Cut.Bounds;region.Inflate(.01,.01);
                    Check(region.Contains(s.Cut.Bounds),idea.Key+" backing "+s.Name);
                    if(s.Pen!=null)Check(s.Cut.FillContainsWithDetail(s.Pen)==IntersectionDetail.FullyContains,idea.Key+" pen outside contour");
                }
                Check(SolidCount(Rings(s.Cut))==1,idea.Key+" loose piece on "+s.Name);
                var file=SheetFile(s,Millimeters());
                var paths=file.Root!.Elements().Where(e=>e.Name.LocalName=="path").ToArray();
                Check(paths.Length==(s.Pen==null?1:2),s.Name);
                foreach(var el in paths){
                    var parsed=Geometry.Parse(el.Attribute("d")!.Value);
                    Check(!parsed.Bounds.IsEmpty&&PathGeometry.CreateFromGeometry(parsed).Figures.All(f=>f.IsClosed),idea.Key+" "+s.Name+" open path");
                }
                if(s.Pen!=null)Check(s.Cut.Bounds.Contains(s.Pen.Bounds),s.Name+" pen outside");
                files++;
            }
            for(step=0;step<steps.Count;step++)RenderStep();
            ExitGuide();
        }
        Check(ideas.Count>=200&&files>750,"Library size "+files);
        LoadDesign(ideas[0].Design);EnterStudio();Snapshot("workshop.png");
        StartGuide();step=steps.Count-6;RenderStep();Snapshot("paper-guide.png");ExitGuide();
        NewBlank();Check(svg==null,"Blank");
        foreach(var d in drawings.Values.Where(i=>i.Length>0)){
            try{var geometry=Artwork(d.Key);Check(!geometry.Bounds.IsEmpty&&geometry.Bounds.Width>0&&geometry.Bounds.Height>0,d.Key);}
            catch{throw new Exception("Artwork "+d.Key);}
        }
        Expand(true);Snapshot("illustrations.png");
        category.SelectedItem="New illustrations";Check(matches.Length>7000,"Expansion");
        Snapshot("new-artwork.png");
        foreach(var d in matches.Take(12)){
            Pick(d.Key);
            Check(svg!=null&&svg.ToString().Contains(d.Url),d.Name+" export");
        }
        Pick("");
        foreach(int detail in new[]{1,2,3}){
            detailFilter.SelectedIndex=detail;
            Check(matches.Length>0&&matches.All(d=>d.Detail==detail),"Detail selection");
        }
        detailFilter.SelectedIndex=0;
        category.SelectedItem="Studio picks";Snapshot("studio-picks.png");
        category.SelectedIndex=0;
        search.Text="floral";Snapshot("floral.png");Check(matches.Length>20,"floral filter");
        galleryScroll.ScrollToEnd();UpdateLayout();Viewport();
        Check(lastVisible==matches.Length&&visibleArt.Count<60,"Scroll to last row");
        search.Text="christmas";Snapshot("christmas.png");Check(matches.Length>12,"christmas filter");
        search.Clear();Expand(false);
        Pick(matches.First(m=>m.Key.StartsWith("clip/")).Key);
        Check(svg!.ToString().Contains("openclipart.org"),"Artwork credit");NewBlank();
        AddPiece("Circle",Dot(50,50,50));
        AddPiece("Hole",Dot(50,50,50));punch.IsChecked=true;Modify();
        Check(!preview.Data.FillContains(new Point(50.8,50.8)),"Punch center");
        Check(preview.Data.FillContains(new Point(50.8,14)),"Punch rim");
        Check(Math.Abs(preview.Data.Bounds.Width-101.6)<.1,"Scale");
        var test=JsonSerializer.Deserialize<Design>(JsonSerializer.Serialize(Current()))!;
        LoadDesign(test);Check(parts.Length==2&&parts[1].Hole,"Shape persistence");
        NewBlank();words.Text="Bloom";curve.Value=40;Pick("leaf");
        stamp.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(parts.Length==1&&svg!=null,"Stamp");
        var priorScale=ScaleBefore();moveX.Value=20;turn.Value=14;Check(Math.Abs(ScaleBefore()-priorScale)<.001,"Slider physical scale");width.Text="4";
        Pick("heart");foreach(int mode in new[]{0,1,2,3,4}){finish.SelectedIndex=mode;Check(svg!=null&&Math.Abs(preview.Data.Bounds.Width-101.6)<.15,"Finish "+mode);}
        NewBlank();words.Text="Bloom";curve.Value=30;Pick("leaf");finish.SelectedIndex=3;
        bridges.IsChecked=true;Refresh();
        Check(SolidCount(Rings(preview.Data))==1,"Stencil centers "+SolidCount(Rings(preview.Data)));
        medium.SelectedIndex=2;StartGuide();Check(toolList.Text.Contains("Cardstock")&&steps.Last().Title=="Unload and separate","Paper guide");ExitGuide();Snapshot("blank-design.png");
        var (g,count,turned)=Pack(Box(0,0,42,20),60,124);
        Check(count==4&&g!=null&&g.Bounds.Width<=47.3&&g.Bounds.Height<=111.3,"Scrap "+count);
        Check(Pack(Box(0,0,100,100),80,80).count==0,"Oversize scrap");
        var bytes=new byte[64*64*4];Array.Fill(bytes,(byte)255);
        for(int y=10;y<54;y++)for(int x=10;x<54;x++)bytes[(y*64+x)*4]=0;
        var photo=new Photo(64,64,bytes);
        Check(photo.Trace(120,false,true).FillContains(new Point(30,30))&&photo.AutoThreshold()>0,"photo");
        library.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
}


















