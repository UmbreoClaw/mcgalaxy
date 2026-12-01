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
using MCGalaxy.Eco;

namespace MCGalaxy.Modules.Awards
{
    public sealed class CmdAwardMod : Command2 
    {
        public override string name { get { return "AwardMod"; } }
        public override string type { get { return CommandTypes.Economy; } }
        public override LevelPermission defaultRank { get { return LevelPermission.Admin; } }
        static char[] awardArgs = new char[] { ':' };

        public override void Use(Player p, string message, CommandData data) {
            string[] args = message.SplitSpaces(2);
            if (args.Length < 2) { Help(p); return; }

            if (IsCreateAction(args[0])) {
                args = args[1].Split(awardArgs, 2);
                if (args.Length == 1) { 
                    p.Message(Locale.Get("awards.use_colon", p)); 
                    Help(p); return;
                }
                
                string award = args[0].Trim();
                string desc  = args[1].Trim();

                if (award.Contains(",")) { p.Message(Locale.Get("awards.no_commas", p)); return; }

                if (!AwardsList.Add(award, desc)) {
                    p.Message(Locale.Get("awards.already_exists", p)); return;
                } else {
                    Chat.MessageGlobal(Locale.Get("awards.added"), award, desc);
                    AwardsList.Save();
                }
            } else if (IsDeleteAction(args[0])) {
                if (!AwardsList.Remove(args[1])) {
                    p.Message(Locale.Get("awards.does_not_exist", p)); return;
                } else {
                    Chat.MessageGlobal(Locale.Get("awards.removed"), args[1]);
                    AwardsList.Save();
                }
            } else {
                Help(p);
            }
        }
        
        public override void Help(Player p) {
            p.Message(Locale.Get("awardmod.help1", p));
            p.Message(Locale.Get("awardmod.help2", p));
            p.Message(Locale.Get("awardmod.help3", p));
            p.Message(Locale.Get("awardmod.help4", p));
            p.Message(Locale.Get("awardmod.help5", p));
        }
    }
}
