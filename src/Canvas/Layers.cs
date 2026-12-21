using System;
using System.Linq;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

partial class Studio{
    double matWidth=304.8,matHeight=304.8;
    double MatUnit=>matUnit.SelectedIndex==1?1:25.4;
    bool syncing;
    int[] layerIds=Array.Empty<int>();
    const string ArtFormat="OpenCut.LibraryKey";
    double BoardScale=>drag?.PhysicalScale is >0?drag.PhysicalScale:ScaleBefore()>0?ScaleBefore():parts.Length>0?lastScale:1.016;
    double lastScale=1.016;
    Rect Material(){
        double s=BoardScale;
        return new Rect(-matWidth/(2*s),-matHeight/(2*s),matWidth/s,matHeight/s);
    }
    void RestoreMat(Design d){
        extra.Clear();lastScale=d.LastScale>0?d.LastScale:1.016;matWidth=d.MatWidth>0?d.MatWidth:304.8;
        matHeight=d.MatHeight>0?d.MatHeight:304.8;
        matUnit.SelectedIndex=d.Unit;
        ShowDimensions();
    }
    void ShowDimensions(){
        matW.Text=(matWidth/MatUnit).ToString("0.####");
        matH.Text=(matHeight/MatUnit).ToString("0.####");
    }
    void ApplyDimensions(){
        if(!double.TryParse(matW.Text,out var w)||!double.TryParse(matH.Text,out var h)||
           !(w*MatUnit is >=1 and <=2000 && h*MatUnit is >=1 and <=2000)){
            status.Text="Choose sides from 1 to 2,000 mm.";return;
        }
        matWidth=w*MatUnit;matHeight=h*MatUnit;
        automaticFit=true;Refresh();Record();
    }
    void EnableArtworkDrag(Button button,string key){
        Point? start=null;
        button.PreviewMouseLeftButtonDown+=(_,e)=>start=e.GetPosition(this);
        button.PreviewMouseLeftButtonUp+=(_,_)=>start=null;
        button.PreviewMouseMove+=(_,e)=>{
            if(!free||start==null||e.LeftButton!=MouseButtonState.Pressed||
                (e.GetPosition(this)-start.Value).Length<6)return;
            start=null;e.Handled=true;
            button.ReleaseMouseCapture();
            if(expanded)Expand(false);
            DragDrop.DoDragDrop(button,new DataObject(ArtFormat,key),DragDropEffects.Copy);
        };
    }
    void InitLayers(){
        labelFont.ItemsSource=fonts.ItemsSource;
        matUnit.SelectionChanged+=(_,_)=>{ShowDimensions();DrawBoard();};
        applyMat.Click+=(_,_)=>ApplyDimensions();
        foreach(var box in new[]{matW,matH})box.KeyDown+=(_,e)=>{if(e.Key==Key.Enter)ApplyDimensions();};
        centerLayer.Click+=(_,_)=>{
            if(!objects.TryGetValue(selected,out var obj))return;
            var c=CenterOf(Picked().Length>1?BoundsOf(Picked()):obj.Geometry.Bounds);
            ChangePose(p=>p with{X=p.X-c.X,Y=p.Y-c.Y});
        };
        layerList.SelectionChanged+=(_,_)=>{
            if(!syncing&&!busy&&layerList.SelectedIndex>=0&&layerList.SelectedIndex<layerIds.Length)ChooseLayer(layerIds[layerList.SelectedIndex]);
        };
        board.AllowDrop=true;
        board.DragOver+=(_,e)=>{
            e.Effects=free&&e.Data.GetDataPresent(ArtFormat)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;
        };
        board.Drop+=(_,e)=>{
            if(free&&e.Data.GetData(ArtFormat) is string key&&drawings.TryGetValue(key,out var d)){
                InsertGraphic(key,d.Name,WorldPoint(e.GetPosition(board)));e.Handled=true;
            }
        };
        addLabel.Click+=(_,_)=>{
            var face=(TypefaceChoice)fonts.SelectedItem;
            InsertLayer(new("Text",LabelPath("Text",face),0,0,55,0,false,Label:"Text",Face:face.Name),null);
            labelText.Focus();labelText.SelectAll();
        };
        labelText.TextChanged+=(_,_)=>EditLabel();
        labelFont.SelectionChanged+=(_,_)=>EditLabel();
        labelText.LostKeyboardFocus+=(_,_)=>{
            if(string.IsNullOrWhiteSpace(labelText.Text))SyncLayers();
        };
    }
    string LabelPath(string value,TypefaceChoice face){
        var g=new FormattedText(value,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,
            new Typeface(face.Family,FontStyles.Normal,FontWeights.Normal,FontStretches.Normal),256,Brushes.Black,1).BuildGeometry(new Point());
        return g.GetFlattenedPathGeometry(.1,ToleranceType.Absolute).ToString(Inv);
    }
    void EditLabel(){
        if(syncing||busy||Frozen(selected)||selected<0||selected>=parts.Length||parts[selected].Label==null||
            labelFont.SelectedItem is not TypefaceChoice face||string.IsNullOrWhiteSpace(labelText.Text))return;
        string value=labelText.Text;
        var path=LabelPath(value,face);
        if(Geometry.Parse(path).Bounds.IsEmpty)return;
        var physical=ScaleBefore();
        parts=parts.ToArray();
        parts[selected]=parts[selected] with{Name=value,Label=value,Face=face.Name,Path=path};
        ListParts(selected);CommitBoard(physical);
    }
    void InsertGraphic(string key,string name,Point? where){
        var g=Artwork(key);
        if(Personal(key)){InsertLayer(new(name,g.ToString(Inv),0,0,85,0,false,key,Curves:true),where);return;}
        if(g.Bounds.IsEmpty)return;
        InsertLayer(new(name,g.GetFlattenedPathGeometry(.008,ToleranceType.Absolute).ToString(Inv),0,0,65,0,false,key),where);
    }
    void InsertLayer(Piece item,Point? where){
        double physical=BoardScale;
        var mat=Material();
        double offset=(objects.Count%6)*8;
        var c=where??new Point(Math.Min(offset,mat.Width*.1),Math.Min(offset,mat.Height*.1));
        var b=Geometry.Parse(item.Path).Bounds;
        double w=item.Width; if(!parts.Contains(item))w=Math.Min(item.Width,.75*Math.Min(mat.Width,mat.Height*b.Width/b.Height));
        automaticFit=false;
        parts=parts.Append(item with{X=c.X,Y=c.Y,Width=w}).ToArray();
        extra.Clear();selected=parts.Length-1;ListParts(selected);CommitBoard(physical);
    }
    void SyncLayers(){
        if(syncing||busy)return;
        syncing=true;
        try{
            layerPanel.Visibility=matBar.Visibility=centerLayer.Visibility=free?Visibility.Visible:Visibility.Collapsed;
            bool label=free&&selected>=0&&selected<parts.Length&&parts[selected].Label!=null;
            labelPanel.Visibility=label?Visibility.Visible:Visibility.Collapsed;
            mainTextPanel.Visibility=bendPanel.Visibility=free&&(selected!=TextId||words.Text.Length==0)?Visibility.Collapsed:Visibility.Visible;
            placementPanel.Visibility=free&&!objects.ContainsKey(ArtId)?Visibility.Collapsed:Visibility.Visible;
            pieceTools.Visibility=free&&selected>=0&&selected<parts.Length?Visibility.Visible:Visibility.Collapsed;
            stamp.Visibility=free&&sourceShape!=null?Visibility.Visible:Visibility.Collapsed;
            editTrace.Visibility=(selected==ArtId?templateVector?.Trace!=null:selected>=0&&selected<parts.Length&&parts[selected].Trace!=null)&&!Blocked&&Picked().Length<=1?Visibility.Visible:Visibility.Collapsed;
            if(!free)return;
            SyncWorkshop();layerIds=Enumerable.Range(0,parts.Length).Reverse().Concat(objects.Keys.Where(i=>i<0)).ToArray();
            layerList.ItemsSource=layerIds.Select(i=>i==ArtId?"Main artwork":i==TextId?"T   "+words.Text:
                $"{LayerMark(i)}{i+1}   {(parts[i].Label!=null?"T   ":"")}{parts[i].Name}").ToArray();
            layerList.SelectedIndex=Array.IndexOf(layerIds,selected);
            if(label){
                var p=parts[selected];
                if(labelText.Text!=p.Label)labelText.Text=p.Label!;
                labelFont.SelectedItem=fonts.Items.Cast<TypefaceChoice>().FirstOrDefault(f=>f.Name==p.Face)??fonts.SelectedItem;
            }
        }finally{syncing=false;}
    }
}
