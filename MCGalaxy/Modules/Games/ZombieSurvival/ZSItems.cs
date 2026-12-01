/*
    Copyright 2015-2024 MCGalaxy
    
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
using MCGalaxy.Eco;

namespace MCGalaxy.Modules.Games.ZS 
{    
    sealed class BlocksItem : SimpleItem 
    {    
        public BlocksItem() {
            Aliases = new string[] { "blocks", "bl", "b" };
            Enabled = true;
            Price   = 1;
        }
        
        public override string Name { get { return "10Blocks"; } }

        public override void OnPurchase(Player p, string args) {
            int count = 1;
            const string group = "Number of groups of 10 blocks";
            if (args.Length > 0 && !CommandParser.GetInt(p, args, group, ref count, 0, 10)) return;
            
            if (!CheckPrice(p, count * Price, string.Format(Locale.Get("zs.item.blocks_desc", p), count * 10))) return;
            
            ZSData data = ZSGame.Get(p);
            data.BlocksLeft += 10 * count;
            Economy.MakePurchase(p, Price * count, "%310Blocks: " + (10 * count));
        }
        
        protected internal override void OnStoreCommand(Player p) {
            p.Message(Locale.Get("zs.item.blocks_help1", p));
            p.Message(Locale.Get("zs.item.blocks_help2", p), Price, Server.Config.Currency);
            p.Message(Locale.Get("zs.item.blocks_help3", p));
        }
    }
    
    sealed class QueueLevelItem : SimpleItem 
    {    
        public QueueLevelItem() {
            Aliases = new string[] { "queuelevel", "queuelvl", "queue" };
            Enabled = true;
            Price   = 150;
        }
        
        public override string Name { get { return "QueueLevel"; } }
        
        public override void OnPurchase(Player p, string args) {
            if (ZSGame.Instance.Picker.QueuedMap != null) {
                p.Message(Locale.Get("zs.item.level_already_queued", p)); return;
            }
            
            if (args.Length == 0) { OnStoreCommand(p); return; }
            if (!CheckPrice(p)) return;
            
            if (!ZSGame.Instance.SetQueuedLevel(p, args)) return;
            Economy.MakePurchase(p, Price, "%3QueueLevel: " + args);
        }
        
        protected internal override void OnStoreCommand(Player p) {
            p.Message(Locale.Get("zs.item.queuelevel_help1", p), Name);
            OutputItemInfo(p);
            p.Message(Locale.Get("zs.item.queuelevel_help2", p));
        }
    }
    
    sealed class InfectMessageItem : SimpleItem 
    {    
        public InfectMessageItem() {
            Aliases = new string[] { "infectmessage", "infectmsg" };
            Enabled = true;
            Price   = 150;
        }
        
        public override string Name { get { return "InfectMessage"; } }
        
        public override void OnPurchase(Player p, string msg) {
            if (msg.Length == 0) { OnStoreCommand(p); return; }
            
            if (!msg.Contains(ZSConfig.InfectZombiePlaceholder) && !msg.Contains(ZSConfig.InfectHumanPlaceholder)) {
                p.Message(Locale.Get("zs.item.infectmsg_need_placeholder", p),
                               ZSConfig.InfectZombiePlaceholder, ZSConfig.InfectHumanPlaceholder);
                return;
            }
            
            if (!CheckPrice(p)) return;
            ZSData data = ZSGame.Get(p);
            if (data.InfectMessages == null) data.InfectMessages = new List<string>();
            data.InfectMessages.Add(msg);
            
            ZSConfig.AppendPlayerInfectMessage(p.name, msg);
            p.Message(Locale.Get("zs.item.infectmsg_added", p) + msg);
            Economy.MakePurchase(p, Price, "%3InfectMessage: " + msg);
        }

        protected internal override void OnStoreCommand(Player p) {
            base.OnStoreCommand(p);
            p.Message(Locale.Get("zs.item.infectmsg_help", p),
                ZSConfig.InfectZombiePlaceholder, ZSConfig.InfectHumanPlaceholder);
        }
    }
    
    sealed class InvisibilityItem : SimpleItem 
    {    
        public InvisibilityItem() {
            // old aliases for when invisibility and zombie invisibility were seperate
            Aliases = new string[] { "invisibility", "invisible", "invis", "zinvisibility", "zinvisible", "zinvis" };
            Enabled = true;
            Price   = 3;
        }
        
        public override string Name { get { return "Invisibility"; } }

        public override void OnPurchase(Player p, string args) {
            if (!CheckPrice(p, Price, Locale.Get("zs.item.invis_desc", p))) return;
            if (!ZSGame.Instance.RoundInProgress) {
                p.Message(Locale.Get("zs.item.invis_no_round", p)); return;
            }
            
            ZSData data  = ZSGame.Get(p);
            if (data.Invisible) { p.Message(Locale.Get("zs.item.already_invisible", p)); return; }
            ZSConfig cfg = ZSGame.Instance.Config;
            
            int maxPotions = p.infected ? cfg.ZombieInvisibilityPotions : cfg.InvisibilityPotions;
            if (data.InvisibilityPotions >= maxPotions) {
                p.Message(Locale.Get("zs.item.invis_max", p)); return;
            }
            
            DateTime end = ZSGame.Instance.RoundEnd;
            if (DateTime.UtcNow.AddSeconds(60) > end) {
                p.Message(Locale.Get("zs.item.invis_last_minute", p)); return;
            }
            
            int duration = p.infected ? cfg.ZombieInvisibilityDuration : cfg.InvisibilityDuration;
            data.InvisibilityPotions++;
            int left = maxPotions - data.InvisibilityPotions;
            
            p.Message(Locale.Get("zs.item.invis_bought", p), duration, left);
            ZSGame.Instance.GoInvisible(p, duration);
            Economy.MakePurchase(p, Price, "%3Invisibility: " + duration);
        }
        
        protected internal override void OnStoreCommand(Player p) {
            ZSConfig cfg = ZSGame.Instance.Config;
            p.Message(Locale.Get("zs.item.buy_help", p), Name);
            OutputItemInfo(p);
            
            p.Message(Locale.Get("zs.item.invis_help1", p), cfg.InvisibilityDuration);
            p.Message(Locale.Get("zs.item.invis_help2", p));
            p.Message(Locale.Get("zs.item.invis_help3", p), cfg.ZombieInvisibilityDuration);
            p.Message(Locale.Get("zs.item.invis_help4", p));
        }
    }
    
    sealed class ReviveItem : SimpleItem 
    {   
        public ReviveItem() {
            Aliases = new string[] { "revive", "rev" };
            Enabled = true;
            Price   = 7;
        }
        
        public override string Name { get { return "Revive"; } }
        
        public override void OnPurchase(Player p, string args) {
            if (!CheckPrice(p, Price, Locale.Get("zs.item.revive_desc", p))) return;
            if (!ZSGame.Instance.RoundInProgress) {
                p.Message(Locale.Get("zs.item.revive_no_round", p)); return;
            }
            
            ZSData data = ZSGame.Get(p);
            if (!p.infected) {
                p.Message(Locale.Get("zs.item.already_human", p)); return;
            }
            ZSConfig cfg = ZSGame.Instance.Config;
            
            DateTime end = ZSGame.Instance.RoundEnd;
            if (DateTime.UtcNow.AddSeconds(cfg.ReviveNoTime) > end) {
                p.Message(cfg.ReviveNoTimeMessage); return;
            }
            int count = ZSGame.Instance.Infected.Count;
            if (count < cfg.ReviveFewZombies) {
                p.Message(cfg.ReviveFewZombiesMessage); return;
            }
            if (data.RevivesUsed >= cfg.ReviveTimes) {
                p.Message(Locale.Get("zs.item.revive_max", p)); return;
            }
            if (data.TimeInfected.AddSeconds(cfg.ReviveTooSlow) < DateTime.UtcNow) {
                p.Message(Locale.Get("zs.item.revive_too_slow", p),
                          cfg.ReviveTooSlow); return;
            }
            
            ZSGame.Instance.AttemptRevive(p);
            data.RevivesUsed++;
            Economy.MakePurchase(p, Price, "%3Revive:");
        }
        
        protected internal override void OnStoreCommand(Player p) {
            ZSConfig cfg = ZSGame.Instance.Config;
            p.Message(Locale.Get("zs.item.buy_help", p), Name);
            OutputItemInfo(p);
            
            p.Message(Locale.Get("zs.item.revive_help1", p));
            p.Message(Locale.Get("zs.item.revive_help2", p), cfg.ReviveNoTime);
            p.Message(Locale.Get("zs.item.revive_help3", p), cfg.ReviveTooSlow);
            p.Message(Locale.Get("zs.item.revive_help4", p), cfg.ReviveTimes);
        }
    }
}
