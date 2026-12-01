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
 
namespace MCGalaxy.Modules.Relay 
{
    public abstract class BotControllersCmd : Command2 
    {
        public override string type { get { return CommandTypes.Moderation; } }
        public override LevelPermission defaultRank { get { return LevelPermission.Admin; } }
        protected abstract RelayBot Bot { get; }

        public override void Use(Player p, string message, CommandData data) {
            if (message.Length == 0) { Help(p); return; }
            string[] parts = message.SplitSpaces();
            RelayBot bot   = Bot;
            
            string cmd = parts[0].ToLower();
            string arg = parts.Length > 1 ? parts[1] : "";
            
            switch (cmd) {
                case "reload":
                    bot.LoadControllers();
                    p.Message(Locale.Get("relay.controllers_reloaded", p), bot.RelayName);
                    break;
                    
                case "add":
                    if (arg.Length == 0) { p.Message(Locale.Get("relay.need_name_add", p)); return; }
                    
                    if (!bot.Controllers.Add(arg)) {
                        p.Message(Locale.Get("relay.controller_already", p), arg, bot.RelayName);
                    } else {
                        bot.Controllers.Save();
                        p.Message(Locale.Get("relay.controller_added", p), arg, bot.RelayName);
                    }
                    break;
                    
                case "remove":
                    if (arg.Length == 0) { p.Message(Locale.Get("relay.need_name_remove", p)); return; }
                    
                    if (!bot.Controllers.Remove(arg)) {
                        p.Message(Locale.Get("relay.controller_not_in", p), arg, bot.RelayName);
                    } else {
                        bot.Controllers.Save();
                        p.Message(Locale.Get("relay.controller_removed", p), arg, bot.RelayName);
                    }
                    break;
                    
                case "list":
                    bot.Controllers.OutputPlain(p, bot.RelayName + " controllers", 
                                                name + " list", arg);
                    break;
                    
                case "rank":
                    if (arg.Length == 0) {
                        p.Message(Locale.Get("relay.controllers_rank", p), bot.RelayName,
                                  Group.GetColoredName(Server.Config.IRCControllerRank));
                        return;
                    }
                    
                    Group grp = Matcher.FindRanks(p, arg);
                    if (grp == null) return;
                    if (Server.Config.IRCControllerRank > data.Rank) {
                        p.Message(Locale.Get("relay.cannot_change_rank", p), bot.RelayName); return;
                    }
                    if (grp.Permission > data.Rank) {
                        p.Message(Locale.Get("relay.cannot_set_rank_higher", p), bot.RelayName); return;
                    }
                    
                    Server.Config.IRCControllerRank = grp.Permission;
                    SrvProperties.Save();
                    p.Message(Locale.Get("relay.rank_set", p), bot.RelayName, grp.ColoredName);
                    break;
                    
                default:
                    Help(p); break;
            }
        }      
        
        public override void Help(Player p) {
            string cmd   = name;
            string relay = Bot.RelayName;
            
            p.Message(Locale.Get("relaycontrollers.help1", p), cmd);
            p.Message(Locale.Get("relaycontrollers.help2", p), relay);
            p.Message(Locale.Get("relaycontrollers.help3", p), cmd);
            p.Message(Locale.Get("relaycontrollers.help4", p), relay);
            p.Message(Locale.Get("relaycontrollers.help5", p), cmd);
            p.Message(Locale.Get("relaycontrollers.help6", p), relay);
        }
    }
}
