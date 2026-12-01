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
using BlockID = System.UInt16;

namespace MCGalaxy.Blocks {
    
    public sealed class BlockOption {
        public string Name, Help;
        public BlockOptions.OptionSetter SetFunc;
        
        public BlockOption(string name, BlockOptions.OptionSetter func, string help) {
            Name = name; SetFunc = func; Help = help;
        }
    }
    
    public static class BlockOptions {
        public delegate void OptionSetter(Player p, BlockProps[] scope, BlockID b, string value);

        public static List<BlockOption> Options = new List<BlockOption>() {
            new BlockOption("Portal",       SetPortal, "&HToggles whether the block is a &T/Portal"),
            new BlockOption("MessageBlock", SetMB,     "&HToggles whether the block is a &T/MessageBlock"),
            new BlockOption("Rails",        SetRails,  "&HToggles whether &Strain &Hblocks can run over this block"),
            new BlockOption("WaterKills",   SetWater,  "&HToggles whether flooding water kills this block"),
            new BlockOption("LavaKills",    SetLava,   "&HToggles whether flooding lava kills this block"),
            new BlockOption("Door",         SetDoor,   "&HToggles whether this block is a Door block"),
            new BlockOption("tDoor",        SetTDoor,  "&HToggles whether this block is a tDoor block"),
            new BlockOption("Killer",       SetKiller, "&HToggles whether colliding with this block kills player"),
            new BlockOption("DeathMessage", SetDeathMsg, "&HSets or removes the death message for this block " +
                            "(Note: &S@p &His a placeholder for name of player who dies"),
            new BlockOption("AnimalAI",   SetAI,     "&HSets the flying or swimming animal AI for this block. " +
                            "Types: &f" + Enum.GetNames(typeof(AnimalAI)).Join()),
            new BlockOption("StackBlock", SetStackId,"&HSets the block this block is changed into, when placed on top " +
                            "of itself (e.g. placing a slab on top of another slab turns into a double slab)"),
            new BlockOption("OPBlock",    SetOPBlock,"&HMarks the block as being on OP block. OP blocks can't be " +
                            "blown up by explosions, and can't be replaced in games when build type is ModifyOnly."),
            new BlockOption("Drownable",  SetDrown,  "&HSets whether this block can drown players " +
                            "(Note &T/Map death &Hmust be enabled for players to drown)"),
            new BlockOption("Grass",      SetGrass,  "&HSets the block that this block is changed into, " +
                            "when exposed to sunlight (leave block blank to remove)"),
            new BlockOption("Dirt",       SetDirt,   "&HSets the block that this block is changed into, " +
                            "when no longer exposed to sunlight (leave block blank to remove)"),
            new BlockOption("oDoor",      SetODoor,  "&HSets the block that this block is changed into, " +
                            "when activated by a neighbouring door"),
        };
        
        public static BlockOption Find(string opt) {
            if (opt.CaselessEq("MB"))       opt = "MessageBlock";
            if (opt.CaselessEq("Death"))    opt = "Killer";
            if (opt.CaselessEq("DeathMsg")) opt = "DeathMessage";
            if (opt.CaselessEq("Animal"))   opt = "AnimalAI";
            if (opt.CaselessEq("StackID"))  opt = "StackBlock";
            if (opt.CaselessEq("Drown"))    opt = "Drownable";
            
            foreach (BlockOption option in Options) {
                if (option.Name.CaselessEq(opt)) return option;
            }
            return null;
        }
        
        
        static void SetPortal(Player p, BlockProps[] s, BlockID b, string v) { ToggleBehaviour(p,s,b, "blockopts.type.portal",        ref s[b].IsPortal); }
        static void SetMB(Player p,     BlockProps[] s, BlockID b, string v) { ToggleBehaviour(p,s,b, "blockopts.type.message_block", ref s[b].IsMessageBlock); }
        static void SetRails(Player p,  BlockProps[] s, BlockID b, string v) { Toggle(p,s,b, "blockopts.type.rails",     ref s[b].IsRails); }
        static void SetWater(Player p,  BlockProps[] s, BlockID b, string v) { Toggle(p,s,b, "blockopts.type.water_kills", ref s[b].WaterKills); }
        static void SetLava(Player p,   BlockProps[] s, BlockID b, string v) { Toggle(p,s,b, "blockopts.type.lava_kills",  ref s[b].LavaKills); }
        static void SetDoor(Player p,   BlockProps[] s, BlockID b, string v) { ToggleBehaviour(p,s,b, "blockopts.type.door", ref s[b].IsDoor); }
        static void SetTDoor(Player p,  BlockProps[] s, BlockID b, string v) { ToggleBehaviour(p,s,b, "blockopts.type.tdoor",ref s[b].IsTDoor); }
        static void SetKiller(Player p, BlockProps[] s, BlockID b, string v) { Toggle(p,s,b, "blockopts.type.killer",  ref s[b].KillerBlock); }
        static void SetOPBlock(Player p,BlockProps[] s, BlockID b, string v) { Toggle(p,s,b, "blockopts.type.opblock",     ref s[b].OPBlock); }
        static void SetDrown(Player p,  BlockProps[] s, BlockID b, string v) { Toggle(p,s,b, "blockopts.type.drownable",  ref s[b].Drownable); }
        static void SetGrass(Player p,  BlockProps[] s, BlockID b, string v) { SetBlock(p,s,b,v, "blockopts.type.grass",  ref s[b].GrassBlock); }
        static void SetDirt(Player p,   BlockProps[] s, BlockID b, string v) { SetBlock(p,s,b,v, "blockopts.type.dirt",   ref s[b].DirtBlock); }
        static void SetODoor(Player p,  BlockProps[] s, BlockID b, string v) { SetBlock(p,s,b,v, "blockopts.type.odoor",  ref s[b].oDoorBlock); }
        
        // NOTE: Make sure to keep this in sync with BlockBehaviour.GetDeleteHandler
        static string CheckBehaviour(BlockProps[] props, BlockID block) {
            if (props[block].IsMessageBlock)              return "blockopts.behaviour.message_block";
            if (props[block].IsPortal)                    return "blockopts.behaviour.portal";      
            if (props[block].IsTDoor)                     return "blockopts.behaviour.tdoor";
            if (props[block].oDoorBlock != Block.Invalid) return "blockopts.behaviour.odoor";
            if (props[block].IsDoor)                      return "blockopts.behaviour.door";
            return null;
        }
        
        static void ToggleBehaviour(Player p, BlockProps[] scope, BlockID block, string type, ref bool on) {
            string behaviour;
            // Check if this would make a block both a door and a portal for instance
            // If blocks have multiple behaviour, this would confuse users because only 1 behaviour works
            if (!on && (behaviour = CheckBehaviour(scope, block)) != null) {
                string name = BlockProps.ScopedName(scope, p, block);
                p.Message(Locale.Get("blockopts.already_behaviour", p), name, Locale.Get(type, p), Locale.Get(behaviour, p));
                return;
            }         
            Toggle(p, scope, block, type, ref on);
        }
        
        static void Toggle(Player p, BlockProps[] scope, BlockID block, string type, ref bool on) {
            on = !on;
            string name = BlockProps.ScopedName(scope, p, block);
            p.Message(Locale.Get("blockopts.toggle", p), name, Locale.Get(type, p), Locale.Get(on ? "blockopts.yes" : "blockopts.no", p));
        }
        
        static void SetAI(Player p, BlockProps[] scope, BlockID block, string msg) {
            AnimalAI ai = AnimalAI.None;
            if (!CommandParser.GetEnum(p, msg, "Animal AI", ref ai)) return;
            scope[block].AnimalAI = ai;
            
            string name = BlockProps.ScopedName(scope, p, block);
            p.Message(Locale.Get("blockopts.ai_set", p), name, ai);
        }
        
        static void SetDeathMsg(Player p, BlockProps[] scope, BlockID block, string msg) {
            string name = BlockProps.ScopedName(scope, p, block);
            if (msg.Length == 0) {
                scope[block].DeathMessage = null;
                p.Message(Locale.Get("blockopts.deathmsg_removed", p), name);
            } else {
                scope[block].DeathMessage = msg;
                p.Message(Locale.Get("blockopts.deathmsg_set", p), name, msg);
            }
        }
        
        static void SetStackId(Player p, BlockProps[] scope, BlockID block, string msg) {
            BlockID stackBlock;
            if (msg.Length == 0) {
                stackBlock = Block.Air;
            } else {
                if (!CommandParser.GetBlock(p, msg, out stackBlock)) return;
            }
            scope[block].StackBlock = stackBlock;
            
            string name = BlockProps.ScopedName(scope, p, block);
            if (stackBlock == Block.Air) {
                p.Message(Locale.Get("blockopts.stack_removed", p), name);
            } else {
                p.Message(Locale.Get("blockopts.stack_set", p),
                          name, BlockProps.ScopedName(scope, p, stackBlock));
            }
        }
        
        static void SetBlock(Player p, BlockProps[] scope, BlockID block,
                             string msg, string type, ref BlockID target) {
            string name = BlockProps.ScopedName(scope, p, block);
            if (msg.Length == 0) {
                target = Block.Invalid;
                p.Message(Locale.Get("blockopts.block_removed", p), name, Locale.Get(type, p));
            } else {
                BlockID other;
                if (!CommandParser.GetBlockIfAllowed(p, msg, "use", out other)) return;
                if (other == block) { p.Message(Locale.Get("blockopts.must_differ", p), Locale.Get(type, p)); return; }
                
                target = other;
                p.Message(Locale.Get("blockopts.block_set", p),
                          name, BlockProps.ScopedName(scope, p, other), Locale.Get(type, p));
            }
        }
    }
}
