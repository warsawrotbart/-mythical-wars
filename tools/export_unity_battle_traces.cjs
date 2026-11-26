// Writes tests/fixtures/unity_battle_traces.json: battles of the web engine that the C# engine must repeat step by step.
// A step is [type, owner, args, ok, reason, hash]; hash is FNV-1a of describe(state) after the step.
const fs=require('node:fs'),path=require('node:path');
const root=path.resolve(__dirname,'..');
const OUTPUT=path.join(root,'tests/fixtures/unity_battle_traces.json');
const E=require('../battle-engine.js');
const CARD_DATA=JSON.parse(require('./export_unity_card_data.cjs').buildCardData());
const catalog=new Map(CARD_DATA.cards.map(c=>[c.cardId,c]));
const MAX_STEPS=140;

// Full state as text. Unknown fields are an error: a new engine field must not slip past the comparison.
const known=(o,fields,where)=>{for(const k of Object.keys(o))if(!fields.includes(k))throw Error('Unknown field '+where+'.'+k);};
const text=v=>v===null||v===undefined?'-':v===true?'1':v===false?'0':String(v);
const row=(...values)=>values.map(text).join(';');
const num=v=>v===undefined||v===null?0:v;
const STATE='serial,graveSerial,eventSerial,players,cards,turn,firstPlayer,contentVersion,time,timeMode,phase,winner,logs,events,turns,rng,randomState,rituals,scheduled,effectDepth,discoveryOffers,debugged,debugMode'.split(',');
const PLAYER='classId,deckName,health,heroName,armor,deck,hand,board,discarded,graveyard,graveyardHistory,corpseLedger,heroPowerUsed,heroProfile,necroTokens,weapon,maxMana,mana,corpses,fatigue,heroAttacked,lastDamageTurn,deathTriggerTurn,nextSpiritDiscount,spiritDiscountThisTurn,nextSpellDiscount,enemySpellTax,turnAttackReduction,nextTurnAttackReduction'.split(',');
const MINION='uid,cardId,name,attack,health,maxHealth,affinity,creatureType,subtype,taunt,charge,stealth,silenced,reborn,ready,attacked,timed,auraHealth,unsupported,token,summonedWithCorpses,summonedTurn,healTriggeredTurn,graveId,infected,noDeathrattle,damageTriggeredTurn,heroPowerToken,expiresEndTurn'.split(',');
function describe(s){
 known(s,STATE,'state');
 const lines=[row(s.serial,s.graveSerial,s.eventSerial,s.turn,s.firstPlayer,s.time,s.timeMode,s.phase,s.winner,s.turns,s.randomState)];
 for(const p of s.players){
  known(p,PLAYER,'player');
  lines.push(row(p.classId,p.deckName,p.heroName,p.heroProfile,p.health,p.armor,p.heroPowerUsed,p.heroAttacked,p.maxMana,p.mana,p.corpses,p.fatigue,
   p.lastDamageTurn,p.nextSpiritDiscount,p.spiritDiscountThisTurn,p.nextSpellDiscount,p.enemySpellTax,num(p.turnAttackReduction),num(p.nextTurnAttackReduction)));
  lines.push('deck '+p.deck.join(','));
  for(const h of p.hand){
   known(h,['uid','cardId','costAdjustment','burnTurnsLeft','burnStartedAt'],'hand');
   lines.push('hand '+row(h.uid,h.cardId,num(h.costAdjustment),h.burnTurnsLeft,h.burnTurnsLeft===undefined?null:h.burnStartedAt));
  }
  for(const m of p.board){
   known(m,MINION,'minion');
   lines.push('minion '+row(m.uid,m.cardId,m.name,m.attack,m.health,m.maxHealth,m.affinity,m.creatureType,m.subtype,m.taunt,m.charge,m.stealth,m.silenced,
    m.reborn,m.ready,m.attacked,m.auraHealth,m.unsupported,m.token,m.summonedWithCorpses,m.summonedTurn,m.healTriggeredTurn,!!m.infected,
    !!m.noDeathrattle,m.damageTriggeredTurn,m.heroPowerToken,m.expiresEndTurn,E.effectiveAttack(s,m)));
   for(const t of m.timed){
    known(t,['kind','amount','untilOwner','remaining','source'],'timed');
    lines.push('timed '+row(t.kind,t.amount,t.untilOwner,t.remaining,t.source));
   }
  }
  if(p.weapon){
   known(p.weapon,['cardId','name','attack','durability','lastTriggerTurn'],'weapon');
   lines.push('weapon '+row(p.weapon.cardId,p.weapon.name,p.weapon.attack,p.weapon.durability,p.weapon.lastTriggerTurn));
  }
  for(const d of p.discarded)known(d,['cardId','reason','source'],'discarded');
  for(const g of p.graveyard)known(g,['uid','cardId','name','token','turn','hour','attack','health','owner','deathId'],'grave');
  for(const h of p.graveyardHistory)known(h,['eventId','action','deathId','cardId','uid','name','token','turn','hour','attack','health','owner','source'],'history');
  for(const c of p.corpseLedger)known(c,['eventId','turn','hour','amount','balance','source'],'corpses');
  for(const d of p.discarded)lines.push('discarded '+row(d.cardId,d.reason,d.source));
  for(const g of p.graveyard)lines.push('grave '+row(g.uid,g.cardId,g.name,g.token,g.turn,g.hour,g.attack,g.health,g.deathId));
  for(const h of p.graveyardHistory)lines.push('history '+row(h.eventId,h.action==='removed',h.deathId,h.cardId,h.uid,h.name,h.turn,h.hour,h.action==='removed'?h.source:null));
  for(const c of p.corpseLedger)lines.push('corpses '+row(c.eventId,c.turn,c.hour,c.amount,c.balance,c.source));
 }
 for(const r of s.rituals){known(r,['cardId','owner','progress'],'ritual');lines.push('ritual '+row(r.cardId,r.owner,r.progress));}
 for(const t of s.scheduled){
  known(t,['kind','cardId','ritual','owner','targetUid','amount','remainingStarts'],'scheduled');
  lines.push('scheduled '+row(t.kind,t.cardId,!!t.ritual,t.owner,t.targetUid,num(t.amount),t.remainingStarts));
 }
 for(const key of Object.keys(s.discoveryOffers).sort())lines.push('offer '+key+' '+s.discoveryOffers[key].join(','));
 for(const l of s.logs)lines.push('log '+l);
 for(const e of s.events)known(e,['id','turn','hour','actor','kind','message','cardId','amount'],'event');
 for(const e of s.events.slice(-10))lines.push('event '+row(e.id,e.turn,e.hour,e.actor,e.kind,e.message,e.cardId,e.amount));
 return lines.join('\n');
}
function checksum(source){
 let hash=2166136261;
 for(let i=0;i<source.length;i++){hash^=source.charCodeAt(i);hash=Math.imul(hash,16777619);}
 return (hash>>>0).toString(16).padStart(8,'0');
}

// Deterministic choices of the test player; independent of the randomness of the battle.
function generator(seed){
 let x=seed>>>0||1;
 const next=()=>{x^=x<<13;x^=x>>>17;x^=x<<5;x>>>=0;return x/4294967296;};
 return {next,int:n=>Math.floor(next()*n),pick:list=>list[Math.floor(next()*list.length)]};
}
const CLASSES=['Воин','Чернокнижник','Некромант'];
function randomDeck(r,name){
 const pool=CARD_DATA.cards.filter(c=>c.maxCopies>0).map(c=>c.cardId),counts={};
 for(let i=0;i<30;i++){const id=pool.splice(r.int(pool.length),1)[0];counts[id]=1;}
 return {deckId:name,name,classId:r.pick(CLASSES),counts};
}
function targetsOf(s,o,cardId){
 const all=[{kind:'hero',owner:0},{kind:'hero',owner:1}];
 s.players.forEach((p,owner)=>p.board.forEach(m=>all.push({kind:'minion',owner,uid:m.uid})));
 return all.filter(t=>E.targetValid(s,o,cardId,t));
}
function randomChoices(r,spec){
 const choices={};
 for(const step of spec.steps){
  const ids=[],names=new Set(),options=[...step.options];
  const count=step.min+r.int(step.max-step.min+1);
  while(ids.length<count&&options.length){
   const option=options.splice(r.int(options.length),1)[0];
   if(step.distinctCardIds&&names.has(option.cardId))continue;
   names.add(option.cardId);ids.push(option.id);
  }
  choices[step.key]=ids;
 }
 if(choices.fireTarget&&!(choices.zav||[]).includes('zav:ZAV-005'))choices.fireTarget=[];
 return choices;
}
function anyTargets(s){
 const all=[null,{kind:'hero',owner:0},{kind:'hero',owner:1},{kind:'minion',owner:0,uid:'u0'}];
 s.players.forEach((p,owner)=>p.board.forEach(m=>all.push({kind:'minion',owner,uid:m.uid})));
 return all;
}
function breakChoices(r,choices){
 const key=r.pick(Object.keys(choices)),ids=choices[key];
 const breaks=[()=>{choices[key]=[];},()=>{if(ids.length)ids.push(ids[0]);},()=>{ids[0]='grave:u0';},()=>{if(ids.length>1)ids[1]=ids[0];},()=>{delete choices[key];},
  ()=>{if('fireTarget' in choices)choices.fireTarget=choices.fireTarget.length?[]:['target:u0'];}];
 r.pick(breaks)();
}
function playBattle(r,deckA,deckB,options,botOnly){
 const s=E.makeGame(deckA,deckB,catalog,options),steps=[];
 const battle={decks:[deckA,deckB].map(d=>CARD_DATA.decks.some(x=>x.deckId===d.deckId)?d.deckId:
  {deckId:d.deckId,name:d.name,classId:d.classId,counts:d.counts}),options,start:checksum(describe(s)),steps};
 // Some answers are refusals: wrong targets, broken choices, actions out of turn.
 let failed=null;
 const step=(type,owner,args,run)=>{
  let result;
  try{result=run();}catch(error){failed=error.message;return {ok:false};}
  steps.push([type,owner,args,result.ok?1:0,result.ok?'':result.reason||'',checksum(describe(s))]);
  return result;
 };
 const hand=s.players[0].hand.filter(h=>h.cardId!=='__coin__').map(h=>h.uid),selected=botOnly?[]:hand.filter(()=>r.next()<.4);
 step('mulligan',0,[selected],()=>E.confirmMulligan(s,selected));
 while(s.phase==='battle'&&steps.length<MAX_STEPS&&!failed){
  const o=s.turn,p=s.players[o],roll=r.next();
  if(!botOnly&&r.next()<.02){
   const uid=s.players[1-o].hand[0]?.uid||'u0';
   r.pick([()=>step('status',1-o,[uid],()=>E.actionStatus(s,1-o,uid)),()=>step('end',1-o,[],()=>E.endTurn(s,1-o)),()=>step('bot',1-o,[],()=>E.runBotTurn(s,1-o)),
    ()=>step('attack',1-o,[null,{kind:'hero',owner:o}],()=>E.attack(s,1-o,null,{kind:'hero',owner:o},true)),()=>step('mulligan',0,[[]],()=>E.confirmMulligan(s,[])),
    ()=>step('status',o,['u0'],()=>E.actionStatus(s,o,'u0')),()=>step('power',1-o,[null],()=>E.useHeroPower(s,1-o,null))])();
   continue;
  }
  if(botOnly||roll<.12){step('bot',o,[],()=>E.runBotTurn(s,o));continue;}
  if(roll<.55&&p.hand.length){
   const card=r.pick(p.hand);
   const status=step('status',o,[card.uid],()=>E.actionStatus(s,o,card.uid));
   if(failed||!status.ok)continue;
   let target=null,choices=null,position=null;
   if(card.cardId!=='__coin__'){
    const c=s.cards[card.cardId],options=E.spellTargetType(card.cardId,s,o)?targetsOf(s,o,card.cardId):[];
    if(options.length)target=r.pick(options);
    // The web engine fails after payment when such a card has no target: CHR-007 at night, CHR-015.
    if(card.cardId==='CHR-007'&&!target&&!E.isBright(s.time))continue;
    const needed=card.cardId==='CHR-015'||card.cardId==='CHR-007'&&!E.isBright(s.time);
    if(c.cardType==='creature'&&c.cardId!=='CHR-007'&&r.next()<.1)target=null;
    if(status.choice&&r.next()<.95)choices=randomChoices(r,status.choice);
    if(choices&&r.next()<.2)breakChoices(r,choices);
    if(!needed&&r.next()<.08)target=r.pick(anyTargets(s));
    if(c.cardType==='creature'&&r.next()<.5)position=r.int(p.board.length+2);
   }
   step('play',o,[card.uid,target,choices,position],()=>E.playCard(s,o,card.uid,target,choices,position));
  }else if(roll<.85){
   const attackers=[...p.board.map(m=>m.uid),null],attacker=r.pick(attackers),hero=attacker===null;
   const enemy=1-o,all=[{kind:'hero',owner:enemy},...s.players[enemy].board.map(m=>({kind:'minion',owner:enemy,uid:m.uid}))];
   const eligible=E.eligibleAttackTargets(s,o),target=r.next()<.9&&eligible.length?r.pick(eligible):r.pick(all);
   step('attack',o,[attacker,target],()=>E.attack(s,o,attacker,target,hero));
  }else if(roll<.9){
   const all=[null,{kind:'hero',owner:0},{kind:'hero',owner:1}];
   s.players.forEach((side,owner)=>side.board.forEach(m=>all.push({kind:'minion',owner,uid:m.uid})));
   const valid=all.filter(t=>E.heroPowerTargetValid(s,o,t)),target=valid.length&&r.next()<.9?r.pick(valid):r.pick(all);
   step('power',o,[target],()=>E.useHeroPower(s,o,target));
  }else step('end',o,[],()=>E.endTurn(s,o));
 }
 if(failed)battle.webError=failed;
 return battle;
}
function buildTraces(){
 const r=generator(20261125),battles=[],decks=CARD_DATA.decks,modes=['off','floor','ceil'];
 const options=i=>({seed:r.int(4294967296),firstPlayer:i%2,hour:r.int(24),timeMode:modes[i%7?1:r.int(3)],
  heroProfiles:[r.pick(['approved-three-decks','approved-three-decks','campaign','demo-unlocked']),'approved-three-decks']});
 let i=0;
 for(const a of decks)for(const b of decks)battles.push(playBattle(r,a,b,options(i++),true));
 for(const a of decks)for(const b of decks)battles.push(playBattle(r,a,b,options(i++),false));
 for(let n=0;n<40;n++)battles.push(playBattle(r,randomDeck(r,'random-a'+n),randomDeck(r,'random-b'+n),options(i++),true));
 const pick=ids=>name=>{const counts={};for(const id of ids)counts[id]=Math.max(1,Math.ceil(30/ids.length));return {deckId:name,name,classId:r.pick(CLASSES),counts};};
 // Rare rules: rituals and revival, Kasny, peasants, Excavation, cats.
 const themes=[['NCR-026','NCR-028','NCR-025','NCR-001','NCR-017','NCR-027','NCR-021','NCR-015','NCR-008','NCR-030','NCR-002','NCR-013'],
  ['CHR-029','CHR-039','CHR-040','CHR-041','CHR-044','CHR-045','CHR-001','CHR-005'],['NEU-003','NEU-010','NEU-013','NEU-014','NEU-015','NEU-016','NEU-017','NEU-018','NEU-012','NEU-009'],
  ['NEU-001','NEU-045','NEU-046','CHR-021','CHR-014','CHR-005','CHR-023','CHR-016'],['NEU-020','NEU-021','NEU-024','NEU-026','NEU-027','NEU-043','KNZ-015','KNZ-031']];
 for(const ids of themes)for(let n=0;n<14;n++)battles.push(playBattle(r,pick(ids)('theme-a'),pick(ids)('theme-b'),{...options(i++),timeMode:'floor'},n<4));
 for(let n=0;n<110;n++)battles.push(playBattle(r,randomDeck(r,'mixed-a'+n),randomDeck(r,'mixed-b'+n),options(i++),false));
 // Q010 as deckgame.js starts it (default "floor" time mode), with a recorded seed and first player.
 const q010=require('../mw-q010-training.js');
 for(const botOnly of [true,false])for(const firstPlayer of [0,1]){
  const questOptions={seed:r.int(4294967296),firstPlayer,timeMode:'floor',hour:q010.hour,
   heroNames:[undefined,q010.opponent.heroName],heroProfiles:[...q010.heroProfiles]};
  battles.push(Object.assign(playBattle(r,{...q010.player},{...q010.opponent},questOptions,botOnly),{quest:q010.id}));
 }
 return '[\n'+battles.map(b=>JSON.stringify(b)).join(',\n')+'\n]\n';
}
if(require.main===module){
 const replay=process.argv[2]==='--state'?process.argv.slice(3).map(Number):null;
 if(replay){
  // node tools/export_unity_battle_traces.cjs --state <battle> <step>: state after the step, to find a divergence.
  const b=JSON.parse(buildTraces())[replay[0]];
  const resolve=d=>typeof d==='string'?CARD_DATA.decks.find(x=>x.deckId===d):d;
  const s=E.makeGame(resolve(b.decks[0]),resolve(b.decks[1]),catalog,b.options);
  const run={mulligan:a=>E.confirmMulligan(s,a[0]),status:(a,o)=>E.actionStatus(s,o,a[0]),play:(a,o)=>E.playCard(s,o,...a),
   attack:(a,o)=>E.attack(s,o,a[0],a[1],a[0]===null),power:(a,o)=>E.useHeroPower(s,o,a[0]),end:(a,o)=>E.endTurn(s,o),bot:(a,o)=>E.runBotTurn(s,o)};
  for(const [type,owner,args]of b.steps.slice(0,replay[1]+1))run[type](args,owner);
  process.stdout.write(describe(s)+'\n');
 }else{
  const text=buildTraces();
  fs.mkdirSync(path.dirname(OUTPUT),{recursive:true});
  fs.writeFileSync(OUTPUT,text);
  console.log('Written '+path.relative(root,OUTPUT)+', '+Buffer.byteLength(text)+' bytes.');
 }
}
module.exports={buildTraces,OUTPUT};
