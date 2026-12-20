const fs=require('fs'),readline=require('readline')
const dir='Sources/Review/'
const issues=new Set()
const fields=['fill','stroke']
async function review(){
for(let file of fs.readdirSync(dir).filter(f=>f.endsWith('.ndjson'))){
for await(const line of readline.createInterface({input:fs.createReadStream(dir+file),crlfDelay:Infinity})){
 const a=JSON.parse(line),key='clip/'+a.url.split('/')[3]
 const paint=new Set()
 for(const m of a.svg.matchAll(/\b(?:fill|stroke)(?:="|:\s*)([^;"\s]+)/g)){
    let value=m[1].toLowerCase().replace(/^#([a-f0-9])([a-f0-9])([a-f0-9])$/,'#$1$1$2$2$3$3')
    if(value==='none'||value==='transparent')continue
    if(value==='black')value='#000000'
    if(value==='white')value='#ffffff'
    paint.add(value)
 }
 // Color-dependent illustrations often lose defining features after conversion.
 const hasInk=[...paint].some(p=>/^#[01][0-9a-f][01][0-9a-f][01][0-9a-f]$/.test(p))
 if(paint.size>5||paint.size>=3&&!hasInk||paint.size>=2&&!hasInk&&!paint.has('#ffffff'))issues.add(key)
}
}
fs.writeFileSync(dir+'color-risk.json',JSON.stringify([...issues]))
console.log(issues.size)
}
review()
