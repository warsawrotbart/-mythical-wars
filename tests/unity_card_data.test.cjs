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
 assert.equal(data.version,1);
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
function webCatalog(){
 global.window=global;
 require("../card-catalog.js");
 return new Map(global.MW_CANONICAL_CARDS.map(c=>[c.cardId,c]));
}
