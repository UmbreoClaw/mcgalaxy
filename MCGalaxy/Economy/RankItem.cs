/*
    Copyright 2011 MCForge
        
    Dual-licensed under the Educational Community License, Version 2.0 and
    the GNU General Public License, Version 3 (the "Licenses"); you may
    not use this file except in compliance with the Licenses. You may
    obtain a copy of the Licenses at
    
    https://opensource.org/license/ecl-2-0/
    https://www.gnu.org/licenses/gpl-3.0.html
    
    Unless required by applicable law or agreed to in writing,
    software distributed under the Licenses are distributed on an "AS IS"
    BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express
    or implied. See the Licenses for the specific language governing
    permissions and limitations under the Licenses.
 */
using System;
using System.Collections.Generic;
using MCGalaxy.Commands;

namespace MCGalaxy.Eco 
{   
    public sealed class RankItem : Item 
    {    
        public RankItem() {
            Aliases = new string[] { "rank", "ranks", "rankup" };
        }
        
        public override string Name { get { return "Rank"; } }
        
        public override string ShopName { get { return "Rankup"; } }
        
        public List<RankEntry> Ranks = new List<RankEntry>();        
        public class RankEntry 
        {
            public LevelPermission Perm;
            public int Price = 1000;
        }
        
        public override void Parse(string prop, string value) {
            if (!prop.CaselessEq("price")) return;
            string[] args = value.Split(':');
            
            LevelPermission perm = Group.ParsePermOrName(args[0], LevelPermission.Null);
            if (perm == LevelPermission.Null) return;
            
            RankEntry rank = GetOrAdd(perm);
            rank.Price     = NumberUtils.ParseInt32(args[1]);
        }
        
        public override void Serialise(List<string> cfg) {
            foreach (RankEntry rank in Ranks) 
            {
                cfg.Add("price:" + (int)rank.Perm + ":" + rank.Price);
            }
        }
        
        public RankEntry GetOrAdd(LevelPermission perm) {
            RankEntry rank = Find(perm);
            if (rank != null) return rank;
            
            rank = new RankItem.RankEntry(); rank.Perm = perm;
            Ranks.Add(rank);
            Ranks.Sort((a, b) => a.Perm.CompareTo(b.Perm));
            return rank;
        }
        
        public RankEntry Find(LevelPermission perm) {
            foreach (RankEntry rank in Ranks) {
                if (rank.Perm == perm) return rank;
            }
            return null;
        }        
        public bool Remove(LevelPermission perm) { return Ranks.Remove(Find(perm)); }

        RankEntry NextRank(Player p) {
            if (p.IsSuper) return null;
            foreach (RankEntry rank in Ranks) {
                if (rank.Perm > p.Rank) return rank;
            }
            return null;
        }
        
        public override void OnPurchase(Player p, string args) {
            if (args.Length > 0) {
                p.Message(Locale.Get("economy.rankitem.no_name", p)); return;
            }
            
            RankEntry nextRank = NextRank(p);
            if (nextRank == null) {
                p.Message(Locale.Get("economy.rankitem.max", p)); return;
            }
            if (!CheckPrice(p, nextRank.Price, Locale.Get("economy.rankitem.next_rank", p))) return;
            
            Group rank = Group.Find(nextRank.Perm); // TODO: What if null reference happens here
            Command.Find("SetRank").Use(Player.Console, p.name + " " + rank.Name);
            p.Message(Locale.Get("economy.rankitem.bought", p), rank.ColoredName);
            Economy.MakePurchase(p, nextRank.Price, "&3Rank: " + rank.ColoredName);
        }
        
        protected internal override void OnSetup(Player p, string[] args) {
            if (args[1].CaselessEq("price")) {
                Group grp = Matcher.FindRanks(p, args[2]);
                if (grp == null) return;
                if (p.Rank < grp.Permission) { p.Message(Locale.Get("economy.rankitem.price_higher", p)); return; }
                
                int cost = 0;
                if (!CommandParser.GetInt(p, args[3], "Price", ref cost, 0)) return;
                p.Message(Locale.Get("economy.rankitem.price_set", p), grp.ColoredName, cost, Server.Config.Currency);
                GetOrAdd(grp.Permission).Price = cost;
            } else if (Command.IsDeleteAction(args[1])) {
                Group grp = Matcher.FindRanks(p, args[2]);
                if (grp == null) return;
                if (p.Rank < grp.Permission) { p.Message(Locale.Get("economy.rankitem.remove_higher", p)); return; }
                
                if (Remove(grp.Permission)) {
                    p.Message(Locale.Get("economy.rankitem.removed", p), grp.ColoredName);
                } else {
                    p.Message(Locale.Get("economy.rankitem.not_buyable", p));
                }
            } else {
                OnSetupHelp(p);
            }
        }
        
        protected internal override void OnSetupHelp(Player p) {
            base.OnSetupHelp(p);
            p.Message(Locale.Get("economy.rankitem.help1", p));
            p.Message(Locale.Get("economy.rankitem.help2", p), Server.Config.Currency);
            p.Message(Locale.Get("economy.rankitem.help3", p));
            p.Message(Locale.Get("economy.rankitem.help4", p));
        }

        protected internal override void OnStoreOverview(Player p) {
            RankEntry next = NextRank(p);
            if (next == null) {
                p.Message(Locale.Get("economy.rankitem.no_further", p));
            } else {
                p.Message(Locale.Get("economy.rankitem.rankup_to", p),
                               Group.GetColoredName(next.Perm), next.Price, Server.Config.Currency);
            }
        }
        
        protected internal override void OnStoreCommand(Player p) {
            p.Message(Locale.Get("economy.rankitem.buy_usage", p));
            if (Ranks.Count == 0) {
                p.Message(Locale.Get("economy.rankitem.none_setup", p)); return;
            }
            
            LevelPermission maxRank = Ranks[Ranks.Count - 1].Perm;
            p.Message(Locale.Get("economy.rankitem.highest", p), Group.GetColoredName(maxRank));
            p.Message(Locale.Get("economy.rankitem.one_at_time", p));
            
            foreach (RankEntry rank in Ranks) {
                p.Message("&6{0} &S- &a{1} &S{2}",
                               Group.GetColoredName(rank.Perm), rank.Price, Server.Config.Currency);
            }
        }
    }
}
