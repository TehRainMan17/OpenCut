const fs=require('fs'),zlib=require('zlib')
const groups={
'Flowers':/flor(al|ish|es)|flower|rose\b|daisy|blossom|lily|tulip|peony|orchid|sunflower|hibiscus|bouquet|lavender|popp(y|ies)|dandelion|chrysanthemum|lotus/,
'Botanicals':/botanic|foliage|\bleaf|leaves|acorn|woodland|forest|palm tree|branches|oak tree|pine tree|birch|fern\b|mushroom|succulent|wheat|cactus|vine\b|ivy\b|tree of life/,
'Ornaments':/ornament|arabesque|calligraph|filigree|flourish|baroque|damask|scrollwork|art nouveau|celtic|tracery|decorative|vignette|paisley|henna|embellish/,
'Frames & borders':/frame\b|border\b|corner\b|wreath|divider|cartouche/,
'Mandala & lace':/mandala|doily|lace\b|rosette|quilt|guilloche|knotwork|sacred geometry/,
'Wildlife':/wildlife|\bdeer|stag\b|bear\b|\bfox\b|horse\b|moose|elk\b|lion\b|tiger\b|wolf\b|squirrel|bunny|rabbit|porcupine|giraffe|zebra|elephant|raccoon|hedgehog|panda|frog\b|koala/,
'Birds':/\bbird|hummingbird|eagle|feather|\bowl\b|sparrow|flamingo|parrot|peacock|dove\b|swan\b|heron|rooster|penguin|duck\b|falcon|raven\b/,
'Butterflies & bees':/butterfl|dragonfl|bumblebee|honeybee|\bbee\b|\bmoth\b|ladybug/,
'Coastal':/seashell|whale|dolphin|seahorse|sea turtle|lighthouse|sailboat|octopus|starfish|jellyfish|mermaid|coral reef|nautical/,
'Christmas':/christmas|snowflake|holly\b|reindeer|snowman|santa claus|nativity|mistletoe|xmas/,
'Celebrations':/valentine|wedding|birthday|halloween|pumpkin|easter|heart\b|bride\b|bridal/,
'Scenery':/landscape|mountain|sunset|village|farmhouse|countryside|skyline|cottage/,
'Fantasy':/\bdragon|fairy|unicorn|pegasus|phoenix|enchanted|griffin/,
'Pets':/\bcat\b|kitten|puppy|\bdog\b|dachshund|poodle|terrier|retriever|labrador/,
'Vintage':/victorian|engraving|woodcut|antique|vintage illustration|etching|vintage design/,
}
const extra=require("./Subjects.cjs")
async function extract(i){
let out=fs.createWriteStream('Sources/Review/selected'+i+'.ndjson')
const input=fs.createReadStream('Sources/clip'+i+'.zst',{highWaterMark:1024*512}).pipe(zlib.createZstdDecompress({chunkSize:262144}))
input.setEncoding('utf8')
let records=0;let tail='',num=0,kept=0,skip=false
for await(let buf of input){
 let lines=(tail+buf).split('\n');records+=lines.length-1;tail=lines.pop()
 if(skip&&lines.length){lines.shift();skip=false}
 if(tail.length>1800000){tail='';skip=true}
 for(let line of lines){
  num++;if(line.length>1200000||!line)continue
  let r=JSON.parse(line),svg=r.svg_content||'',txt=(r.title+' '+(r.tags||[]).join(' ')).toLowerCase()
  if(r.license!='CC0'||!svg||/logo|politic|porn|nude|weapon|\bnazi|erotic|blood|\bgun\b|swastika|skull|death|horror|dead|evil|trademark|flag\b|emoji|avatar|\bicon\b|\bai\b|midjourney|stable diffusion|generative|dall-e|pixel art|pixelart|minecraft|clipart issue|pd_issue|placeholder|user interface|emoticon|wireframe|nsfw|\bsex\b|political|rasterized|\bxxx\b|military|\bdummy\b|captcha|\bcorpse\b|wallpaper|vectorized photo|map of|street sign|\bporn\b|silhouette font|\bbutton\b|\bemoji\b/.test(txt))continue
  let tags=Object.keys(groups).filter(k=>groups[k].test(txt))
  for(let k in extra)if(extra[k].test(txt)&&!tags.includes(k))tags.push(k)
  if(!tags.length||/<(image|script|foreignObject|text|use|pattern|mask)\b|url\(#|<!ENTITY/i.test(svg)||!/<path\b/.test(svg))continue
  const paths=svg.match(/<path\b[^>]*>/g)||[]
  if(paths.length>420||paths.join('').length<650||paths.join('').length>165000)continue
  kept++
  out.write(JSON.stringify({title:r.title,author:r.artist_name,url:r.page_url,tags,keywords:r.tags,svg})+'\n')
 }
}
out.end();console.log(i,records,kept);fs.writeFileSync("Sources/Review/"+i+".json",JSON.stringify({records,kept}))
}
extract(process.argv[2])

