// Writes tests/fixtures/unity_deck_rules.json: deck rules of the web (deck-model.js) that the C# DeckRules must repeat word for word.
// Cards are the Unity card data (export_unity_card_data.cjs), so the cases hold for card-data.json.
const fs=require('node:fs'),path=require('node:path');
const root=path.resolve(__dirname,'..');
const OUTPUT=path.join(root,'tests/fixtures/unity_deck_rules.json');
const model=require('../deck-model.js');
const CARD_DATA=JSON.parse(require('./export_unity_card_data.cjs').buildCardData());
const UNKNOWN_ID='NOP-999';

// Copy of the collection sort in deckgame.js:446 (renderCollection).
const byCollectionOrder=(a,b)=>Number(a.costValue??100)-Number(b.costValue??100)||a.name.localeCompare(b.name,"be");

function build(){
 const cards=CARD_DATA.cards,catalog=model.indexCatalog(cards,[]);
 const sorted=[...cards].sort(byCollectionOrder);
 const classes=[...model.CLASSES],heroClasses=CARD_DATA.heroes.map(h=>h.classId);
 const allowedFor=[...classes,'Нейтральная',''];
 const limit=c=>model.cardCopyLimit(c);
 const check=(name,classId,counts)=>{
  const r=model.validateDeck({classId,counts},catalog);
  return {name,classId,counts,ok:r.ok,total:r.total,errors:r.errors,warnings:r.warnings};
 };
 const add=(name,classId,counts,cardId)=>({name,classId,counts,cardId,reason:model.canAddCard({classId,counts},catalog.get(cardId),catalog)});
 // First card in collection order that the deck can take one more copy of.
 const addable=(classId,counts,extra=()=>true)=>sorted.find(c=>model.allowedForClass(c,classId)&&(counts[c.cardId]||0)<limit(c)&&extra(c));
 const checks=[],adds=[];
 for(const deck of CARD_DATA.decks)checks.push(check(deck.deckId,deck.classId,{...deck.counts}));
 for(const deck of CARD_DATA.decks)for(const cls of allowedFor)if(cls!==deck.classId)
  checks.push(check(deck.deckId+' с классом «'+cls+'»',cls,{...deck.counts}));
 for(const deck of CARD_DATA.decks){
  const base=deck.counts,id=deck.deckId,cls=deck.classId;
  const fewer={...base},first=Object.keys(fewer)[0];
  if(--fewer[first]===0)delete fewer[first];
  checks.push(check(id+' без одной карты',cls,fewer));
  const neutral=addable(cls,base,c=>c.classId==='Нейтральная');
  checks.push(check(id+' и ещё '+neutral.cardId,cls,{...base,[neutral.cardId]:(base[neutral.cardId]||0)+1}));
  checks.push(check(id+' и ZAV-001',cls,{...base,'ZAV-001':(base['ZAV-001']||0)+1}));
  const legendary=sorted.find(c=>c.rarityId==='legendary'&&model.allowedForClass(c,cls));
  checks.push(check(id+' и '+legendary.cardId+' ×2',cls,{...base,[legendary.cardId]:2}));
  const foreign=sorted.find(c=>c.classId!=='Нейтральная'&&!model.allowedForClass(c,cls));
  checks.push(check(id+' и чужая '+foreign.cardId,cls,{...base,[foreign.cardId]:1}));
  checks.push(check(id+' и неизвестная '+UNKNOWN_ID,cls,{...base,[UNKNOWN_ID]:1}));
  checks.push(check(id+' и запись 0 '+foreign.cardId,cls,{...base,[foreign.cardId]:0}));
  checks.push(check(id+' и запись −1 '+neutral.cardId,cls,{...base,[neutral.cardId]:-1}));
 }
 for(const cls of allowedFor)checks.push(check('пустая колода «'+cls+'»',cls,{}));
 // Cards without stats: none in the current data, a case appears as soon as one does.
 for(const c of cards)if(c.cardType==='creature'&&(c.attack==null||c.health==null)||c.cardType==='weapon'&&(c.attack==null||c.durability==null))
  checks.push(check(c.cardId+' без характеристик',heroClasses.find(cls=>model.allowedForClass(c,cls))||heroClasses[0],{[c.cardId]:1}));
 for(const cls of heroClasses)for(const c of cards)adds.push(add(c.cardId+' в пустую колоду «'+cls+'»',cls,{},c.cardId));
 for(const deck of CARD_DATA.decks){
  const cls=deck.classId,base={...deck.counts};
  const total=model.totalCards(deck);
  if(total===model.MAX_DECK)adds.push(add(deck.deckId+' полная',cls,base,addable(cls,base).cardId));
  const atLimit=Object.keys(base).find(k=>base[k]>=limit(catalog.get(k)));
  if(atLimit)adds.push(add(deck.deckId+' '+atLimit+' на пределе',cls,base,atLimit));
  adds.push(add(deck.deckId+' и неизвестная '+UNKNOWN_ID,cls,base,UNKNOWN_ID));
 }
 for(const cls of heroClasses){
  const legendary=sorted.find(c=>c.rarityId==='legendary'&&model.allowedForClass(c,cls));
  adds.push(add(legendary.cardId+' на пределе «'+cls+'»',cls,{[legendary.cardId]:1},legendary.cardId));
  const common=sorted.find(c=>limit(c)===2&&model.allowedForClass(c,cls));
  adds.push(add(common.cardId+' на пределе «'+cls+'»',cls,{[common.cardId]:2},common.cardId));
 }
 const lines=['{','"format":"mythical-wars-deck-rules-cases",','"version":1,','"classes":'+JSON.stringify(classes)+','];
 const sections={
  cards:cards.map(c=>({cardId:c.cardId,copyLimit:limit(c),allowed:allowedFor.filter(cls=>model.allowedForClass(c,cls))})),
  order:sorted.map(c=>c.cardId),
  checks,adds
 };
 const names=Object.keys(sections);
 names.forEach((name,i)=>{
  lines.push(JSON.stringify(name)+':[');
  sections[name].forEach((item,j,all)=>lines.push(JSON.stringify(item)+(j<all.length-1?',':'')));
  lines.push(i<names.length-1?'],':']');
 });
 return [...lines,'}',''].join('\n');
}
if(require.main===module){
 const text=build();
 fs.mkdirSync(path.dirname(OUTPUT),{recursive:true});
 fs.writeFileSync(OUTPUT,text);
 console.log('Written '+path.relative(root,OUTPUT)+', '+Buffer.byteLength(text)+' bytes.');
}
module.exports={build,OUTPUT};
