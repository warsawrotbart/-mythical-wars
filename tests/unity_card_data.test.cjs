"use strict";
const test=require("node:test");
const assert=require("node:assert/strict");
const fs=require("node:fs");
const {buildCardData,OUTPUT}=require("../tools/export_unity_card_data.cjs");
const engine=require("../battle-engine.js");
const model=require("../deck-model.js");
const text=fs.readFileSync(OUTPUT,"utf8").replace(/\r\n/g,"\n");
const data=JSON.parse(text);
const catalog=new Map(data.cards.map(c=>[c.cardId,c]));
const ZAV=/^ZAV-/;
test("Unity card data is exactly what the exporter builds from the web data",()=>{
 assert.ok(text===buildCardData(),"run: node tools/export_unity_card_data.cjs");
});
test("Unity card data holds every card, token, hero and starting deck",()=>{
 assert.equal(data.format,"mythical-wars-card-data");
 assert.equal(data.version,2);
 assert.equal(data.cards.length,167);
 assert.equal(catalog.size,167);
 assert.deepEqual(data.tokens.map(t=>t.cardId),["TKN-001","TKN-002","TKN-003","TKN-004","TKN-006","TKN-005",
  "TKN-007","TKN-008","TKN-009","TKN-010","TKN-011"]);
 assert.deepEqual(data.heroes.map(h=>h.id),["ragvalod","velimir","chernobog"]);
 assert.deepEqual(data.decks.map(d=>d.deckId),["sample-warrior","sample-warlock","sample-necro",
  "D_START_MILITIA","D_TRAINING_WARRIOR"]);
});
test("a battle started from Unity data holds the same card definitions, byte for byte",()=>{
 for(const a of data.decks)for(const b of data.decks){
  const expected={};
  for(const deck of [a,b])for(const id of Object.keys(deck.counts))expected[id]=catalog.get(id);
  for(const card of data.cards)if(ZAV.test(card.cardId)&&!expected[card.cardId])expected[card.cardId]=card;
  for(const token of data.tokens)expected[token.cardId]=token;
  const state=engine.makeGame(a,b,webCatalog(),{seed:1,firstPlayer:0});
  assert.equal(JSON.stringify(expected),JSON.stringify(state.cards),a.deckId+" / "+b.deckId);
 }
});
test("all five decks are valid on Unity data",()=>{
 const index=model.indexCatalog(data.cards,[]);
 for(const deck of data.decks){
  const result=model.validateDeck(deck,index);
  assert.deepEqual(result.errors,[],deck.deckId);
  assert.equal(result.total,30);
 }
});
test("Q010 decks carry the web hero name and quest id, other decks do not",()=>{
 const q010Data=require("../mw-q010-data.js");
 for(const deck of data.decks){
  const web=q010Data.decks.find(d=>d.deckId===deck.deckId);
  assert.equal(deck.heroName,web?.heroName,deck.deckId);
  assert.equal(deck.questId,web?.questId,deck.deckId);
 }
 assert.deepEqual(data.decks.filter(d=>d.questId).map(d=>d.deckId),["D_START_MILITIA","D_TRAINING_WARRIOR"]);
});
test("Unity quest section equals the web Q010 data field by field",()=>{
 const q010Data=require("../mw-q010-data.js");
 const q010=require("../mw-q010-training.js");
 assert.equal(data.quests.length,1);
 assert.deepEqual(data.quests[0],{questId:q010Data.questId,hour:q010Data.hour,timerMs:q010.timerMs,
  opponentProfile:q010.opponentProfile,heroProfiles:[...q010.heroProfiles],playerDeckId:q010Data.playerDeckId,
  enemyDeckId:q010Data.enemyDeckId,enemyHeroName:q010Data.enemyHeroName,enemyClass:q010Data.enemyClass,
  enemyHealth:q010Data.enemyHealth,enemyArmor:q010Data.enemyArmor});
 assert.deepEqual(Object.keys(data.quests[0]),["questId","hour","timerMs","opponentProfile","heroProfiles",
  "playerDeckId","enemyDeckId","enemyHeroName","enemyClass","enemyHealth","enemyArmor"]);
});
test("a Q010 battle started like deckgame.js gives the quest opponent and a plain player hero",()=>{
 const quest=data.quests[0];
 const deck=id=>data.decks.find(d=>d.deckId===id);
 const a=deck(quest.playerDeckId),b=deck(quest.enemyDeckId);
 // Same options as deckgame.js startBattle for Q010 with the default "floor" time mode.
 const state=engine.makeGame(structuredClone(a),structuredClone(b),webCatalog(),{timeMode:"floor",hour:quest.hour,
  heroNames:[undefined,b.heroName],heroProfiles:[...quest.heroProfiles]});
 assert.equal(state.time,quest.hour);
 assert.equal(state.players[1].heroName,quest.enemyHeroName);
 assert.equal(state.players[1].classId,quest.enemyClass);
 assert.equal(state.players[1].health,quest.enemyHealth);
 assert.equal(state.players[1].armor,quest.enemyArmor);
 assert.equal(state.players[0].heroName,a.classId);
 assert.equal(state.players[0].armor,0);
});
function webCatalog(){
 global.window=global;
 require("../card-catalog.js");
 return new Map(global.MW_CANONICAL_CARDS.map(c=>[c.cardId,c]));
}
