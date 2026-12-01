/*
    Copyright 2010 MCLawl Team -
    Created by Snowl (David D.) and Cazzar (Cayde D.)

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

namespace MCGalaxy.Modules.Games.ZS
{
    sealed class CmdZombieSurvival : RoundsGameCmd 
    {
        public override string name { get { return "ZombieSurvival"; } }
        public override string shortcut { get { return "ZS"; } }
        protected override RoundsGame Game { get { return ZSGame.Instance; } }
        public override CommandAlias[] Aliases {
            get { return new[] { new CommandAlias("ZG"), new CommandAlias("RoundTime", "set roundtime") }; }
        }
        public override CommandPerm[] ExtraPerms {
            get { return new[] { new CommandPerm(LevelPermission.Operator, "can manage zombie survival") }; }
        }
        
        protected override void HandleSet(Player p, RoundsGame game_, string[] args) {
            ZSGame game  = (ZSGame)game_;
            ZSConfig cfg = game.Config;
            string prop  = args[1];
            LevelConfig lCfg = p.level.Config;
            
            if (prop.CaselessEq("map")) {
                p.Message(Locale.Get("zs.cmd.pillaring_allowed", p), lCfg.Pillaring);
                p.Message(Locale.Get("zs.cmd.build_type", p), lCfg.BuildType);
                p.Message(Locale.Get("zs.cmd.round_time", p), lCfg.RoundTime.Shorten(true, true));
                return;
            }
            if (args.Length < 3) { Help(p, "set"); return; }  
            
            if (prop.CaselessEq("hitbox")) {
                if (!CommandParser.GetReal(p, args[2], "Hitbox detection", ref cfg.HitboxDist, 0, 4)) return;
                p.Message(Locale.Get("zs.cmd.set_hitbox", p), cfg.HitboxDist);
                
                cfg.Save(); return;
            } else if (prop.CaselessEq("maxmove")) {
                if (!CommandParser.GetReal(p, args[2], "Max move distance", ref cfg.MaxMoveDist, 0, 4)) return;
                p.Message(Locale.Get("zs.cmd.set_maxmove", p), cfg.MaxMoveDist);
                
                cfg.Save(); return;
            } else if (prop.CaselessEq("pillaring")) {
                if (!CommandParser.GetBool(p, args[2], ref lCfg.Pillaring)) return;
                
                p.Message(Locale.Get("zs.cmd.set_pillaring", p), lCfg.Pillaring);
                game.UpdateAllStatus2();
            } else if (prop.CaselessEq("build")) {
                if (!CommandParser.GetEnum(p, args[2], "Build type", ref lCfg.BuildType)) return;
                p.level.UpdateBlockPermissions();
                
                p.Message(Locale.Get("zs.cmd.set_build", p), lCfg.BuildType);
                game.UpdateAllStatus2();
            } else if (prop.CaselessEq("roundtime")) {
                if (!ParseTimespan(p, "round time", args, ref lCfg.RoundTime)) return;
            } else {
                Help(p, "set"); return;
            }
            p.level.SaveSettings();
        }
        
        static bool ParseTimespan(Player p, string arg, string[] args, ref TimeSpan span) {
            if (!CommandParser.GetTimespan(p, args[2], ref span, "set " + arg + " to", "m")) return false;
            p.Message(Locale.Get("zs.cmd.set_roundtime", p), span.Shorten(true));
            return true;
        }
        
        public override void Help(Player p, string message) {
            if (message.CaselessEq("set")) {
                p.Message(Locale.Get("zs.cmd.help_set1", p));
                p.Message(Locale.Get("zs.cmd.help_set2", p));
            } else if (message.CaselessEq("game")) {
                p.Message(Locale.Get("zs.cmd.help_game1", p));
                p.Message(Locale.Get("zs.cmd.help_game2", p));
                p.Message(Locale.Get("zs.cmd.help_game3", p));
                p.Message(Locale.Get("zs.cmd.help_game4", p));
            } else if (message.CaselessEq("map")) {
                p.Message(Locale.Get("zs.cmd.help_map1", p));
                p.Message(Locale.Get("zs.cmd.help_map2", p));
                p.Message(Locale.Get("zs.cmd.help_map3", p));
                p.Message(Locale.Get("zs.cmd.help_map4", p));
                p.Message(Locale.Get("zs.cmd.help_map5", p));
                p.Message(Locale.Get("zs.cmd.help_map6", p));
                p.Message(Locale.Get("zs.cmd.help_map7", p));
            } else {
                base.Help(p, message);
            }
        }
        
        public override void Help(Player p) {
            p.Message(Locale.Get("zs.cmd.help1", p));
            p.Message(Locale.Get("zs.cmd.help2", p));
            p.Message(Locale.Get("zs.cmd.help3", p));
            p.Message(Locale.Get("zs.cmd.help4", p));
            p.Message(Locale.Get("zs.cmd.help5", p));
            p.Message(Locale.Get("zs.cmd.help6", p));
            p.Message(Locale.Get("zs.cmd.help7", p));
        }
    }
}
