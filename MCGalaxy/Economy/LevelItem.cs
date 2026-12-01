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
using MCGalaxy.Generator;

namespace MCGalaxy.Eco 
{    
    public sealed class LevelItem : Item 
    {    
        public LevelItem() {
            Aliases = new string[] { "level", "levels", "map", "maps" };
        }
        
        public override string Name { get { return "Level"; } }
        
        public List<LevelPreset> Presets = new List<LevelPreset>();
        public class LevelPreset 
        {
            public int price;
            public string name;
            public string x, y, z;
            public string type;
        }
        
        public override void Parse(string prop, string value) {
            if (!prop.CaselessEq("levels")) return;
            string[] args = value.Split(':');
            
            LevelPreset preset = FindPreset(args[0]);
            if (preset == null) {
                preset = new LevelPreset();
                preset.name = args[0];
                Presets.Add(preset);
            }
            
            switch (args[1]) {
                case "price": preset.price = int.Parse(args[2]); break;
                case "x": preset.x = args[2]; break;
                case "y": preset.y = args[2]; break;
                case "z": preset.z = args[2]; break;
                case "type": preset.type = args[2]; break;
            }
        }
        
        public override void Serialise(List<string> cfg) {
            foreach (LevelPreset preset in Presets) 
            {
                string prefix = "levels:" + preset.name;
                
                cfg.Add(prefix + ":price:" + preset.price);
                cfg.Add(prefix + ":x:" + preset.x);
                cfg.Add(prefix + ":y:" + preset.y);
                cfg.Add(prefix + ":z:" + preset.z);
                cfg.Add(prefix + ":type:" + preset.type);
            }
        }
        
        public override void OnPurchase(Player p, string raw) {
            string[] args = raw.SplitSpaces();
            if (raw.Length == 0) { OnStoreCommand(p); return; }
            LevelPreset preset = FindPreset(args[0]);
            
            if (preset == null) { p.Message(Locale.Get("economy.levelitem.not_preset", p)); return; }
            if (!CheckPrice(p, preset.price, Locale.Get("economy.levelitem.that_map", p))) return;
            
            string name = null;
            if (args.Length > 1) {
                name = p.name + "_" + args[1];
            } else {
                // use a numbered map by default
                for (int i = 1; i < 100; i++) {
                    name = p.name + "_" + i;
                    if (!LevelInfo.MapExists(name)) break;
                }
            }
            
            p.Message(Locale.Get("economy.levelitem.creating", p), name);
            
            ushort x = 0, y = 0, z = 0;
            string[] xyz = { preset.x, preset.y, preset.z };
            if (!MapGen.GetDimensions(p, xyz, 0, ref x, ref y, ref z, false)) return;
            
            MapGen gen = MapGen.Find(preset.type);
            Level lvl  = MapGen.Generate(p, gen, name, x, y, z, "");
            if (lvl == null) return;
            
            MapGen.SetRealmPerms(p, lvl);           
            try {
                lvl.Save(true);
            } finally {
                lvl.Dispose();
                Server.DoGC();
            }
            Economy.MakePurchase(p, preset.price, "%3Map: %f" + preset.name);
        }
        
        protected internal override void OnSetup(Player p, string[] args) {
            LevelPreset preset = FindPreset(args[2]);
            string cmd = args[1];
            
            if (Command.IsCreateAction(cmd)) {
                AddPreset(p, args, preset);
            } else if (Command.IsDeleteAction(cmd)) {
                RemovePreset(p, args, preset);
            } else if (Command.IsEditAction(cmd)) {
                EditPreset(p, args, preset);
            } else {
                OnSetupHelp(p);
            }
        }
        
        void AddPreset(Player p, string[] args, LevelPreset preset) {
            if (preset != null) { p.Message(Locale.Get("economy.levelitem.exists", p)); return; }
            
            preset = new LevelPreset();
            preset.name = args[2];
            
            ushort x = 0, y = 0, z = 0;
            if (!MapGen.GetDimensions(p, args, 3, ref x, ref y, ref z)) return;
            preset.x = args[3]; preset.y = args[4]; preset.z = args[5];
            
            if (MapGen.Find(args[6]) == null) {
                MapGen.PrintThemes(p); return;
            }
            preset.type = args[6];
            if (!CommandParser.GetInt(p, args[7], "Price", ref preset.price, 0)) return;

            Presets.Add(preset);
            p.Message(Locale.Get("economy.levelitem.added", p));
            p.Message(Locale.Get("economy.levelitem.name", p), preset.name);
            p.Message("x:" + preset.x + ", y:" + preset.y + ", z:" + preset.z);
            p.Message(Locale.Get("economy.levelitem.type", p), preset.type);
            p.Message(Locale.Get("economy.levelitem.price", p), preset.price, Server.Config.Currency);
        }
        
        void RemovePreset(Player p, string[] args, LevelPreset preset) {
            if (preset == null) { p.Message(Locale.Get("economy.levelitem.not_exist", p)); return; }
            Presets.Remove(preset);
            p.Message(Locale.Get("economy.levelitem.removed", p), preset.name);
        }

        void EditPreset(Player p, string[] args, LevelPreset preset) {
            if (preset == null) { p.Message(Locale.Get("economy.levelitem.not_exist", p)); return; }
            
            if (args[3] == "name" || args[3] == "title") {
                preset.name = args[4];
                p.Message(Locale.Get("economy.levelitem.name_changed", p), preset.name);
            } else if (args[3] == "x" || args[3] == "y" || args[3] == "z") {
                string[] dims = new string[] { preset.x, preset.y, preset.z };
                if (args[3] == "x") dims[0] = args[4];
                if (args[3] == "y") dims[1] = args[4];
                if (args[3] == "z") dims[2] = args[4];
                
                ushort x = 0, y = 0, z = 0;
                if (!MapGen.GetDimensions(p, dims, 0, ref x, ref y, ref z)) return;
                preset.x = dims[0]; preset.y = dims[1]; preset.z = dims[2];
                
                p.Message(Locale.Get("economy.levelitem.size_changed", p), args[3], args[4]);
            } else if (args[3] == "type" || args[3] == "theme") {
                if (MapGen.Find(args[4]) == null) { MapGen.PrintThemes(p); return; }
                
                preset.type = args[4];
                p.Message(Locale.Get("economy.levelitem.type_changed", p), preset.type);
            } else if (args[3] == "price") {
                int newPrice = 0;
                if (!CommandParser.GetInt(p, args[4], "Price", ref newPrice, 0)) return;
                
                preset.price = newPrice;
                p.Message(Locale.Get("economy.levelitem.price_changed", p), preset.price, Server.Config.Currency);
            } else {
                p.Message(Locale.Get("economy.levelitem.supported_props", p));
            }
        }
        
        protected internal override void OnSetupHelp(Player p) {
            base.OnSetupHelp(p);
            p.Message(Locale.Get("economy.levelitem.help1", p));
            p.Message(Locale.Get("economy.levelitem.help2", p));
            p.Message(Locale.Get("economy.levelitem.help3", p));
            p.Message(Locale.Get("economy.levelitem.help4", p));
        }
        
        protected internal override void OnStoreOverview(Player p) {
            p.Message(Locale.Get("economy.levelitem.overview", p));
        }
        
        protected internal override void OnStoreCommand(Player p) {
            p.Message(Locale.Get("economy.levelitem.available", p));
            if (Presets.Count == 0) {
                p.Message(Locale.Get("economy.levelitem.none", p)); return;
            }
            
            foreach (LevelPreset preset in Presets) {
                p.Message("&6{0} &S({1}, {2}, {3}) {4}: &a{5} &S{6}",
                          preset.name, preset.x, preset.y, preset.z,
                          preset.type, preset.price, Server.Config.Currency);
            }
        }
        
        public LevelPreset FindPreset(string name) {
            foreach (LevelPreset preset in Presets) {
                if (preset.name.CaselessEq(name)) return preset;
            }
            return null;
        }
    }
}
