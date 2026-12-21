const fs=require('fs')
const game=require('../../Sources/tags.json')
const pick=require('../../Sources/game-candidates.json')
const crypto=require('crypto')
const seen=new Set(),titles=new Map()
const bin=fs.openSync('Assets/Graphics.bin','w')
const lines=[]
let position=0
const clean=s=>String(s||'').replaceAll('&amp;','&').replace(/[\t\r\n|]+/g,' ').trim()
function add(id,name,by,url,license,tags,search,rank,path){
 const norm=path.replace(/[^0-9ML.]/gi,'')
 const hash=crypto.createHash('sha256').update(norm).digest('hex')
 if(seen.has(hash))return
 seen.add(hash)
 const size=fs.writeSync(bin,path)
 lines.push([id,clean(name),clean(by),clean(url),license,tags.map(clean).join('|'),clean(search).slice(0,800),rank,position,size].join('\t'))
 position+=size
}
const featured=['333563','306105','277645','287933','303288','326424','281294','243305','312880','281597','333544','236836','278544','225194','230237','6894']
const banned=/\b(pin-up|potrace|fist|text only|wireframe|wrong|sample|original drawing of|gun|blade|bullet|blood|death|poison|horror|anime|hate|monster|cannabis|marijuana|erotic|cigarette|abstract geometric|cartoon head|porn|death|virus|abstract black frame|football|christmas balls? [0-9]+|nazi|demon|evil|devil|satan|skull|murder|weapon|zombie|tattoo gun|unicorn logo|font glyph|poop|fart|trump|obama|marvel|spongebob|mickey|disney|batman|naked|sexual|ass|sexy|xxx|swastika|war|sword|revolver|trademark|anime|cocaine|soldier|human anatomy|propaganda|corpse|nude|hitler|terrorist|vagina|penis|sex|drug|naked|swastika|logo|clipart issue|remix of|ai generated)\b/i
for(const p of fs.readdirSync('Sources').filter(s=>s.endsWith('.paths'))){
 let n=0
 for(let line of fs.readFileSync('Sources/'+p,'utf8').trim().split('\n')){
  if(!line)continue
  let a=JSON.parse(line),id=a.url?.split('/')[3],name=clean(a.title),search=(a.keywords||[]).join(' ')
  if(!/^\d+$/.test(id)||banned.test(name+' '+search)||name.length<4||name.length>77||/^\d+$/.test(name)||!/[a-z]/i.test(name))continue
  const base=name.toLowerCase().replace(/\d+/g,'').replace(/silhouette|black|white|variation|line art|clipart|no background|\W/g,'')
  if((titles.get(base)||0)>=5)continue
  titles.set(base,(titles.get(base)||0)+1)
  const f=featured.indexOf(id)
  let rank=f>=0?f:['280808','348155','325424','268851','301570','1234','236796','234250','1251'].includes(id)?17:/(floral|flourish|botanical|flower|wreath|orchid|vine|engraving|ornament|lotus|damask|calligraph|bird|florid|blossom|tree|snowflake|victorian|bouquet|dahlia|rose|mandala|fern|butterfly)/i.test(name)?60:140
  add('clip/'+id,name,a.author,a.url,'CC0',a.tags,search,rank,a.path)
  n++
 }
 console.log(p,n)
}
let count=0
for(let [id,i] of Object.entries(pick)){
 if(i.Rank===100&&(!i.Tags.some(t=>/Flowers|Leaves|Butterflies|Birds|Wildlife|Pets|Ocean|Decorative|Landscape|Love|Fantasy|Stars/.test(t))||i.Score<85))continue
 if(banned.test(i.Name)||/knife|trap|claw|attack|wound|warning|explosion|spear|burning|dagger|demon|slaughter|poison|evil|scepter|monster|angry|medusa|axe|whip|broken|crosshair|injur/.test(i.Name))continue
 let tags=game.icons[id.slice(4)]||[]
 add(id,i.Name,i.Author,'https://game-icons.net/1x1/'+id.slice(4)+'.html',['Viscious Speed','Zeromancer'].includes(i.Author)?'CC0':'CC BY 3.0',i.Tags,tags.join(' ')+' '+i.Keywords,i.Rank<100?20+i.Rank:200,'F1 '+i.Path);count++
}
fs.closeSync(bin)
fs.writeFileSync('Assets/Graphics.tsv',lines.join('\n'))
console.log('Includes',count,'from Game-icons.',lines.length,'total')
fs.copyFileSync('Sources/icons-master/license.txt','Assets/Illustration-credits.txt')
fs.appendFileSync('Assets/Illustration-credits.txt','\nGame-icons via https://github.com/game-icons/icons • CC BY 3.0 https://creativecommons.org/licenses/by/3.0/ or CC0 as marked. Backgrounds removed. Tag snapshot https://github.com/game-icons/icons/pull/1164\nOpenClipart via https://huggingface.co/datasets/nyuuzyou/openclipart • CC0 https://creativecommons.org/publicdomain/zero/1.0/ • adapted to single-color paths. Per-image credits in Graphics.tsv and SVG metadata.\n')
