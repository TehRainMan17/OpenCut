const fs=require('fs'), zlib=require('zlib'), readline=require('readline')
const dir='Sources/Review/',base='Sources/Base/'
const clean=s=>String(s||'').replaceAll('&amp;','&').replace(/[\t\r\n|]+/g,' ').trim()
const banned=/\b(original drawing of|pin.up|text only|politic\w*|extremist|fascis\w*|drugs?|knives|bikini|drunk|tobacco|smoking|cannabis|pot leaf|marijuana|tattoo gun|murder|violence|violent|bloo?dy|hate|communis\w*|soviet|cartoon head|devil|terror\w*|communism|socialism|republican|democrat|election|slavery|torture|demon|anti\w*fascist|army|wwii|russia|ukraine|horror|nazi|corpse|obama|trump|gun|propaganda|war|bible violence|rifle|weapon|nightmare|slave|racist|arab spring|swastika|crime|sexy|bikini|fetish|naked|human anatomy|breasts?|dildo|erotic|nudes?|nsfw|sexual|sex|suicide|gore|penis|vagina|ass|hell|shit|fuck\w*|bitch|poo|poop|fart|nipple|genital\w*|spam|virus|clipart issue|source unknown|pd issue|remix of|sample|watermark|tutorial|avatar|clipart requests?|blank|wireframe|potrace|pictograms?|signage|test|arrows?|flags?|street signs?|badge|facebook|apple logo|logo|button|cartoon network|super mario|star wars|pokemon|pikachu|disney|mickey|google|discord|pixar|minecraft|marvel|batman|superman|spongebob|twitter|gnu|ubuntu|linux|font glyph|ai generated|copyright|wikimedia logo|emoji|emoticon|video game|stock photo|placeholders?|browser|app icon|file format|qr code|barcode|recycle|diagram|flowchart|3d render|color wheel|calendar|chess|playing cards?|cut here|map of|symbol for|heraldry shield|cartographic|chemical|silhouette set|spreadsheet)\b/i
const cache=new Map(),names=new Map(),accepted=new Map()
let bytes=0,checked=0
const counts={legacy:0,duplicate:0,metadata:0,shape:0,series:0,added:0}
const rows=[]
const bin=fs.openSync(dir+'Graphics.bin','w')
function silhouette(s){
 // Sample the filled paths on a regular grid using the original winding rule.
 let segments=s.slice(3).split('M'),height=0,width=0,total=0,small=0,length=0,nodes=0
 const rings=[]
 for(let j=1;j<segments.length;j++){
    const v=segments[j].match(/-?\d+(?:\.\d+)?/g)
    if(!v||v.length<6)continue
    let pts=v.map(Number),a=0
    for(let i=0,prev=pts.length-2;i<pts.length;prev=i,i+=2){
      let x=pts[i],y=pts[i+1],u=pts[prev],w=pts[prev+1]
      width=Math.max(width,x);height=Math.max(height,y)
      length+=Math.hypot(x-u,y-w)
      a+=u*y-w*x
    }
    if(Math.abs(a)<10)small++
    nodes+=pts.length/2;rings.push(pts)
 }
 if(!(width>0&&height>0))return null
 const pixels=new Uint32Array(32),cross=Array.from({length:32},()=>[])
 let ones=0
 for(const pts of rings){
    for(let i=0,prev=pts.length-2;i<pts.length;prev=i,i+=2){
      const x=pts[i],y=pts[i+1],u=pts[prev],w=pts[prev+1]
      if(y==w)continue
      const first=Math.max(0,Math.ceil(32*Math.min(y,w)/height-.5)),last=Math.min(32,Math.ceil(32*Math.max(y,w)/height-.5))
      for(let r=first;r<last;r++){
        const cx=x+((r+.5)*height/32-y)*(u-x)/(w-y)
        cross[r].push((Math.max(0,Math.min(32,Math.ceil(32*cx/width-.5)))<<1)+(y>w?1:0))
      }
    }
 }
 for(let y=0;y<32;y++){
    let k=0,prev=0
    for(const hit of cross[y].sort((a,b)=>a-b)){
      const pos=hit>>1
      if((s[1]=='0'?k&1:k)!=0)for(let x=prev;x<pos;x++){pixels[y]|=1<<x;ones++}
      k+=(hit&1)?1:-1;prev=pos
    }
 }
 return {pixels,ones,aspect:Math.round(Math.log(width/height)*16),nodes,small,loops:rings.length,length}
}
function similar(info,id,series=false){
 const {pixels,ones,aspect}=info,limit=series?Math.min(70,Math.round(ones*.18)):Math.min(23,Math.round(ones*.065))
 for(let a=aspect-1;a<=aspect+1;a++){
   let list=cache.get(a)||[]
   for(let entry of list){
     if(Math.abs(entry.ones-ones)>limit)continue
     let diff=0
     for(let r=0;r<32&&diff<=limit;r++){
        let v=pixels[r]^entry.pixels[r]
        v-=(v>>>1)&0x55555555
        v=(v&0x33333333)+((v>>>2)&0x33333333)
        diff+=(((v+(v>>>4))&0x0f0f0f0f)*0x01010101)>>>24
     }
     if(diff<=limit)return true
   }
 }
 if(!cache.has(aspect))cache.set(aspect,[])
 cache.get(aspect).push({ones,pixels})
 return false
}
function emit(a,path,legacy){
 const {key,name,by,url,license,tags,search,rank}=a
 const info=path.startsWith('F')&&key.startsWith('clip/')?silhouette(path):null
 const family=name.toLowerCase().replace(/\b(variation|silhouette|black|white|derivative|line art|clipart|version|no background|design|by|series|part|bw|art)\b|[\d\W]+/g,'')
 const count=names.get(family)||0
 if(!legacy){
   if(!info||info.ones<65||info.ones>790||info.nodes<165||info.small>15&&info.small>info.loops*.26||info.length>30500||info.loops>210||info.length<1200||info.loops<2&&info.ones>625){counts.shape++;return}
   if(count>=10&&!/(flor|flower|ornament|divider|wreath|lace|mandala|butterfly|butterflies|buttercup|rose|fern|sunflower|botanical|frame|dragon|quilt|star|snowflake|celtic|octopus|heart|fish|bird|dog|cat|horse|leaf|tree|petal|elephant|pattern|vase|flourish|scallop|banner|bunny|border|corner|vine|heron|sea|branch|woodcut)/.test(family)){counts.series++;return}
 }
 if(info&&similar(info,key,count>=10)&&!legacy){counts.duplicate++;return}
 names.set(family,count+1)
 const score=info?Math.round(info.loops*1.9+info.length/150+info.small*2):Math.round(path.length/120)
 const buf=zlib.deflateRawSync(path,{level:1})
 const n=fs.writeSync(bin,buf)
 const row=[key,clean(name),clean(by),clean(url),license,tags.map(clean).join('|'),clean(search).slice(0,640),rank,bytes,n,score,path.length]
 rows.push(row);accepted.set(key,row);bytes+=n
 counts[legacy?'legacy':'added']++
}
async function build(){
 const old=fs.openSync(base+'Graphics.bin','r')
 for(let line of fs.readFileSync(base+'Graphics.tsv','utf8').trim().split('\n')){
    const [key,name,by,url,license,tags,search,rank,offset,size]=line.split('\t')
    const data=Buffer.alloc(+size);fs.readSync(old,data,0,+size,+offset)
    emit({key,name,by,url,license,tags:tags.split('|'),search,rank},data.toString(),true)
 }
 fs.closeSync(old)
 const files=Array.from({length:18},(_,i)=>'selected'+String(i).padStart(2,'0')+'.paths')
 for(let file of files){
   for(let t=0;!fs.existsSync(dir+file);t++){if(t>600)throw Error(file);await new Promise(resolve=>setTimeout(resolve,2000))}
   for await(const line of readline.createInterface({input:fs.createReadStream(dir+file),crlfDelay:Infinity})){
      const a=JSON.parse(line),id=a.url?.split('/')[3],key='clip/'+id
      checked++
      if(accepted.has(key)){
        const row=accepted.get(key);row[5]=[...new Set(row[5].split('|').concat(a.tags))].join('|');continue
      }
      let name=clean(a.title),search=(a.keywords||[]).join(' ')
      if(!/^\d+$/.test(id)||banned.test(name+' '+search)||name.length<3||name.length>76||!/[A-Za-z]{3}/.test(name)||/^(untitled|drawing|image|vector|design|object|doodle|art|svg|clip art|people|abstract|person|figure|example|animal|model|graphic|silhouette|shape|color|man|woman)\s*\d*$/i.test(name)){counts.metadata++;continue}
      let tags=a.tags.filter(t=>t!='Line art')
      if(!tags.length&&(!/silhouette|paper cut|engraving|stencil|linocut|woodcut|ink drawing|hand drawn/i.test(name+' '+search)||a.path.length<7500)){counts.metadata++;continue}
      const rank=/ornament|blossom|spring|botanic|deer|butterfl|wreath|lace|bouquet|rose\b|flower|floral|hummingbird|feather|vintage|wildlife|christmas|snowflake|tree of life|vine|garden|dahlia/i.test(name)?68:tags.length?165:220
      emit({key,name,by:a.author,url:a.url,license:'CC0',tags:a.tags,search,rank},a.path,false)
   }
   console.log(file,rows.length);fs.writeFileSync(dir+"partial.tsv",rows.map(r=>r.join("\t")).join("\n"))
 }
 fs.closeSync(bin)
 fs.writeFileSync(dir+'Graphics.tsv',rows.map(r=>r.join('\t')).join('\n'))
 const result={archives:files.length,checked,counts,total:rows.length,bytes}
 fs.writeFileSync(dir+'report.json',JSON.stringify(result,null,2));console.log(result)
}
build()


