/*
Copyright 2010 MCSharp team (Modified for use with MCZall/MCLawl/MCForge)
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
using MCGalaxy.Blocks;
using MCGalaxy.Commands.CPE;
using MCGalaxy.Events.PlayerEvents;
using BlockID = System.UInt16;

namespace MCGalaxy.Commands.Info 
{
    public sealed class CmdHelp : Command2 
    {
        public override string name { get { return "Help"; } }
        public override string type { get { return CommandTypes.Information; } }
        public override bool UseableWhenFrozen { get { return true; } }
        public override CommandAlias[] Aliases {
            get { return new[] {
                new CommandAlias("CmdHelp"),
                new CommandAlias("Ranks", "ranks"),
                new CommandAlias("Colors", "colors"),
                new CommandAlias("Colours", "colors"),
                new CommandAlias("Emotes", "emotes") }; }
        }

        public override void Use(Player p, string message, CommandData data) {
            bool cancel = false;
            OnPlayerHelpEvent.Call(p, message, ref cancel);
            if (cancel) return;
            
            if (message.Length == 0) {
                PrintHelpMenu(p);
            } else if (message.CaselessEq("ranks")) {
                PrintRanks(p);
            } else if (message.CaselessEq("colors") || message.CaselessEq("colours")) {
                PrintColors(p);
            } else if (message.CaselessEq("emotes") || message.CaselessStarts("emotes ")) {
                PrintEmotes(p, message);
            } else {
                if (CmdCommands.ListCommands(p, message)) return;
                if (ParseCommand(p, message) || ParseBlock(p, message) || ParsePlugin(p, message)) return;
                p.Message(Locale.Get("help.not_found", p));
            }
        }
        
        static void PrintHelpMenu(Player p) {
            p.Message(Locale.Get("help.command_categories", p));
            p.Message("  &T{0}", CmdCommands.GetCategories());
            p.Message(Locale.Get("help.other_categories", p));
            p.Message("  &TRanks Colors Emotes Shortcuts Commands");
            p.Message(Locale.Get("help.view_category", p));
            p.Message(Locale.Get("help.view_command", p));
            p.Message(Locale.Get("help.view_info", p));
            p.Message(Locale.Get("help.view_maps", p));
            p.Message(Locale.Get("help.view_realm", p));
            p.Message(Locale.Get("help.join_map", p));
            p.Message(Locale.Get("help.private_msg", p));
        }
        
        static void PrintRanks(Player p) {
            foreach (Group grp in Group.GroupList) 
            {
                p.Message(Locale.Get("help.rank_line", p),
                          grp.ColoredName, grp.DrawLimit, (int)grp.Permission, grp.OverseerMaps);
            }
        }
        
        static void PrintColors(Player p) {
            p.Message(Locale.Get("help.colors_usage", p));
            p.Message(Locale.Get("help.colors_available", p));
            
            p.Message("0 - &0{0} &S| 1 - &1{1} &S| 2 - &2{2} &S| 3 - &3{3}",
                      Colors.Name('0'), Colors.Name('1'), Colors.Name('2'), Colors.Name('3'));
            p.Message("4 - &4{0} &S| 5 - &5{1} &S| 6 - &6{2} &S| 7 - &7{3}",
                      Colors.Name('4'), Colors.Name('5'), Colors.Name('6'), Colors.Name('7'));
            
            p.Message("8 - &8{0} &S| 9 - &9{1} &S| a - &a{2} &S| b - &b{3}",
                      Colors.Name('8'), Colors.Name('9'), Colors.Name('a'), Colors.Name('b'));
            p.Message("c - &c{0} &S| d - &d{1} &S| e - &e{2} &S| f - &f{3}",
                      Colors.Name('c'), Colors.Name('d'), Colors.Name('e'), Colors.Name('f'));
            
            foreach (ColorDesc color in Colors.List) 
            {
                if (color.Undefined || Colors.IsStandard(color.Code)) continue;
                CmdCustomColors.PrintColor(p, color);
            }
        }
        
        static void PrintEmotes(Player p, string message) {
            char[] emotes = EmotesHandler.ControlCharReplacements.ToCharArray();
            emotes[0] = EmotesHandler.ExtendedCharReplacements[0]; // replace NULL with house
            
            string[] args = message.SplitSpaces(2);
            string modifier = args.Length > 1 ? args[1] : "";
            Paginator.Output(p, emotes, PrintEmote,
                             "Help emotes", "emotes", modifier);
        }
        
        static void PrintEmote(Player p, char emote) {
            List<string> keywords = new List<string>();
            foreach (var kvp in EmotesHandler.Keywords) 
            {
                if (kvp.Value == emote) keywords.Add("(&S" + kvp.Key + ")");
            }
            p.Message("&f{0} &S- {1}", emote, keywords.Join());
        }
        
        bool ParseCommand(Player p, string message) {
            string[] args = message.SplitSpaces(2);
            string cmdName = args[0], cmdArgs = "";
            Command.Search(ref cmdName, ref cmdArgs);
            
            Command cmd = Command.Find(cmdName);
            if (cmd == null) return false;
            
            if (args.Length == 1) {
                cmd.Help(p);
                Formatter.PrintCommandInfo(p, cmd);
            } else {
                cmd.Help(p, args[1]);
            }
            return true;
        }
        
        bool ParseBlock(Player p, string message) {
            BlockID block = Block.Parse(p, message);
            if (block == Block.Invalid) return false;
            
            p.Message(Locale.Get("help.block_appears_as", p),
                      message, Block.GetName(p, Block.Convert(block)));
            
            BlockPerms.GetPlace(block) .MessageCannotUse(p, "use");
            BlockPerms.GetDelete(block).MessageCannotUse(p, "delete");
            
            DescribePhysics(p, message, block);
            return true;
        }
        
        void DescribePhysics(Player p, string message, BlockID b) {
            BlockProps props = p.IsSuper ? Block.Props[b] : p.level.Props[b];
            
            if (props.IsDoor) {
                p.Message(Locale.Get("help.phys_door", p));
            }
            if (props.oDoorBlock != Block.Invalid) {
                p.Message(Locale.Get("help.phys_odoor", p));
            }
            if (props.IsTDoor) {
                p.Message(Locale.Get("help.phys_tdoor", p));
            }
            if (b == Block.Door_AirActivatable) {
                p.Message(Locale.Get("help.phys_air_switch", p));
            }
            if (b == Block.Fire || b == Block.LavaFire) {
                p.Message(Locale.Get("help.phys_fire", p));
            }
            if (b == Block.Deadly_Air) {
                p.Message(Locale.Get("help.phys_nerve_gas", p));
            }
            if (b == Block.Train) {
                p.Message(Locale.Get("help.phys_train", p), Block.GetName(p, Block.Red));
            }
            if (b == Block.Snake || b == Block.SnakeTail) {
                p.Message(Locale.Get("help.phys_snake", p));
            }
            if (b == Block.ZombieBody) {
                p.Message(Locale.Get("help.phys_zombie", p)); 
            }
            if (b == Block.Creeper) {
                p.Message(Locale.Get("help.phys_creeper", p));
            }
            if (b == Block.Fireworks) {
                p.Message(Locale.Get("help.phys_firework", p));
            }
            if (b == Block.RocketStart) {
                p.Message(Locale.Get("help.phys_rocket", p));
            }
            if (b == Block.FiniteFaucet) {
                p.Message(Locale.Get("help.phys_finite_faucet", p));
            }
            if (b == Block.WaterFaucet || b == Block.LavaFaucet) {
                p.Message(Locale.Get("help.phys_faucet", p));
            }
            if (b == Block.WaterDown || b == Block.LavaDown) {
                p.Message(Locale.Get("help.phys_waterfall", p));
            }
            if (b == Block.FiniteWater || b == Block.FiniteLava) {
                p.Message(Locale.Get("help.phys_finite", p));
            }
            if (b == Block.Deadly_Water || b == Block.Deadly_Lava) {
                p.Message(Locale.Get("help.phys_hot_cold", p));
            }
            if (b == Block.Water || b == Block.Geyser || b == Block.Deadly_ActiveWater) {
                p.Message(Locale.Get("help.phys_active_water", p));
            }
            if (b == Block.Lava || b == Block.Magma || b == Block.Deadly_ActiveLava || b == Block.FastLava || b == Block.Deadly_FastLava) {
                p.Message(Locale.Get("help.phys_active_lava", p));
            }
            
            AnimalAI ai = props.AnimalAI;
            if (ai == AnimalAI.KillerAir || ai == AnimalAI.Fly || ai == AnimalAI.FleeAir) {
                p.Message(Locale.Get("help.phys_birds", p));
            }
            if (ai == AnimalAI.FleeLava || ai == AnimalAI.FleeWater || ai == AnimalAI.KillerLava || ai == AnimalAI.KillerWater) {
                p.Message(Locale.Get("help.phys_fish", p));
            }
        }
        
        bool ParsePlugin(Player p, string message) {
            Plugin pl = Plugin.FindCustom(message);
            if (pl == null) return false;
            
            pl.Help(p); 
            return true;
        }

        public override void Help(Player p) {
            p.Message(Locale.Get("help.help_self", p));
        }
    }
}
