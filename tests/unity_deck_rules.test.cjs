"use strict";
const test=require("node:test");
const assert=require("node:assert/strict");
const fs=require("node:fs");
const {build,OUTPUT}=require("../tools/export_unity_deck_rules.cjs");
const model=require("../deck-model.js");
const text=fs.readFileSync(OUTPUT,"utf8").replace(/\r\n/g,"\n");
const fixture=JSON.parse(text);
const cardData=JSON.parse(require("../tools/export_unity_card_data.cjs").buildCardData());
// Every reason validateDeck and canAddCard can give, in source order. null marks reasons the Unity data cannot reach
// (design.md, "API и типы"); stats checks are required only while the card data holds such a card.
const noStats=type=>!cardData.cards.some(c=>c.cardType===type&&(c.attack==null||(type==="creature"?c.health:c.durability)==null));
const CHECK_REASONS=[
 [/^Выберите утверждённый класс героя\.$/],
 [/^В колоде должно быть ровно 30 карт\. Сейчас: \d+\.$/],
 [/^Некорректное количество: \S+$/],
 [/^Карта \S+ отсутствует в библиотеке\.$/],
 [/^.+ \(\S+\): карта другого класса\.$/],
 [/^.+: \d+ шт\., допустимо \d+\.$/],
 [/^.+: не заполнены атака или здоровье\.$/,noStats("creature")],
 [/^.+: не заполнены атака или прочность\.$/,noStats("weapon")],
 null, // неизвестный тип карты: CardType is an enum
 [/^.+: отсутствует стоимость\.$/],
 null, // требуется ключевая карта: no requiresCardId in the data
 null  // локальная карта: no local cards in Unity
];
const ADD_REASONS=["Карта не найдена.","Карта другого класса.","Достигнут предел копий.","В колоде уже 30 карт."];
const WARNING="Фракционные ограничения и требования ключевых карт без структурированного поля в исходной таблице не проверяются.";
test("deck rule cases for Unity are exactly what the exporter builds from deck-model.js",()=>{
 assert.ok(text===build(),"run: node tools/export_unity_deck_rules.cjs, then the EditMode tests");
});
test("deck rule cases cover every card, class and the collection order",()=>{
 assert.equal(fixture.format,"mythical-wars-deck-rules-cases");
 assert.equal(fixture.version,1);
 assert.deepEqual(fixture.classes,model.CLASSES);
 assert.deepEqual(fixture.cards.map(c=>c.cardId),cardData.cards.map(c=>c.cardId));
 assert.deepEqual([...fixture.order].sort(),cardData.cards.map(c=>c.cardId).sort());
});
test("every reason of validateDeck appears in the cases",()=>{
 const source=model.validateDeck.toString();
 assert.equal((source.match(/errors\.push\(/g)||[]).length,CHECK_REASONS.length,"new rule in deck-model.js: add it here and to the cases");
 assert.equal((source.match(/warnings\.push\(/g)||[]).length,1);
 const errors=fixture.checks.flatMap(c=>c.errors);
 for(const reason of CHECK_REASONS){
  if(!reason||reason[1])continue;
  assert.ok(errors.some(e=>reason[0].test(e)),"no case for "+reason[0]);
 }
 for(const c of fixture.checks)assert.deepEqual(c.warnings,[WARNING],c.name);
});
test("every reason of canAddCard appears in the cases",()=>{
 const source=model.canAddCard.toString();
 const literals=[...source.matchAll(/return "([^"]+)"/g)].map(m=>m[1]);
 assert.deepEqual(literals,ADD_REASONS,"new rule in deck-model.js: add it here and to the cases");
 const reasons=new Set(fixture.adds.map(a=>a.reason));
 for(const reason of [...ADD_REASONS,""])assert.ok(reasons.has(reason),"no case for «"+reason+"»");
});
test("all five decks of the data pass the deck check",()=>{
 for(const deck of cardData.decks){
  const c=fixture.checks.find(x=>x.name===deck.deckId);
  assert.ok(c,deck.deckId);
  assert.equal(c.ok,true,deck.deckId);
  assert.equal(c.total,30,deck.deckId);
  assert.deepEqual(c.errors,[],deck.deckId);
 }
});
