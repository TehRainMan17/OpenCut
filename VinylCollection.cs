using System;
using System.Linq;
using System.Windows.Media;

partial class Studio{
    void AddVinylSeries(){
        void Cut(int slot,int type,string text,string art,string font,string ink,double inches,int version){
            var d=new Design(items[type].Recipe,text,art,font,inches*25.4,0,0,75,ink,false,null,150,false,type,Edition:version);
            ideas.Insert(slot,new(type is 0 or 4?"Iron-on studio":"Vinyl studio",d));
        }
        Cut(3,5,"Wild honey","clip/223498","Cookie","#4C2C19",3.5,2);
        Cut(7,4,"In flight","clip/267345","Courgette","#243D43",8,3);
        Cut(11,0,"Sea change","sailboat","Righteous","#234760",8,4);
        Cut(15,3,"The Millers","clip/248859","Berkshire Swash","#244E3C",8,5);
    }
    static Geometry Emblem(int version,Geometry source){
        Geometry P(string data)=>Geometry.Parse(data);
        Geometry g;
        if(version==2){
            g=Fit(source,32,6,36,33);
            var hex=P("M0 7L4 0H12L16 7 12 14H4Z");
            var cell=Minus(hex,Fit(hex,1.6,1.5,12.8,11));
            foreach(var (x,y) in new[]{(1,17),(14,9),(14,25),(83,17),(70,9),(70,25)})
                g=Join(g,MoveShape(cell,x,y));
        }else if(version==3){
            g=Fit(source,17,0,66,58);
            var spark=P("M5 0Q6 4 10 5Q6 6 5 10Q4 6 0 5Q4 4 5 0Z");
            foreach(var (x,y,r) in new[]{(0,21,10),(11,9,6),(7,42,5),(88,34,12),(84,18,6),(76,48,5)})
                g=Join(g,Fit(spark,x,y,r,r));
        }else if(version==4){
            g=Fit(source,30,6,40,35);
            var ring=Minus(Dot(50,39,39),Dot(50,39,37));
            g=Join(g,Minus(ring,Box(0,39,100,60)));
            for(int i=-4;i<=4;i++)g=Join(g,TurnShape(Box(49,-9,2,6,1),i*19,50,39));
            for(int i=0;i<3;i++){
                var wave=P("M0 4Q10 -1 20 4T40 4T60 4T80 4T100 4L100 7Q90 2 80 7T60 7T40 7T20 7T0 7Z");
                g=Join(g,Fit(wave,8*i,43+7*i,100-16*i,6));
            }
        }else{
            var sprig=Fit(source,0,0,48,32);
            g=Join(sprig,MapCut(sprig,1,100,0,true));
            g=Join(g,Dot(50,28,1.5));
        }
        return g;
    }
}
