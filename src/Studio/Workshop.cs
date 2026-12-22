using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

partial class Studio {
    readonly HashSet<int> extra=new();
    bool Frozen(int i)=>i>=0&&i<parts.Length&&(parts[i].Locked||parts[i].Hidden);
    int[] Members(int i)=>i>=0&&i<parts.Length&&parts[i].Group!=0?
        Enumerable.Range(0,parts.Length).Where(j=>parts[j].Group==parts[i].Group).ToArray():new[]{i};
    int[] Picked()=>selected<0?Array.Empty<int>():extra.Append(selected).SelectMany(Members).Distinct().Where(i=>i>=0&&i<parts.Length).Order().ToArray();
    bool Blocked=>Picked().Any(Frozen);
    string LayerMark(int i)=>(parts[i].Hidden?"○ ":"")+(parts[i].Locked?"🔒 ":"")+(parts[i].Group>0?$"G{parts[i].Group} ":"");
    void ChooseLayer(int i){
        if(i>=0&&selected>=0&&(Keyboard.Modifiers&(ModifierKeys.Control|ModifierKeys.Shift))!=0){
            var ids=Picked().ToHashSet();
            if(ids.Contains(i))ids.ExceptWith(Members(i));else ids.UnionWith(Members(i));
            SelectObject(ids.Contains(i)?i:ids.LastOrDefault(None));
            extra.UnionWith(ids);DrawBoard();
        }else SelectObject(i);
    }
    Rect BoundsOf(IEnumerable<int> ids){
        Rect r=Rect.Empty;foreach(int i in ids)if(objects.TryGetValue(i,out var o))r.Union(o.Geometry.Bounds);return r;
    }
    void SyncWorkshop(){
        var ids=Picked();
        bool can=ids.Length>0&&!Blocked;
        selectionHint.Text=ids.Length>1?$"{ids.Length} layers selected":"Left-drag empty space to select • Middle-drag to pan";
        bool grouped=ids.Any(i=>parts[i].Group!=0);
        groupBtn.Content=grouped?"Ungroup":"Group";groupBtn.IsEnabled=can&&ids.Length>1;
        lockBtn.Content=ids.Any(i=>parts[i].Locked)?"Unlock":"Lock";
        hideBtn.Content=ids.Any(i=>parts[i].Hidden)?"Show":"Hide";
        hideBtn.IsEnabled=lockBtn.IsEnabled=ids.Length>0;
        offsetBtn.IsEnabled=can;
        layerColors.IsEnabled=can||selected<0&&objects.ContainsKey(selected);
        raiseLayer.IsEnabled=stepForward.IsEnabled=CanOrder(true);
        lowerLayer.IsEnabled=stepBackward.IsEnabled=CanOrder(false);
        alignMenu.IsEnabled=can&&ids.Length>1;combineMenu.IsEnabled=alignMenu.IsEnabled;
        labelPanel.IsEnabled=pieceTools.IsEnabled=can&&ids.Length==1;
        mats.IsEnabled=Inside();
    }
    void ChangeLayers(Func<Piece,Piece> edit,bool allow=false){
        if(!allow&&Blocked)return;
        var ids=Picked();if(ids.Length==0)return;
        double s=BoardScale;
        parts=parts.ToArray();foreach(int i in ids)parts[i]=edit(parts[i]);
        CommitBoard(s);
    }
    int[] OrderSelection(){
        var ids=Picked();
        if(selected<0)return objects.ContainsKey(selected)?new[]{selected}:Array.Empty<int>();
        return ids.Length==StackIds().Length?new[]{selected}:ids;
    }
    bool CanOrder(bool front){
        var ids=OrderSelection().ToHashSet();
        if(Blocked||ids.Count==0)return false;
        var stack=StackIds();
        return !(front?stack.TakeLast(ids.Count):stack.Take(ids.Count)).All(ids.Contains);
    }
    void Reorder(bool front,bool singleStep=false){
        if(!CanOrder(front))return;
        var ids=OrderSelection().ToHashSet();
        var order=StackIds();
        if(singleStep){
            // Walk from the leading edge so each selected run moves together.
            int delta=front?1:-1;
            for(int i=front?order.Length-2:1;i>=0&&i<order.Length;i-=delta){
                int j=i+delta;
                if(ids.Contains(order[i])&&!ids.Contains(order[j]))
                    (order[i],order[j])=(order[j],order[i]);
            }
        }else order=order.OrderBy(i=>ids.Contains(i)==front).ToArray();
        if(order.Contains(ArtId))artPose=artPose with{Stack=Array.IndexOf(order,ArtId)};
        if(order.Contains(TextId))textPose=textPose with{Stack=Array.IndexOf(order,TextId)};
        var piecesOnly=order.Where(i=>i>=0).ToArray();
        int primary=selected<0?selected:Array.IndexOf(piecesOnly,selected);
        parts=piecesOnly.Select(i=>parts[i]).ToArray();
        ListParts(Math.Max(-1,primary));
        selected=primary;
        extra.UnionWith(Enumerable.Range(0,parts.Length).Where(i=>ids.Contains(piecesOnly[i])));
        Refresh();
    }
    readonly List<string> recentInks=new(){"#20594D","#222436","#B34F43","#965176","#436EB0","#BA8325"};
    void ApplyInk(string hex){
        if(Blocked||!objects.ContainsKey(selected))return;
        if(selected==ArtId)artPose=artPose with{Ink=hex};
        else if(selected==TextId)textPose=textPose with{Ink=hex};
        else{
            var ids=Picked();
            parts=parts.ToArray();
            // A grouped SVG still moves together, but the clicked path owns its ink.
            if(parts[selected].Group!=0&&ids.Length==Members(selected).Length)ids=new[]{selected};
            foreach(int i in ids)parts[i]=parts[i] with{Ink=hex};
        }
        Refresh();
        recentInks.Remove(hex);
        recentInks.Insert(0,hex);
        if(recentInks.Count>6)recentInks.RemoveAt(6);
        ShowSwatches();
    }
    void ShowSwatches(){
        inkSwatches.Children.Clear();
        foreach(string hex in recentInks){
            var b=new Button{Width=24,Height=24,Margin=new Thickness(1),Padding=new Thickness(0),Background=Paint(hex),ToolTip="Layer color "+hex};
            b.Click+=(_,_)=>ApplyInk(hex);
            inkSwatches.Children.Add(b);
        }
    }
    void PickInk(){
        if(Blocked||!objects.ContainsKey(selected))return;
        var current=(Color)ColorConverter.ConvertFromString((selected<0?objects[selected].Pose.Ink:parts[selected].Ink)??color);
        using var dialog=new System.Windows.Forms.ColorDialog{
            FullOpen=true,AnyColor=true,
            Color=System.Drawing.Color.FromArgb(current.R,current.G,current.B)
        };
        if(dialog.ShowDialog()==System.Windows.Forms.DialogResult.OK){
            var c=dialog.Color;
            ApplyInk($"#{c.R:X2}{c.G:X2}{c.B:X2}");
        }
    }
    void ShowLayerMenu(int id,MouseButtonEventArgs e){
        if(id==None||drag!=null||navigation!=null)return;
        e.Handled=true;
        LayerOrderMenu(id).IsOpen=true;
    }
    ContextMenu LayerOrderMenu(int id){
        if(!Picked().Contains(id)||Picked().Length==StackIds().Length)SelectObject(id);
        var menu=new ContextMenu();
        if(Blocked||StackIds().Length==1)
            menu.Items.Add(new MenuItem{Header=Blocked?"Unlock or show the selection first":"Only one vector layer",IsEnabled=false});
        void Add(string title,bool front,bool step){
            bool enabled=CanOrder(front);
            var item=new MenuItem{Header=title,IsEnabled=enabled};
            item.Click+=(_,_)=>Reorder(front,step);
            menu.Items.Add(item);
        }
        Add("Up one",true,true);
        Add("Down one",false,true);
        menu.Items.Add(new Separator());
        Add("Send to front",true,false);
        Add("Send to back",false,false);
        return menu;
    }
    void InitWorkshop(){
        board.MouseRightButtonUp+=(_,e)=>ShowLayerMenu(ObjectAt(e.GetPosition(board)),e);
        layerList.PreviewMouseRightButtonUp+=(_,e)=>{
            int id=selected;
            if(e.OriginalSource is DependencyObject source &&
               ItemsControl.ContainerFromElement(layerList,source) is ComboBoxItem row){
                int index=layerList.ItemContainerGenerator.IndexFromContainer(row);
                if(index<0||index>=layerIds.Length)return;
                id=layerIds[index];
                layerList.IsDropDownOpen=false;
            }
            ShowLayerMenu(id,e);
        };
        stepForward.Click+=(_,_)=>Reorder(true,true);
        stepBackward.Click+=(_,_)=>Reorder(false,true);
        raiseLayer.Click+=(_,_)=>Reorder(true);lowerLayer.Click+=(_,_)=>Reorder(false);
        groupBtn.Click+=(_,_)=>{
            int g=Picked().Any(i=>parts[i].Group!=0)?0:parts.Max(p=>p.Group)+1;
            ChangeLayers(p=>p with{Group=g});
        };
        lockBtn.Click+=(_,_)=>{bool v=!Picked().Any(i=>parts[i].Locked);ChangeLayers(p=>p with{Locked=v},true);};
        hideBtn.Click+=(_,_)=>{bool v=!Picked().Any(i=>parts[i].Hidden);ChangeLayers(p=>p with{Hidden=v},true);};
        pickInk.Click+=(_,_)=>Attempt(PickInk);
        ShowSwatches();
        void Menu(ComboBox box,string[] names,Action<int> act){
            box.ItemsSource=names;box.SelectedIndex=0;
            box.SelectionChanged+=(_,_)=>{int n=box.SelectedIndex;if(n>0){box.SelectedIndex=0;Attempt(()=>act(n));}};
        }
        Menu(alignMenu,new[]{"Align","Left","Center X","Right","Top","Center Y","Bottom","Space X","Space Y"},AlignLayers);
        Menu(combineMenu,new[]{"Combine","Weld","Intersect","Subtract","Slice"},CombineLayers);
        offsetBtn.Click+=(_,_)=>Attempt(()=>CombineLayers(5));
        uploadVector.Click+=(_,_)=>importSvg.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
        importSvg.Click+=(_,_)=>Attempt(()=>{
            var dlg=new OpenFileDialog{Filter="SVG drawing|*.svg"};
            if(dlg.ShowDialog(this)==true)ImportDrawing(dlg.FileName,true);
        });
        mats.Click+=(_,_)=>Attempt(SaveMats);
    }
    void AlignLayers(int mode){
        var ids=Picked();if(Blocked||ids.Length<2)return;if(Sign<0&&mode is 1 or 3)mode=4-mode;
        bool horizontal=mode<=3||mode==7;
        var b=BoundsOf(ids);
        double Start(Rect r)=>horizontal?r.Left:r.Top;
        double SizeOf(Rect r)=>horizontal?r.Width:r.Height;
        ids=ids.OrderBy(i=>Start(objects[i].Geometry.Bounds)).ToArray();
        if(mode>=7&&ids.Length<3)throw new Exception("Choose three or more layers to space evenly.");
        double next=Start(b),gap=(SizeOf(b)-ids.Sum(i=>SizeOf(objects[i].Geometry.Bounds)))/(ids.Length-1);
        var s=BoardScale;parts=parts.ToArray();
        foreach(int i in ids){
            var r=objects[i].Geometry.Bounds;
            double delta=(mode>=7?next:Start(b)+(SizeOf(b)-SizeOf(r))*((mode-1)%3)/2)-Start(r);
            next+=SizeOf(r)+gap;
            var p=parts[i];parts[i]=horizontal?p with{X=p.X+delta}:p with{Y=p.Y+delta};
        }
        SelectPart();CommitBoard(s);
    }
    Piece FromGeometry(Geometry g,string name,string? ink,string source=""){
        var b=g.Bounds;
        return new(name,g.GetFlattenedPathGeometry(.008,ToleranceType.Absolute).ToString(Inv),b.X+b.Width/2,b.Y+b.Height/2,b.Width,0,false,source,Ink:ink);
    }
    void CombineLayers(int mode){
        int[] ids=Picked();if(Blocked||ids.Length==0)return;
        if(mode==4&&ids.Length!=2)throw new Exception("Select two overlapping layers to slice.");
        var s=BoardScale;
        var output=new List<Piece>();
        Geometry g=objects[ids[0]].Geometry;
        void Add(Geometry shape,string name,int i){
            if(!shape.Bounds.IsEmpty&&shape.GetArea()>.00001)output.Add(FromGeometry(shape,name,parts[i].Ink,parts[i].Source));
        }
        if(mode==5){
            if(!double.TryParse(offsetValue.Text,out double mm)||!(Math.Abs(mm) is >0 and <=100))throw new Exception("Use a nonzero offset up to 100 mm.");
            foreach(int i in ids){
                var shape=objects[i].Geometry.GetOutlinedPathGeometry(.008,ToleranceType.Absolute);
                var edge=shape.GetWidenedPathGeometry(new Pen(Brushes.Black,2*Math.Abs(mm)/s){LineJoin=PenLineJoin.Round},.008,ToleranceType.Absolute);
                Add(mm>0?Join(shape,edge):Minus(shape,edge),"Offset",i);
            }
        }else if(mode==4){
            var other=objects[ids[1]].Geometry;
            Add(Bool(g,other,GeometryCombineMode.Intersect),"Overlap",ids[0]);
            if(output.Count==0)throw new Exception("The layers do not overlap.");
            Add(Minus(g,other),"Slice",ids[0]);Add(Minus(other,g),"Slice",ids[1]);
        }else{
            foreach(int i in ids.Skip(1))g=Bool(g,objects[i].Geometry,mode==1?GeometryCombineMode.Union:mode==2?GeometryCombineMode.Intersect:GeometryCombineMode.Exclude);
            Add(g,mode==1?"Weld":mode==2?"Intersection":"Difference",ids[0]);
        }
        if(output.Count==0)throw new Exception("This operation would leave no cut area.");
        var sources=ids.SelectMany(i=>(parts[i].Credits??Array.Empty<string>()).Append(parts[i].Source)).Where(k=>k.Length>0).Distinct().ToArray();
        output=output.Select(p=>p with{Credits=sources}).ToList();
        bool behind=mode==5&&double.Parse(offsetValue.Text)>0;
        parts=behind?output.Concat(parts).ToArray():parts.Where((p,i)=>mode==5||!ids.Contains(i)).Concat(output).ToArray();
        extra.Clear();selected=behind?output.Count-1:parts.Length-1;ListParts(selected);CommitBoard(s);
    }
}





