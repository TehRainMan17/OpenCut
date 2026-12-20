using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;

partial class Studio{
    const double MachineLimit=11.5*25.4;
    double UsableW=>free?Math.Min(matWidth,MachineLimit):MachineLimit;
    double UsableH=>free?Math.Min(matHeight,MachineLimit):MachineLimit;
    Rect SafeArea(){
        double s=BoardScale;
        return new Rect(-UsableW/(2*s),-UsableH/(2*s),UsableW/s,UsableH/s);
    }
    double FitRatio(){
        if(Kit)return MachineLimit*100/(Millimeters()*layers.Max(l=>Math.Max(l.Cut.Bounds.Width,l.Cut.Bounds.Height)));
        var b=product==8?tagCombined!.Bounds:cutShape!.Bounds;
        return Math.Min(UsableW/Millimeters(),UsableH/b.Height);
    }
    bool Inside(){
        if(svg==null||cutShape==null||FitRatio()<.999999)return false;
        if(!free)return true;
        var r=SafeArea();r.Inflate(.0001,.0001);return r.Contains(cutBounds);
    }
    void CheckArea(){
        bool ready=Inside();
        make.IsEnabled=export.IsEnabled=ready;
        mats.IsEnabled=ready&&free;
        scraps.IsEnabled=ready&&product<8&&!MultiInk;
        fitWarning.Visibility=svg!=null&&!ready?Visibility.Visible:Visibility.Collapsed;
        if(fitWarning.Visibility==Visibility.Visible){
            bool big=FitRatio()<.999999;
            fitMessage.Text=$"{(big?"Too large":"Outside cut area")}   •   {UsableW/25.4:0.##} × {UsableH/25.4:0.##} in usable";
            fitCut.Content=big?"Resize to fit":"Center design";
        }
    }
    void FitToCut(){
        if(svg==null||Inside())return;
        double target=Millimeters()*(FitRatio()<1?FitRatio()*.99999:1);
        if(target<1){status.Text="Change the artwork proportions first.";return;}
        busy=true;
        try{
            if(free){
                var c=CenterOf(cutBounds);
                parts=parts.Select(p=>p with{X=p.X-c.X,Y=p.Y-c.Y}).ToArray();
                if(objects.ContainsKey(ArtId))artPose=artPose with{X=artPose.X-c.X,Y=artPose.Y-c.Y};
                if(objects.ContainsKey(TextId))textPose=textPose with{X=textPose.X-c.X,Y=textPose.Y-c.Y};
                SelectPart();automaticFit=true;
            }
            width.Text=(target/(units.SelectedIndex==0?25.4:1)).ToString("0.#####");
        }finally{busy=false;}
        Refresh();
    }
}

