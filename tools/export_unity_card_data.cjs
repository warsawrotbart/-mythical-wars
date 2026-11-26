// Writes unity/Assets/MythicalWars/Data/card-data.json from the web card data.
// Card and token objects are copied verbatim: field order and absence are part of replay checksums.
const fs=require('node:fs'),vm=require('node:vm'),path=require('node:path');
const root=path.resolve(__dirname,'..');
const OUTPUT=path.join(root,'unity/Assets/MythicalWars/Data/card-data.json');
function catalog(){
 const context={window:{}};
 vm.runInNewContext(fs.readFileSync(path.join(root,'card-catalog.js'),'utf8'),context);
 return context.window;
}
function checkCard(card){
 for(const [field,value]of Object.entries(card))
  if(!(value===null||typeof value==='string'||Number.isSafeInteger(value)&&value>=0))
   throw Error('Unexpected value '+card.cardId+' '+field+': '+JSON.stringify(value));
 return card;
}
function buildCardData(){
 const {MW_CANONICAL_CARDS,MW_APPROVED_EXAMPLE_DECKS}=catalog();
 const {heroes}=require('../approved-test-content.js');
 const {TOKEN_DATA}=require('../battle-engine.js');
 const q010=require('../mw-q010-training.js');
 const q010Data=require('../mw-q010-data.js');
 // heroName and questId exist only on quest decks; they are copied when present.
 const deck=(d,deckId)=>({deckId,name:d.name,classId:d.classId,
  ...(d.heroName!==undefined&&{heroName:d.heroName}),...(d.questId!==undefined&&{questId:d.questId}),
  source:d.source,counts:d.counts});
 const quest={questId:q010Data.questId,hour:q010Data.hour,timerMs:q010.timerMs,opponentProfile:q010.opponentProfile,
  heroProfiles:[...q010.heroProfiles],playerDeckId:q010Data.playerDeckId,enemyDeckId:q010Data.enemyDeckId,
  enemyHeroName:q010Data.enemyHeroName,enemyClass:q010Data.enemyClass,enemyHealth:q010Data.enemyHealth,
  enemyArmor:q010Data.enemyArmor};
 const sections={
  cards:MW_CANONICAL_CARDS.map(checkCard),
  tokens:Object.values(TOKEN_DATA).map(checkCard),
  heroes:Object.entries(heroes).map(([classId,{id,name,health,armor}])=>({classId,id,name,health,armor})),
  decks:[...MW_APPROVED_EXAMPLE_DECKS.map(d=>deck(d,d.id)),...[q010.player,q010.opponent].map(d=>deck(d,d.deckId))],
  quests:[quest]
 };
 const lines=['{','"format":"mythical-wars-card-data",','"version":2,'];
 const names=Object.keys(sections);
 names.forEach((name,i)=>{
  lines.push(JSON.stringify(name)+':[');
  sections[name].forEach((item,j,all)=>lines.push(JSON.stringify(item)+(j<all.length-1?',':'')));
  lines.push(i<names.length-1?'],':']');
 });
 return [...lines,'}',''].join('\n');
}
if(require.main===module){
 const text=buildCardData();
 fs.mkdirSync(path.dirname(OUTPUT),{recursive:true});
 fs.writeFileSync(OUTPUT,text);
 console.log('Written '+path.relative(root,OUTPUT)+', '+Buffer.byteLength(text)+' bytes.');
}
module.exports={buildCardData,OUTPUT};
