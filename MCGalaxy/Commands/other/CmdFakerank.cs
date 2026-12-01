/*
    Copyright 2011 MCForge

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

namespace MCGalaxy.Commands.Misc {
    public sealed class CmdFakeRank : Command2 {
        public override string name { get { return "FakeRank"; } }
        public override string shortcut { get { return "frk"; } }
        public override string type { get { return CommandTypes.Other; } }
        public override LevelPermission defaultRank { get { return LevelPermission.Admin; } }
        
        public override void Use(Player p, string message, CommandData data) {
            string[] args = message.SplitSpaces();
            if (message.Length == 0 || args.Length < 2) { Help(p); return; }
            Player who = PlayerInfo.FindMatches(p, args[0]);
            Group newRank = Matcher.FindRanks(p, args[1]);
            if (who == null || newRank == null) return;
            
            if (!CheckRank(p, data, who, "fakerank", true)) return;
            DoFakerank(p, who, newRank);
        }

        internal static void DoFakerank(Player p, Player who, Group newRank) {            
            if (newRank.Permission == LevelPermission.Banned) {
                Chat.MessageGlobal(Locale.Get("fakerank.banned"), who.ColoredName);
            } else {
                string reason    = newRank.Permission >= who.Rank ? Server.Config.DefaultPromoteMessage : Server.Config.DefaultDemoteMessage;
                string format    = newRank.Permission >= who.Rank ? "fakerank.promoted" : "fakerank.demoted";
                string rankMsg   = string.Format(Locale.Get(format), who.ColoredName, newRank.ColoredName, reason);
                
                Chat.MessageGlobal(rankMsg);
                who.Message(Locale.Get("fakerank.now_ranked", who), newRank.ColoredName);
            }
            who.UpdateColor(newRank.Color);         
        }
        
        public override void Help(Player p) {
            p.Message(Locale.Get("fakerank.help1", p));
            p.Message(Locale.Get("fakerank.help2", p));
        }
    }
}
