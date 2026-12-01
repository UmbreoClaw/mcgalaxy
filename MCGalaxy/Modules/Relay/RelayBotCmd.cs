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
using MCGalaxy.Commands;
 
namespace MCGalaxy.Modules.Relay 
{
    public abstract class RelayBotCmd : Command2 
    {
        public override string type { get { return CommandTypes.Moderation; } }
        public override LevelPermission defaultRank { get { return LevelPermission.Admin; } }
        protected abstract RelayBot Bot { get; }
        
        public override void Use(Player p, string message, CommandData data) {
            RelayBot bot = Bot;
            
            if (message.CaselessEq("reset") || message.CaselessEq("reconnect")) {
                if (!bot.Enabled) { p.Message(Locale.Get("relay.not_enabled", p), bot.RelayName); }
                bot.Reset();
            } else if (message.CaselessEq("connect")) {
                string err = bot.Connect();
                if (err != null) p.Message(Locale.Get("relay.bot_error", p), bot.RelayName, err);
            } else if (message.CaselessEq("disconnect")) {
                bot.Disconnect("Disconnecting IRC bot");
            } else {
                Help(p);
            }
        }
        
        public override void Help(Player p) {
            string cmd   = name;
            string relay = Bot.RelayName;
            
            p.Message(Locale.Get("relaybot.help1", p), cmd);
            p.Message(Locale.Get("relaybot.help2", p), relay);
            p.Message(Locale.Get("relaybot.help3", p), cmd);
            p.Message(Locale.Get("relaybot.help4", p), relay);
            p.Message(Locale.Get("relaybot.help5", p), cmd);
            p.Message(Locale.Get("relaybot.help6", p), relay);
        }
    }
}
