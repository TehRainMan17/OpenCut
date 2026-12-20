using System;
using System.IO;
using System.Collections.Generic;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;

partial class Studio{
    readonly List<Design> history=new();
    readonly DispatcherTimer autosave=new(){Interval=TimeSpan.FromMilliseconds(650)};
    int cursor=-1;
    bool replaying,tracking;
    string draftFile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OpenCut","Recent.json");
    void InitHistory(){
        tracking=true;
        undo.Click+=(_,_)=>Navigate(-1);redo.Click+=(_,_)=>Navigate(1);
        autosave.Tick+=(_,_)=>SaveDraft();
        Closing+=(_,_)=>{if(autosave.IsEnabled)SaveDraft();};
        if(File.Exists(draftFile))Attempt(()=>{
            var entries=JsonSerializer.Deserialize<Design[]>(File.ReadAllText(draftFile))!;
            if(entries.Length==0)return;
            LoadDesign(entries[^1]);
            history.AddRange(entries);
            cursor=history.Count-1;resume.Content="Resume last design   →";
        });
        if(cursor<0){history.Add(Current());cursor=0;}
        UpdateHistory();
    }
    void UpdateHistory(){
        undo.IsEnabled=cursor>0;
        redo.IsEnabled=cursor>=0&&cursor<history.Count-1;
    }
    void Record(){
        if(!tracking||replaying||drag!=null||cursor<0)return;
        var d=Current();
        if(history[cursor]==d)return;
        history.RemoveRange(cursor+1,history.Count-cursor-1);
        history.Add(d);
        if(history.Count>60)history.RemoveAt(0);
        cursor=history.Count-1;
        UpdateHistory();Schedule();
    }
    void Schedule(){
        autosave.Stop();autosave.Start();
        status.Text="Saving locally…";
    }
    void Navigate(int by){
        if(cursor+by<0||cursor+by>=history.Count)return;
        replaying=true;
        try{bool editing=flat.Visibility==Visibility.Visible;int original=product;cursor+=by;LoadDesign(history[cursor]);if(editing&&product==original)ShowMock(false);}
        finally{replaying=false;}
        UpdateHistory();Schedule();
    }
    void SaveDraft(){
        autosave.Stop();
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(draftFile)!);
            // Limit disk snapshots when an imported photo is part of the project.
            int first=Math.Max(0,cursor-9);
            for(int i=cursor;i>=first;i--)if(history[i].Image!=null||history[i].Vector?.Trace!=null||Array.Exists(history[i].Pieces??Array.Empty<Piece>(),p=>p.Trace!=null)){first=i;break;}
            var entries=history.GetRange(first,cursor-first+1);
            File.WriteAllText(draftFile+".tmp",JsonSerializer.Serialize(entries));
            File.Move(draftFile+".tmp",draftFile,true);
            status.Text="Saved on this PC";
        }catch{status.Text="Autosave failed • use Save project";}
    }
    void TestHistory(){
        draftFile=Path.Combine(AppContext.BaseDirectory,"test-draft.json");
        InitHistory();
        var original=Current();
        words.Text="Try me";Navigate(-1);
        if(Current().Words!=original.Words)throw new Exception("Undo");
        Navigate(1);SaveDraft();
        if(JsonSerializer.Deserialize<Design[]>(File.ReadAllText(draftFile))![^1].Words!="Try me")throw new Exception("Draft");
        File.Delete(draftFile);tracking=false;
    }
}
