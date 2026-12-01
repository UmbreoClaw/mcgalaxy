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

namespace MCGalaxy.Eco 
{ 
    /// <summary> An abstract object that can be bought in the economy. (e.g. a rank, title, levels, etc) </summary>
    public abstract class Item
    {
        /// <summary> Simple name for this item. </summary>
        public abstract string Name { get; }
        
        /// <summary> The minimum permission/rank required to purchase this item. </summary>
        public LevelPermission PurchaseRank = LevelPermission.Guest;
        
        /// <summary> Simple name displayed in /shop, defaults to item name. </summary>
        public virtual string ShopName { get { return Name; } }
        
        /// <summary> Other common names for this item. </summary>
        public string[] Aliases;
        
        /// <summary> Whether this item can currently be bought in the economy. </summary>
        public bool Enabled;
        
        
        public void LoadConfig(string line) {
            string prop, value;
            line.Separate(':', out prop, out value);
            
            if (prop.CaselessEq("enabled")) {
                Enabled = value.CaselessEq("true");
            } else if (prop.CaselessEq("purchaserank")) {
                PurchaseRank = (LevelPermission)NumberUtils.ParseInt32(value);
            } else {
                Parse(prop, value);
            }
        }
        
        /// <summary> Parses item-specific properties from the given configuration </remarks>
        public abstract void Parse(string prop, string value);
        
        public void SaveConfig(List<string> cfg) {
            cfg.Add("enabled:" + Enabled);
            cfg.Add("purchaserank:" + (int)PurchaseRank);
            Serialise(cfg);
        }
        
        /// <summary> Saves item-specific properties to the given configuration </summary>
        public abstract void Serialise(List<string> cfg);
        
        
        /// <summary> Called when a player is attempting to purchase this item </summary>
        /// <remarks> Usually called when a player does /buy [item name] &lt;args&gt; </remarks>
        public abstract void OnPurchase(Player p, string args);
        
        /// <summary> Called when the player does /eco [item name] [option] &lt;value&gt; </summary>
        protected internal abstract void OnSetup(Player p, string[] args);
        
        /// <summary> Called when the player does /eco help [item name] </summary>
        protected internal virtual void OnSetupHelp(Player p) {
            p.Message(Locale.Get("economy.item.help_enable", p), Name.ToLower());
            p.Message(Locale.Get("economy.item.help_enable2", p));
            p.Message(Locale.Get("economy.item.help_rank", p), Name.ToLower());
            p.Message(Locale.Get("economy.item.help_rank2", p));
        }

        /// <summary> Called when the player does /store </summary>
        protected internal abstract void OnStoreOverview(Player p);
        
        /// <summary> Outputs detailed information about how to purchase this item to the given player </summary>
        /// <remarks> Usually called when the player does /store [item name] </remarks>
        protected internal abstract void OnStoreCommand(Player p);
        

        internal void Setup(Player p, string[] args) {
            string cmd = args[1];
            if (cmd.CaselessEq("enable")) {
                p.Message(Locale.Get("economy.item.now_enabled", p), Name);
                Enabled = true;
            } else if (cmd.CaselessEq("disable")) {
                p.Message(Locale.Get("economy.item.now_disabled", p), Name);
                Enabled = false;
            } else if (cmd.CaselessStarts("purchaserank")) {
                if (args.Length == 2) { p.Message(Locale.Get("economy.item.need_rank", p)); return; }
                Group grp = Matcher.FindRanks(p, args[2]);
                if (grp == null) return;
                
                PurchaseRank = grp.Permission;
                p.Message(Locale.Get("economy.item.min_rank_set", p), Name, grp.ColoredName);
            } else {
                OnSetup(p, args);
            }
        }
        
        protected static bool CheckPrice(Player p, int price, string item) {
            if (p.money < price) {
                p.Message(Locale.Get("economy.item.not_enough", p), item, Server.Config.Currency); 
                return false;
            }
            return true;
        }
    }
    
    /// <summary> Simple item, in that it only has one cost value. </summary>
    public abstract class SimpleItem : Item 
    {        
        /// <summary> How much this item costs to purchase. </summary>
        public int Price = 100;
        
        public override void Parse(string prop, string value) {
            if (prop.CaselessEq("price")) {
                Price = NumberUtils.ParseInt32(value);
            }
        }
        
        public override void Serialise(List<string> cfg) {
            cfg.Add("price:" + Price);
        }
        
        protected bool CheckPrice(Player p) { return CheckPrice(p, Price, string.Format(Locale.Get("economy.item.a_item", p), Name)); }
        
        protected internal override void OnSetup(Player p, string[] args) {
            if (args[1].CaselessEq("price")) {
                int cost = 0;
                if (!CommandParser.GetInt(p, args[2], "Price", ref cost)) return;
                
                p.Message(Locale.Get("economy.item.price_changed", p), Name, cost, Server.Config.Currency);
                Price = cost;
            } else {
                p.Message(Locale.Get("economy.item.supported_actions", p));
            }
        }
        
        protected internal override void OnSetupHelp(Player p) {
            base.OnSetupHelp(p);
            p.Message(Locale.Get("economy.item.help_price", p), Name.ToLower());
            p.Message(Locale.Get("economy.item.help_price2", p), Server.Config.Currency);
        }
        
        protected internal override void OnStoreOverview(Player p) {
            if (p.Rank >= PurchaseRank) {
                p.Message("&6{0} &S- &a{1} &S{2}", Name, Price, Server.Config.Currency);
            } else {
                string grpName = Group.GetColoredName(PurchaseRank);
                p.Message("&6{0} &S({3}&S+) - &a{1} &S{2}", Name, Price, Server.Config.Currency, grpName);
            }
        }
        
        protected internal override void OnStoreCommand(Player p) {
            p.Message(Locale.Get("economy.item.buy_usage", p), Name);
            OutputItemInfo(p);
        }
        
        protected void OutputItemInfo(Player p) {
            p.Message(Locale.Get("economy.item.costs", p), Price, Server.Config.Currency);
            List<string> shortcuts = new List<string>();
            foreach (Alias a in Alias.aliases) 
            {
                if (!a.Target.CaselessEq("buy") || a.Format == null) continue;
                
                // Find if there are any custom aliases for this item
                bool matchFound = false;
                foreach (string alias in Aliases) 
                {
                    if (!a.Format.CaselessEq(alias)) continue;
                    matchFound = true; break;
                }
                
                if (!matchFound) continue;
                shortcuts.Add("/" + a.Trigger);
            }
            
            if (shortcuts.Count == 0) return;
            p.Message(Locale.Get("help.shortcuts", p) + " &T{0}", shortcuts.Join());
        }
    }
}
