const fs=require('fs')
const dir='Sources/icons-master/'
const names=['Andy Meneely','Aussiesim','Carl Olsen','Caro Asercion','Cathelineau','Catsu','DarkZaitzev','Delapouite','Faithtoken','Felbrigg','GeneralAce135','Guard13007','HeavenlyDog','Irongamer','John Colburn','John Redman','Kier Heyl','Lorc','Lord Berandas','Lucas','Pepijn Poolman','Pierre Leducq','PriorBlue','Quoting','Rihlsul','Sbed','SeregaCthtuf','Skoll','Sparker','SpencerDub','Starseeker','Viscious Speed','Willdabeast','Zajkonur','Zeromancer']
const themes={
'Flowers':'flower flowers rose daisy lotus dandelion lily blossom sunflower',
'Leaves & trees':'tree trees evergreen forest plant fern branch root roots leaf leaves pine oak acorn ivy maple vines vine sprout cactus shrub seedling growth jungle bamboo bonsai mushroom palm log moss grass clover wheat',
'Butterflies & bugs':'butterfly dragonfly insect bee wasp ladybug moth beetle spider web ant honeycomb honey snail cricket mantis scorpion',
'Birds & feathers':'bird birds feather feathers wing winged wings duck eagle owl swan raven goose falcon hawk pelican sparrow nest kiwi chicken rooster parrot crow dove turkey hummingbird vulture seagull penguin ostrich crane',
'Wildlife':'deer elk stag fox wolf bear bat moose tiger lion panther monkey raccoon panda skunk giraffe porcupine camel mammoth elephant bison antelope zebra kangaroo rabbit lizard squirrel rat frog gecko snake cobra python crocodile rhino boar gorilla koala hedgehog otter tortoise snail animal dinosaur dinosaur dinosaur antlers direwolf',
'Pets & farm':'kitten cat dog hound paw rabbit bunny horse hoof pig piggy cow bull sheep goat pony lamb mouse hamster donkey piglet farm horseshoe chicken cattle stallion ducks shepherd',
'Ocean life':'fish whale dolphin shark crab shell seashell starfish octopus seahorse turtle jellyfish lobster coral sea stingray manta eel oyster clam squid shrimp tentacles scallop salmon',
'Landscape':'mountain mountains volcano valley hills landscape waterfall beach island river lake desert cave cliff forest waterfall wave waves ocean reef sunset sunrise camp camping tent waterfall pine palm forest cactus peaks sun cloud lighthouse',
'Decorative':'swirl twirl knot triskelion emblem ornate ribbon ribbons scallop spiral pattern crescents trefoil triskele rosette fleur heraldry ornament fractal curls petals tile flourish interlaced laurel filigree',
'Stars & sky':'sun moon stars star planet galaxy sunburst solar sky lunar rainbow comet eclipse constellation crescent sparkle space clouds cloud storm lightning snowflake snowflakes snow wind tornado weather saturn',
'Love & celebrations':'wedding heart hearts bride groom cake cupcakes balloon balloons party love valentine champagne diamond gift present celebration christmas santa snowman candy bow bell candle fireworks birthday holly',
'Fantasy':'dragon dragons griffin phoenix fairy mermaid unicorn wizard magic mythical fantasy elf witch castle fairy king queen princess crown knight goblin unicorn pegasus mermaid dwarf spell crystal wizard',
'Food & drink':'bottle beer food drink apple fruit berries strawberry tomato flour carrot bread egg cake soup cheese pie chili cook kitchen coffee honey tea wine grape grapes corn potatoes potato meat steak fish lemon cherry banana cookie candy orange pizza pear peach mushroom wheat bowl rice sushi sandwich pepper mug cup fork spoon glass meal cheese ham chocolate bread skullcake barbecue watermelon milk garlic chocolate',
'Music & making':'music musical guitar violin drum flute sound microphone piano trumpet harp dance song saxophone art paint palette paintbrush brush book books writing paper pencil fountain scroll quill feather scissors sew sewing needle yarn tools knitting craft camera film',
'Travel & places':'road compass globe plane ship shipwreck boat anchor sail sailboat travel car truck bus train bicycle wheel bike map flag village city gate building buildings tower bridge barn home house cabin castle church factory windmill temple pyramid ruins rocket airplane helicopter submarine aircraft harbor harbour transport shipwreck',
'Sports':'soccer tennis ball volleyball baseball basketball football sport sports hockey golf running runner boxing rugby cricket surfing ski skiing swim swimming olympic medal trophy stadium cycling archery',
'Gems & fashion':'gem crystal gold ring jewel diamond jewelry jewellery necklace pearl emerald sapphire hat crown dress shirt boot boots glove belt cloak mask glasses armor helmet shoe shoes scarf clothes clothing fashion hair headband',
'Tools & technology':'gear gears cog cogs wheel machine battery cable energy robot power computer chip technology mechanical engine hammer wrench screwdriver drill key lock chain science microscope dna heartpulse syringe flask medicine lab electric lightning phone radio tv satellite camera light lamp torch',
'Figures':'person face head hands hand arm leg eye eyes people man woman baby body beard mouth nose brain skeleton skull human foot finger fist heart bones ninja pirate',
'Adventure gear':'sword swords knife blade mace spear shield axe hammer gun pistol rifle bow arrow arrows cannon bomb grenade crossbow dagger sabre saber staff weapon weapons katana bow war armor battle military tank attack',
'Spooky':'skull spider ghost monster horror halloween witch pumpkin spooky zombie skeleton vampire bones bat demon evil grave haunted coffin vampire werewolf devil eyeball',
'Games & symbols':'dice card clubs diamonds hearts spades chess pawn token coins coin cards dice domino board puzzle cube circle square triangle shape symbol sign rune button lock cross shield flag target token arrow pointer badge star'
}
const aliases={'Flowers':'floral botanical garden bloom','Leaves & trees':'botanical plants garden woodland nature','Butterflies & bugs':'insects garden critters pollinators','Wildlife':'animals forest woodland safari nature','Birds & feathers':'animal nature flight','Ocean life':'beach nautical animals marine water','Pets & farm':'animals farmhouse pet country','Landscape':'scenery outdoors nature','Love & celebrations':'romance holiday valentines','Decorative':'ornamental abstract flourish pattern'}
const spotlight='rose butterfly-flower barn-owl deer-head lotus-flower hummingbird wolf-howl sunflower fox-head butterfly curling-vines lion eagle-head tree-roots sea-turtle feather dragonfly monstera-leaf fairy-wings seahorse ginkgo-leaf pine-tree vine-flower unicorn owl swan fox maple-leaf daisy knot willow-tree bee dandelion-flower moon lotus'.split(' ')
let art={}
for(const file of fs.readdirSync(dir,{recursive:true}).filter(x=>x.endsWith('.svg'))){
 let [folder,base]=file.replaceAll('\\','/').split('/')
 if(['badges','various-artists'].includes(folder))continue
 const author=names.find(n=>n.replaceAll(' ','').toLowerCase()==folder.replaceAll('-','').replace('lucasms','lucas'))
 if(!author)throw Error(folder)
 let xml=fs.readFileSync(dir+file,'utf8')
 let path=xml.match(/<path fill="#fff" d="([^"]+)"/)?.[1]
 if(!path||xml.includes('transform='))continue
 let name=base.slice(0,-4),tokens=name.split('-')
 let tags=Object.keys(themes).filter(t=>tokens.some(k=>themes[t].split(' ').includes(k)))
 if(!tags.length)tags=['More designs']
 let rank=spotlight.indexOf(name)
 const count=(path.match(/[0-9]+(?:\.[0-9]+)?/g)||[]).length
 art['art/'+folder+'/'+name]={Name:name.replaceAll('-',' '),Author:author,Tags:tags,Keywords:[...new Set(tags.map(t=>aliases[t]||'').join(' ').split(' '))].join(' '),Rank:rank<0?100:rank,Score:count,Path:path}
}
fs.writeFileSync('Sources/game-candidates.json',JSON.stringify(art))
