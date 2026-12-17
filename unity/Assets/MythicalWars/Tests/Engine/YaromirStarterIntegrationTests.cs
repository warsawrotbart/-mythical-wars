using System.Linq;
using MythicalWars.Engine.Battle;
using MythicalWars.Engine.Cards;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MythicalWars.Engine.Tests
{
    public sealed class YaromirStarterIntegrationTests
    {
        [Test]
        public void StarterDeckRunsItsEffects()
        {
            var data = CardData.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/MythicalWars/Data/card-data.json").text);
            var deck=data.Decks.Single(d=>d.DeckId=="D_YAROMIR_START");
            var militia=data.Decks.Single(d=>d.DeckId=="D_START_MILITIA");
            var oldTest=data.Decks.Single(d=>d.DeckId=="D_YAROMIR_TEST");
            void Check(bool ok,string name) => Assert.That(ok, Is.True, name);
            (BattleEngine, PlayerState, PlayerState) New(int hour=10, string profile=BattleEngine.YaromirStarterProfile){
             var eng=BattleEngine.Create(data,deck,militia,new BattleOptions{FirstPlayer=0,Seed=31,Hour=hour,TimeMode=TimeMode.Floor,HeroProfiles=new[]{profile,BattleEngine.PakaciharoshakProfile}});
             eng.ConfirmMulligan();
             var p=eng.State.Players[0];p.Mana=99;p.HandList.Clear();
             return (eng,p,eng.State.Players[1]);
            }
            int index=0;
            bool Play(BattleEngine e,PlayerState p,string id,Target target=null){
             var card=new HandCard("test"+(++index),id);p.HandList.Add(card);p.Mana=99;
             var result=e.PlayCard(0,card.Uid,target);
             if(!result.Ok)p.HandList.Remove(card);
             return result.Ok;
            }
            Minion Dummy(PlayerState player,string uid,int hp=8,int max=8){
             var m=new Minion{Uid=uid,CardId="NEU-002",Name=uid,Health=hp,MaxHealth=max,Attack=1};
             player.BoardList.Add(m);return m;
            }
            Check(deck.Cards.Sum(d=>d.Count)==30 && deck.Cards.Count==17 && oldTest.Cards.All(d=>d.CardId!="KNZ-045") && DeckRules.Check(deck.ClassId,deck.Cards,data).Ok,"starter composition and unchanged test deck");
            Check(data.Tokens.Any(t=>t.CardId=="TKN-021") && data.Tokens.Any(t=>t.CardId=="TKN-022") && deck.Cards.All(c=>!c.CardId.StartsWith("TKN-")),"tokens outside deck");
            Check(deck.Cards.All(c=>BattleEngine.Support(data.CardsById[c.CardId])==AbilitySupport.Complete),"all 17 cards dispatch their mechanics");
            {
             var (e,p,q)=New(); Check(e.HeroPower(0).Cost==2,"starter day costs 2");
             var (n,_,__)=New(22); Check(n.HeroPower(0).Cost==2,"starter night costs 2");
             var (t,___,____)=New(10,BattleEngine.YaromirProfile); Check(t.HeroPower(0).Cost==1,"original test profile remains unchanged");
             Check(Play(e,p,"KNZ-045")&&p.Weapon.Attack==2&&p.Weapon.Durability==3,"father sword equips 2/3");
             Check(Play(e,p,"KNZ-052")&&p.Weapon.Attack==3,"sharpen attack");
             Check(Play(e,p,"KNZ-053")&&p.Weapon.Durability==4,"reinforce durability");
             Check(Play(e,p,"KNZ-054")&&p.Weapon.Attack==5&&p.Weapon.Durability==5,"weapon mastery");
             p.Weapon.Durability=1;
             Check(Play(e,p,"KNZ-046")&&p.Weapon.Attack==5&&p.Weapon.Durability==3,"repair ordinary weapon preserves attack");
             p.Weapon.Durability=1;
             Check(e.Attack(0,null,Target.Hero(1)).Ok&&p.Weapon==null&&p.Hand.Any(c=>c.CardId=="TKN-021"),"weapon wear creates broken sword once");
             p.HandList.Clear();
             Check(Play(e,p,"TKN-021")&&p.Weapon.Attack==0&&p.Weapon.Durability==1,"equip broken sword");
             Check(!Play(e,p,"KNZ-052")&&!Play(e,p,"KNZ-053")&&!Play(e,p,"KNZ-054")&&!Play(e,p,"KNZ-057"),"no buffs or sweep with broken sword");
             Check(Play(e,p,"KNZ-046")&&p.Weapon.CardId=="KNZ-045"&&p.Weapon.Attack==2&&p.Weapon.Durability==3,"broken sword restores printed stats");
             Check(Play(e,p,"KNZ-045")&&p.Hand.Count(c=>c.CardId=="TKN-021")==1,"replacement triggers broken sword exactly once");
            }
            {
             var (e,p,q)=New();Check(!Play(e,p,"KNZ-046"),"repair requires weapon");
             Check(Play(e,p,"KNZ-047")&&p.Armor==4,"shield grants 4 armor");
             var enemy=Dummy(q,"enemy");var ally=Dummy(p,"ally");
             Check(!Play(e,p,"KNZ-048",Target.Hero(1))&&Play(e,p,"KNZ-048",Target.Minion(1,enemy.Uid))&&enemy.Health==4&&p.Armor==4,"shield strike minion only, armor retained");
             Check(!Play(e,p,"KNZ-055",Target.Hero(0))&&!Play(e,p,"KNZ-055",Target.Minion(0,ally.Uid))&&Play(e,p,"KNZ-055",Target.Hero(1))&&q.Health==27,"knife hits enemy hero, not allies");
             Check(!Play(e,p,"KNZ-056",Target.Hero(1))&&Play(e,p,"KNZ-056",Target.Minion(0,ally.Uid))&&ally.Health==4,"power strike: minion allowed");
             Check(!Play(e,p,"KNZ-058",Target.Minion(0,ally.Uid))&&Play(e,p,"KNZ-058",Target.Minion(1,enemy.Uid))&&!q.Board.Contains(enemy),"finish wounded enemy only");
             var fresh=Dummy(q,"fresh");Check(!Play(e,p,"KNZ-058",Target.Minion(1,fresh.Uid)),"unwounded target rejected");
             Check(Play(e,p,"KNZ-045")&&Play(e,p,"KNZ-057")&&p.Weapon.Durability==3&&!p.HeroAttacked&&ally.Health==2&&fresh.Health==6,"sweep hits both sides without spending attack or durability");
            }
            {
             var (e,p,q)=New();
             p.DeckList.Clear();p.DeckList.AddRange(new[]{"KNZ-045","KNZ-047","KNZ-048","KNZ-061"});
             Check(Play(e,p,"KNZ-050")&&p.Hand.Single().CardId=="KNZ-045","tutor only weapon");
             Check(Play(e,p,"KNZ-051")&&p.Hand.Count==2&&p.Armor==2&&p.Hand.Any(c=>c.CardId!="KNZ-045"),"tutor spell and armor");
             Check(Play(e,p,"KNZ-049")&&p.Hand.Count==4&&p.DeckList.Count==0,"pouch draws two");
             Check(Play(e,p,"KNZ-059")&&p.Board.Single().CardId=="TKN-022"&&p.Board.Single().Taunt&&p.Board.Single().Attack==4&&p.Board.Single().Health==8&&e.IncomingMultiplier(p.Board.Single())==1,"horn summons neutral-time 4/8 with taunt");
            }
            var outcomes = new System.Collections.Generic.HashSet<string>();
            for (uint seed = 1; seed <= 128 && outcomes.Count < 7; seed++)
            {
                var (e,p,q) = New();
                e.State.RandomState = seed * 7919;
                var original = p.Deck.ToArray();
                for (int i = 1; i < BattleEngine.MaxHand; i++)
                    p.HandList.Add(new HandCard("fill"+i,"KNZ-061"));
                Check(Play(e,p,"KNZ-060") && p.Hand.Count == BattleEngine.MaxHand, "full hand replaces counsel");
                var first = p.Hand.Last();
                outcomes.Add(first.CardId);
                Check(p.Deck.Count == original.Length + 6 && p.Deck.Where(x => !x.StartsWith("TKN-")).OrderBy(x => x)
                    .SequenceEqual(original.OrderBy(x => x)), "preserve deck");
                p.HandList.RemoveAt(0);
                if (first.CardId == "TKN-028") Check(Play(e,p,"KNZ-045"), "prepare sword");
                p.Mana = 0;
                Check(e.PlayCard(0,first.Uid).Ok && p.Mana == 0, "play free lesson at zero mana");
                Check(p.Health <= BattleEngine.MaxHeroHealth, "healing cap");
            }
            Check(outcomes.Count == 7, "each lesson can be free");
            foreach (var hp in new[] { 10, 11 })
            {
                var (e,p,q) = New();
                p.Health = hp;
                p.DeckList.Clear();
                Check(Play(e,p,"KNZ-060") && p.TemporaryHeroAttack == 0, "counsel at any health");
                var free = p.Hand.Single();
                Check(e.CurrentCost(0, free) == 0 && p.Deck.Count == 6, "one free and six shuffled");
                Check(p.Deck.Append(free.CardId).OrderBy(id => id).SequenceEqual(
                    Enumerable.Range(25,7).Select(n => "TKN-0" + n)), "seven unique lessons");
                Check(p.Deck.All(id => e.CurrentCost(0,new HandCard("price",id)) == 1), "deck lessons cost one");
                Check(Play(e,p,"TKN-026") && p.Armor == 6, "armor");
                Check(Play(e,p,"TKN-027") && p.Health == hp + 6, "healing");
                Check(Play(e,p,"TKN-029") && p.Hand.Count == 3, "draw two");
                Check(!Play(e,p,"TKN-028"), "requires weapon");
                Check(Play(e,p,"KNZ-045"), "equip");
                int attack = p.Weapon.Attack, durability = p.Weapon.Durability;
                Check(Play(e,p,"TKN-028") && p.Weapon.Attack == attack+2 && p.Weapon.Durability == durability+1, "weapon lesson");
                Check(Play(e,p,"TKN-025") && Play(e,p,"TKN-031") && Play(e,p,"TKN-030"), "hero lessons");
                Check(e.HeroAttackValue(0) == attack+7 && p.HeroImmune, "bonuses combine");
                var restored = BattleEngine.ReadState(data, e.WriteState());
                var saved = restored.State.Players[0];
                Check(saved.HeroImmune && restored.HeroAttackValue(0) == attack+7 &&
                    restored.CurrentCost(0,saved.Hand.First()) == 0 && saved.Deck.SequenceEqual(p.Deck), "save lessons");
                var foe = Dummy(q,"counter");
                Check(e.Attack(0,null,Target.Minion(1,foe.Uid)).Ok && p.Armor == 6 && p.Health == hp+6, "immune to counter");
                Check(e.EndTurn(0).Ok && !p.HeroImmune && e.HeroAttackValue(0) == attack+3, "only permanent bonus remains");
            }
            {
             var (e,p,q)=New(22);p.Health=28;
             Check(Play(e,p,"KNZ-061")&&p.Health==30,"flask heal capped at maximum");
             Check(Play(e,p,"KNZ-059")&&e.IncomingMultiplier(p.Board.Single())==1&&e.EffectiveAttack(p.Board.Single())==4,"guardian neutral at night");
             Play(e,p,"KNZ-045");p.Weapon.Durability=1;
             p.HandList.Clear();for(int i=0;i<BattleEngine.MaxHand;i++)p.HandList.Add(new HandCard("overflow"+i,"KNZ-061"));
             Check(e.Attack(0,null,Target.Hero(1)).Ok&&p.Hand.Count==BattleEngine.MaxHand&&p.Discarded.Any(c=>c.CardId=="TKN-021"),"full hand discards broken sword");
            }
        }
    }
}
