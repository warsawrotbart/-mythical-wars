// Use a browser profile without your own arts and card edits: the renderer prefers them to the approved ones.
// Console snippet for mw-local: sends every card face and board portrait to tools/export_unity_battle_art.py --serve.
(async()=>{
 const cards=[...MW_CANONICAL_CARDS,...Object.values(MW_GAME_ENGINE.TOKEN_DATA)],own=[];
 for(const card of cards)if((await MW_V05_ART_STORE.read(card.cardId).catch(()=>null))?.blob)own.push(card.cardId);
 if(own.length)throw Error('The browser has its own arts, use a clean profile: '+own.join(', '));
 // request() hides a failed drawing behind a placeholder, so the failure counter is checked.
 const draw=async(card,view,options={})=>{
  const before=MW_V05_BATTLE_CARD.stats().failed,face=await MW_V05_BATTLE_CARD.request(card,view,options);
  if(MW_V05_BATTLE_CARD.stats().failed!==before){MW_V05_BATTLE_CARD.clear();throw Error(card.cardId+' '+view+': not drawn');}
  return face;
 };
 const send=async(name,url)=>{
  const [head,data]=url.split(','),text=atob(data),bytes=new Uint8Array(text.length);
  for(let i=0;i<text.length;i++)bytes[i]=text.charCodeAt(i);
  const answer=await fetch('http://127.0.0.1:8765/'+name,{method:'POST',body:new Blob([bytes],{type:head.slice(5).split(';')[0]})});
  if(!answer.ok)throw Error(name+': '+answer.status);
 };
 const coin={cardId:'SYS-001',name:'МАНЕТКА',cardType:'spell',classId:'Нейтральная',rarityId:'common',costType:'mana',costValue:0,
  attack:null,health:null,durability:null,timeAffinityId:'',creatureTypeId:'',subtype:'',
  ability:'Атрымайце 1 часовы запоўнены крышталь маны да канца ходу. Пастаянны максімум не змяняецца.',
  keywords:'',schoolId:'Парадак',spellForm:'',maxCopies:0};
 for(const card of [...cards,coin])
  for(let attempt=0;;attempt++)try{
   await send('full/'+card.cardId+'.png',await draw(card,'full'));
   await send('textless/'+card.cardId+'.png',await draw(card,'full',{textless:true}));
   if(card.cardType==='creature')await send('board/'+card.cardId+'.png',await draw(card,'boardPortrait'));
   break;
  }catch(error){if(attempt===2)throw error;}
 console.log('done');
})();
