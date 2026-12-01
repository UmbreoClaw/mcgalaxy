/*
    Copyright 2011 MCForge
    Created by Techjar (Jordan S.)
        
    Dual-licensed under the    Educational Community License, Version 2.0 and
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
using MCGalaxy.Commands;
using MCGalaxy.Commands.Fun;
using MCGalaxy.Games;
using MCGalaxy.Maths;
using BlockID = System.UInt16;

namespace MCGalaxy.Modules.Games.LS 
{
    sealed class CmdLavaSurvival : RoundsGameCmd 
    {
        public override string name { get { return "LavaSurvival"; } }
        public override string shortcut { get { return "LS"; } }
        protected override RoundsGame Game { get { return LSGame.Instance; } }
        public override CommandPerm[] ExtraPerms {
            get { return new[] { new CommandPerm(LevelPermission.Operator, "can manage lava survival") }; }
        }

        protected override void HandleSet(Player p, RoundsGame game, string[] args) {
            string prop = args[1];
            LSMapConfig cfg = new LSMapConfig();
            LoadMapConfig(p, cfg);
            
            if (prop.CaselessEq("spawn")) {
                HandleSetSpawn(p, args, cfg);
            } else if (prop.CaselessEq("block")) {
                HandleSetBlock(p, args, cfg);
            } else if (prop.CaselessEq("other")) {
                HandleSetOther(p, args, cfg, 
                               (LSConfig)game.GetConfig());
            } else if (prop.CaselessEq("layer")) {
                HandleSetLayer(p, args, cfg, 
                               (LSConfig)game.GetConfig());
            } else {
                Help(p, "set");
            }
        }

        static bool ParseChance(Player p, string arg, string[] args, ref int value) {
            if (!CommandParser.GetInt(p, args[3], "Chance", ref value, 0, 100)) return false;
            p.Message(Locale.Get("ls.set_chance", p), arg, value);
            return true;
        }
        
        static bool ParseTimespan(Player p, string arg, string[] args, ref TimeSpan? span) {
            TimeSpan value = default(TimeSpan);
            if (!CommandParser.GetTimespan(p, args[3], ref value, "set " + arg + " to", "m")) return false;
            
            span = value;
            p.Message(Locale.Get("ls.set_timespan", p), arg, value.Shorten(true));
            return true;
        }
        
        
        void HandleSetSpawn(Player p, string[] args, LSMapConfig cfg) {
            if (args.Length < 3) {
                p.Message(Locale.Get("ls.flood_pos", p), cfg.FloodPos);
                p.Message(Locale.Get("ls.safe_zone", p), cfg.SafeZoneMin, cfg.SafeZoneMax);
                return;
            }
            
            string prop = args[2];
            if (prop.CaselessEq("flood")) {
                p.Message(Locale.Get("ls.place_flood_pos", p));
                p.MakeSelection(1, cfg, SetFloodPos);
                return;
            } else if (prop.CaselessEq("safe")) {
                p.Message(Locale.Get("cmd.highlight.msg1", p));
                p.MakeSelection(2, cfg, SetSafeZone);
                return;
            }
            
            Help(p, "spawn");
        }
        
        bool SetFloodPos(Player p, Vec3S32[] m, object state, BlockID block) {
            LSMapConfig cfg = (LSMapConfig)state;
            cfg.FloodPos    = (Vec3U16)m[0];
            SaveMapConfig(p, cfg);

            p.Message(Locale.Get("ls.flood_pos_set", p), m[0]);
            return false;
        }
        
        bool SetSafeZone(Player p, Vec3S32[] m, object state, BlockID block) {
            LSMapConfig cfg = (LSMapConfig)state;
            cfg.SafeZoneMin = (Vec3U16)Vec3S32.Min(m[0], m[1]);
            cfg.SafeZoneMax = (Vec3U16)Vec3S32.Max(m[0], m[1]);
            SaveMapConfig(p, cfg);

            p.Message(Locale.Get("ls.safe_zone_set", p), cfg.SafeZoneMin, cfg.SafeZoneMax);
            return false;
        }
        
        void HandleSetBlock(Player p, string[] args, LSMapConfig cfg) {
            if (args.Length < 3) {
                p.Message(Locale.Get("ls.fast_chance", p), cfg.FastChance);
                p.Message(Locale.Get("ls.water_chance", p), cfg.WaterChance);
                p.Message(Locale.Get("ls.upwards_chance", p), cfg.FloodUpChance);
                return;
            }
            
            string prop = args[2];
            if (args.Length < 4) { Help(p, "block"); return; }
            bool ok = false;
            
            if (prop.CaselessEq("fast")) {
                ok = ParseChance(p, Locale.Get("ls.arg_fast_lava", p), args, ref cfg.FastChance);
            } else if (prop.CaselessEq("water")) {
                ok = ParseChance(p, Locale.Get("ls.arg_water_flood", p), args, ref cfg.WaterChance);
            } else if (prop.CaselessEq("upwards")) {
                ok = ParseChance(p, Locale.Get("ls.arg_flood_upwards", p), args, ref cfg.FloodUpChance);
            } else {
                Help(p, "block");
            }
            
            if (ok) SaveMapConfig(p, cfg);
        }
        
        void HandleSetOther(Player p, string[] args, LSMapConfig cfg, LSConfig gameCfg) {
            if (args.Length < 3) {
                p.Message(Locale.Get("ls.round_time", p), gameCfg.GetRoundTime(cfg).Shorten(true));
                p.Message(Locale.Get("ls.flood_time", p), gameCfg.GetFloodTime(cfg).Shorten(true));
                return;
            }
            
            string prop = args[2];
            if (args.Length < 4) { Help(p, "other"); return; }
            bool ok = false;
            
            if (prop.CaselessEq("round")) {
                ok = ParseTimespan(p, Locale.Get("ls.arg_round_time", p), args, ref cfg._RoundTime);
            } else if (prop.CaselessEq("flood")) {
                ok = ParseTimespan(p, Locale.Get("ls.arg_flood_time", p), args, ref cfg._FloodTime);
            } else {
                Help(p, "other");
            }
            
            if (ok) SaveMapConfig(p, cfg);
        }


        void HandleSetLayer(Player p, string[] args, LSMapConfig cfg, LSConfig gameCfg) {
            if (args.Length < 3) {
                p.Message(Locale.Get("ls.layer_chance", p), cfg.LayerChance);
                p.Message(Locale.Get("ls.layer_time", p), gameCfg.GetLayerInterval(cfg).Shorten(true));
                p.Message(Locale.Get("ls.layer_pos", p), cfg.LayerPos);
                p.Message(Locale.Get("ls.layer_info", p),
                          cfg.LayerCount, cfg.LayerHeight);
                return;
            }
            
            string prop = args[2];
            if (prop.CaselessEq("spawn")) {
                p.Message(Locale.Get("ls.place_layer_pos", p));
                p.MakeSelection(1, cfg, SetLayerPos);
                return;
            }
            
            if (args.Length < 4) { Help(p, "layer"); return; }
            bool ok = false;
            
            if (prop.CaselessEq("time")) {
                ok = ParseTimespan(p, Locale.Get("ls.arg_layer_time", p), args, ref cfg._LayerInterval);
            } else if (prop.CaselessEq("height")) {
                ok = CommandParser.GetInt(p, args[3], "Height", ref cfg.LayerHeight);
                if (ok) p.Message(Locale.Get("ls.layer_height_set", p), cfg.LayerHeight);
            } else if (prop.CaselessEq("count")) {
                ok = CommandParser.GetInt(p, args[3], "Count", ref cfg.LayerCount, 0);
                if (ok) p.Message(Locale.Get("ls.layer_count_set", p), cfg.LayerCount);
            } else if (prop.CaselessEq("chance")) {
                ok = ParseChance(p, Locale.Get("ls.arg_layer_flood", p), args, ref cfg.LayerChance);
            } else {
                Help(p, "layer");
            }
            
            if (ok) SaveMapConfig(p, cfg);
        }
        
        bool SetLayerPos(Player p, Vec3S32[] m, object state, BlockID block) {
            LSMapConfig cfg = (LSMapConfig)state;
            cfg.LayerPos    = (Vec3U16)m[0];
            SaveMapConfig(p, cfg);

            p.Message(Locale.Get("ls.layer_pos_set", p), m[0]);
            return false;
        }
        
        public override void Help(Player p, string message) {
            if (message.CaselessEq("set")) {
                p.Message(Locale.Get("ls.help_set1", p));
                p.Message(Locale.Get("ls.help_set2", p));
                p.Message(Locale.Get("ls.help_set3", p));
                p.Message(Locale.Get("ls.help_set4", p));
            } else if (message.CaselessEq("spawn")) {
                p.Message(Locale.Get("ls.help_spawn1", p));
                p.Message(Locale.Get("ls.help_spawn2", p));
                p.Message(Locale.Get("ls.help_spawn3", p));
            } else if (message.CaselessEq("block")) {
                p.Message(Locale.Get("ls.help_block1", p));
                p.Message(Locale.Get("ls.help_block2", p));
                p.Message(Locale.Get("ls.help_block3", p));
                p.Message(Locale.Get("ls.help_block4", p));
                p.Message(Locale.Get("ls.help_block5", p));
                p.Message(Locale.Get("ls.help_block6", p));
            } else if (message.CaselessEq("other")) {
                p.Message(Locale.Get("ls.help_other1", p));
                p.Message(Locale.Get("ls.help_other2", p));
                p.Message(Locale.Get("ls.help_other3", p));
                p.Message(Locale.Get("ls.help_other4", p));
                p.Message(Locale.Get("ls.help_other5", p));
            } else if (message.CaselessEq("layer")) {
                p.Message(Locale.Get("ls.help_layer1", p));
                p.Message(Locale.Get("ls.help_layer2", p));
                p.Message(Locale.Get("ls.help_layer3", p));
                p.Message(Locale.Get("ls.help_layer4", p));
                p.Message(Locale.Get("ls.help_layer5", p));
                p.Message(Locale.Get("ls.help_layer6", p));
                p.Message(Locale.Get("ls.help_layer7", p));
                p.Message(Locale.Get("ls.help_layer8", p));
            } else {
                base.Help(p, message);
            }
        }
        
        public override void Help(Player p) {
            p.Message(Locale.Get("ls.help1", p));
            p.Message(Locale.Get("ls.help2", p));
            p.Message(Locale.Get("ls.help3", p));
            p.Message(Locale.Get("ls.help4", p));
            p.Message(Locale.Get("ls.help5", p));
            p.Message(Locale.Get("ls.help6", p));
            p.Message(Locale.Get("ls.help7", p));
        }
    }
}
