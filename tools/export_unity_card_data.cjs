// Writes the Unity catalog from the checked-in Unity data snapshot and approved library rows.
// Card and token objects are copied verbatim: field order and absence are part of replay checksums.
const fs=require('node:fs'),path=require('node:path');
const root=path.resolve(__dirname,'..');
const OUTPUT=path.join(root,'unity/Assets/MythicalWars/Data/card-data.json');
const SNAPSHOT=path.join(root,'integration-data/unity-card-data.snapshot.json');
function checkCard(card){
 for(const [field,value]of Object.entries(card))
  if(!(value===null||typeof value==='string'||Number.isSafeInteger(value)&&value>=0))
   throw Error('Unexpected value '+card.cardId+' '+field+': '+JSON.stringify(value));
 return card;
}
function buildCardData(){
 const data=JSON.parse(fs.readFileSync(SNAPSHOT,'utf8'));
 if(data.format!=='mythical-wars-card-data'||data.version!==2)
  throw Error('Unsupported Unity catalog snapshot format');
 for(const section of ['cards','tokens','heroes','decks','quests'])
  if(!Array.isArray(data[section]))throw Error('Missing snapshot section: '+section);
 const cardIds=new Set();
 for(const card of [...data.cards,...data.tokens]){
  checkCard(card);
  if(!card.cardId||cardIds.has(card.cardId))throw Error('Duplicate or missing snapshot card ID: '+card.cardId);
  cardIds.add(card.cardId);
 }
 return applyApprovedTestCards(data);
}
function serializeCardData(sections){
 const lines=['{','"format":"mythical-wars-card-data",','"version":2,'];
 const names=Object.keys(sections);
 names.forEach((name,i)=>{
  lines.push(JSON.stringify(name)+':[');
  sections[name].forEach((item,j,all)=>lines.push(JSON.stringify(item)+(j<all.length-1?',':'')));
  lines.push(i<names.length-1?'],':']');
 });
 return [...lines,'}',''].join('\n');
}
// Apply the approved library rows without
// replacing the integrated Unity campaign.
function applyApprovedTestCards(current){
 const approval=require('../integration-data/approved-unity-test-cards-2026-12-03.json');
 const cards=new Map(current.cards.map(card=>[card.cardId,card]));
 for(const card of approval.cards)cards.set(card.cardId,checkCard(card));
 for(const [id,ability] of Object.entries(approval.abilityOverrides??{})){
  if(!cards.has(id))throw Error('Missing card for ability override: '+id);
  cards.set(id,checkCard({...cards.get(id),ability}));
 }
 for(const id of approval.approvedExistingCards){
  if(!cards.has(id))throw Error('Missing approved card: '+id);
  cards.set(id,{...cards.get(id),status:'Допущено к тестам'});
 }
 const decks=new Map(current.decks.map(deck=>[deck.deckId,deck]));
 for(const deck of approval.decks){
  const updated={...decks.get(deck.deckId),...deck};
  if(!updated.classId||!updated.name)throw Error('Missing base deck: '+deck.deckId);
  if(Object.values(updated.counts).reduce((sum,count)=>sum+count,0)!==30)
   throw Error('Deck must contain 30 cards: '+deck.deckId);
  for(const [id,count] of Object.entries(updated.counts)){
   const card=cards.get(id);
   if(!card||!Number.isInteger(count)||count<1||count>card.maxCopies||
      ![updated.classId,'Нейтральная'].includes(card.classId))
    throw Error('Invalid card in deck '+deck.deckId+': '+id);
  }
  decks.set(updated.deckId,updated);
 }
 const tokens=new Map(current.tokens.map(token=>[token.cardId,token]));
 // Drop the temporary local IDs used before the library rows were verified.
 if(tokens.get('TKN-017')?.name==='ВАЎЧАНЯ')tokens.delete('TKN-017');
 if(tokens.get('TKN-018')?.name==='ЗЛОСНАЯ РАСЛІНА')tokens.delete('TKN-018');
 for(const token of approval.tokens??[])tokens.set(token.cardId,checkCard(token));
 return serializeCardData({cards:[...cards.values()],tokens:[...tokens.values()],heroes:current.heroes,decks:[...decks.values()],quests:current.quests.map(quest=>quest.questId==="Q010"?{...quest,enemyHeroName:"Іван-Дараган"}:quest)});
}
if(require.main===module){
 const mode=process.argv[2];
 if(mode&&mode!=='--approved-test')throw Error('Unknown mode: '+mode);
 const text=buildCardData();
 fs.mkdirSync(path.dirname(OUTPUT),{recursive:true});
 fs.writeFileSync(OUTPUT,text);
 console.log('Written '+path.relative(root,OUTPUT)+', '+Buffer.byteLength(text)+' bytes.');
}
module.exports={buildCardData,applyApprovedTestCards,OUTPUT};
