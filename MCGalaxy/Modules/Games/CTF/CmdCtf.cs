/* 
    Copyright 2010 MCSharp team (Modified for use with MCZall/MCLawl/MCForge)
    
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

namespace MCGalaxy.Modules.Games.CTF
{
    sealed class CmdCTF : RoundsGameCmd 
    {
        public override string name { get { return "CTF"; } }
        public override string shortcut { get { return "CTFSetup"; } }
        protected override RoundsGame Game { get { return CTFGame.Instance; } }
        public override CommandPerm[] ExtraPerms {
            get { return new[] { new CommandPerm(LevelPermission.Operator, "can manage CTF") }; }
        }
        
        protected override void HandleSet(Player p, RoundsGame game, string[] args) {
            string prop = args[1];
            CTFMapConfig cfg = new CTFMapConfig();
            LoadMapConfig(p, cfg);
            
            if (prop.CaselessEq("bluespawn")) {
                cfg.BlueSpawn = (Vec3U16)p.Pos.FeetBlockCoords;
                p.Message(Locale.Get("ctf.set_blue_spawn", p), cfg.BlueSpawn);
                SaveMapConfig(p, cfg);
            } else if (prop.CaselessEq("redspawn")) {
                cfg.RedSpawn = (Vec3U16)p.Pos.FeetBlockCoords;
                p.Message(Locale.Get("ctf.set_red_spawn", p), cfg.RedSpawn);
                SaveMapConfig(p, cfg);
            } else if (prop.CaselessEq("blueflag")) {
                p.Message(Locale.Get("ctf.place_blue_flag", p));
                p.MakeSelection(1, cfg, BlueFlagCallback);
            } else if (prop.CaselessEq("redflag")) {
                p.Message(Locale.Get("ctf.place_red_flag", p));
                p.MakeSelection(1, cfg, RedFlagCallback);
            } else if (prop.CaselessEq("divider")) {
                cfg.ZDivider = p.Pos.BlockZ;
                p.Message(Locale.Get("ctf.set_divider", p), cfg.ZDivider);
                SaveMapConfig(p, cfg);
            } else {
                Help(p, "set");
            }
        }
        
        bool BlueFlagCallback(Player p, Vec3S32[] marks, object state, BlockID block) {
            CTFMapConfig cfg = (CTFMapConfig)state;
            Vec3U16 P = (Vec3U16)marks[0];
            cfg.BlueFlagPos = P;
            p.Message(Locale.Get("ctf.set_blue_flag_pos", p), P);
            
            block = p.level.GetBlock(P.X, P.Y, P.Z);
            if (block == Block.Air) block = Block.Blue;
            cfg.BlueFlagBlock = block;
            p.Message(Locale.Get("ctf.set_blue_flag_block", p), Block.GetName(p, block));
            
            SaveMapConfig(p, cfg);
            return false;
        }
        
        bool RedFlagCallback(Player p, Vec3S32[] marks, object state, BlockID block) {
            CTFMapConfig cfg = (CTFMapConfig)state;
            Vec3U16 P = (Vec3U16)marks[0];         
            cfg.RedFlagPos = P;
            p.Message(Locale.Get("ctf.set_red_flag_pos", p), P);
            
            block = p.level.GetBlock(P.X, P.Y, P.Z);
            if (block == Block.Air) block = Block.Red;
            cfg.RedFlagBlock = block;
            p.Message(Locale.Get("ctf.set_red_flag_block", p), Block.GetName(p, block));
            
            SaveMapConfig(p, cfg);
            return false;
        }
        
        public override void Help(Player p, string message) {
            if (message.CaselessEq("set")) {
                p.Message(Locale.Get("ctf.help_set1", p));
                p.Message(Locale.Get("ctf.help_set2", p));
                p.Message(Locale.Get("ctf.help_set3", p));
                p.Message(Locale.Get("ctf.help_set4", p));
                p.Message(Locale.Get("ctf.help_set5", p));
                p.Message(Locale.Get("ctf.help_set6", p));
                p.Message(Locale.Get("ctf.help_set7", p));
            } else {
                Help(p);
            }
        }
                
        public override void Help(Player p) {
            p.Message(Locale.Get("ctf.help1", p));
            p.Message(Locale.Get("ctf.help2", p));
            p.Message(Locale.Get("ctf.help3", p));
            p.Message(Locale.Get("ctf.help4", p));
            p.Message(Locale.Get("ctf.help5", p));
            p.Message(Locale.Get("ctf.help6", p));
            p.Message(Locale.Get("ctf.help7", p));
        }
    }
}
