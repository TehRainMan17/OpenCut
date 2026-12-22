using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;

partial class Studio{
    const string Mine="My artwork";
    record VectorEntry(string Title,string Path);
    string artDirectory=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OpenCut","My artwork");
    Piece? templateVector;
    static bool Personal(string key)=>CommunityVector(key)||key.StartsWith("mine/",StringComparison.Ordinal);
    void RegisterVector(string id,VectorEntry entry){
        string key="mine/"+id;
        var g=Geometry.Parse(entry.Path);
        if(g.Bounds.IsEmpty)throw new InvalidDataException();
        var searchWords=Words(entry.Title);
        drawings[key]=new(key,entry.Title,"My artwork","","Personal",new[]{Mine},searchWords+Synonyms(searchWords),0,0,0,entry.Path.Length/100);
        g.Freeze();artCache[key]=g;
    }
    void ReadVectors(){
        if(!Directory.Exists(artDirectory))return;
        foreach(var file in Directory.EnumerateFiles(artDirectory,"*.json")){
            try{RegisterVector(Path.GetFileNameWithoutExtension(file),JsonSerializer.Deserialize<VectorEntry>(File.ReadAllText(file))!);}
            catch(Exception ex) when(ex is IOException or JsonException or ArgumentException or FormatException or InvalidDataException){continue;}
        }
    }
    string StoreVector(string title,string path){
        if(string.IsNullOrWhiteSpace(title))throw new Exception("Give this vector a title first.");
        if(drawings.Values.Any(d=>!CommunityVector(d.Key)&&Personal(d.Key)&&string.Equals(d.Name,title,StringComparison.OrdinalIgnoreCase)))
            throw new Exception("That title is already in My artwork. Choose a different title.");
        Directory.CreateDirectory(artDirectory);
        var id=Guid.NewGuid().ToString("N");var entry=new VectorEntry(title,path);
        var file=Path.Combine(artDirectory,id+".json");
        File.WriteAllText(file+".tmp",JsonSerializer.Serialize(entry));File.Move(file+".tmp",file);
        RegisterVector(id,entry);return "mine/"+id;
    }
    void TraceWindow(TraceSource state,string name,int index=None){
        var editor=new TraceEditor(this,state,name,(title,path,recipe,saveCopy)=>{
            string key=saveCopy?StoreVector(title,path):"";
            CommitTrace(new Piece(title.Length==0?"Trace":title,path,0,0,85,0,false,key,Trace:recipe,Curves:true),index);
            if(saveCopy){search.Clear();detailFilter.SelectedIndex=0;category.SelectedItem=Mine;Gallery();}
        });
        editor.ShowDialog();
    }
    void CommitTrace(Piece item,int index=None){
        if(!free&&index<0){
            templateVector=item;photoData=null;icon="";extra.Clear();selected=ArtId;
            if(index!=ArtId)artPose=new();
            traceTools.Visibility=Visibility.Collapsed;Refresh();return;
        }
        if(index>=0){
            var scale=BoardScale;
            parts=parts.ToArray();parts[index]=parts[index] with{Name=item.Name,Path=item.Path,Trace=item.Trace,Source=item.Source,Curves=true};
            ListParts(index);CommitBoard(scale);
        }else InsertLayer(item,null);
    }
    void EditTrace(){
        var p=selected==ArtId?templateVector:selected>=0&&selected<parts.Length?parts[selected]:null;
        if(p?.Trace!=null&&!Blocked)TraceWindow(p.Trace,p.Name,selected);
    }
    static Geometry LocalCurve(Geometry raw){
        var b=raw.Bounds;var m=Matrix.Identity;
        m.Translate(-b.X-b.Width/2,-b.Y-b.Height/2);m.Scale(100/b.Width,100/b.Width);
        return CurvePath(raw,m);
    }
}
