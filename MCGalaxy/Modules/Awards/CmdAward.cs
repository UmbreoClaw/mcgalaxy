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
    public sealed class CmdAward : Command2 
    {
        public override string name { get { return "Award"; } }
        public override string type { get { return CommandTypes.Economy; } }
        public override LevelPermission defaultRank { get { return LevelPermission.Operator; } }
        
        public override void Use(Player p, string message, CommandData data) {
            bool take = false;
            if (message.CaselessStarts("give ")) {
                message = message.Substring(5);
            } else if (message.CaselessStarts("take ")) {
                message = message.Substring(5); take = true;
            }
                    
            string[] args = message.SplitSpaces(2);
            if (args.Length < 2) { Help(p); return; }
            
            string plName = PlayerInfo.FindMatchesPreferOnline(p, args[0]);
            if (plName == null) return;
            
            string award  = AwardsList.FindMatch(p, args[1]);
            if (award == null) { p.Message(Locale.Get("awards.use_awards_list", p)); return; }

            string displayName = p.FormatNick(plName);
            if (!take) {
                if (PlayerAwards.Give(plName, award)) {
                    Chat.MessageGlobal(Locale.Get("awards.was_awarded"), displayName, award);
                    PlayerAwards.Save();
                } else if (plName.CaselessEq(p.name)) {
                    p.Message(Locale.Get("awards.you_already_have", p));
                } else {
                    p.Message(Locale.Get("awards.already_has", p), displayName);
                }
            } else {
                if (PlayerAwards.Take(plName, award)) {
                    Chat.MessageGlobal(string.Format(Locale.Get("awards.award_removed"), displayName, Pronouns.GetFor(plName)[0].Object, award));
                    PlayerAwards.Save();
                } else if (plName.CaselessEq(p.name)) {
                    p.Message(Locale.Get("awards.you_did_not_have", p));
                } else {
                    p.Message(Locale.Get("awards.did_not_have", p), displayName);
                }
            }
        }
        
        public override void Help(Player p) {
            p.Message(Locale.Get("award.help1", p));
            p.Message(Locale.Get("award.help2", p));
            p.Message(Locale.Get("award.help3", p));
            p.Message(Locale.Get("award.help4", p));
        }
    }
}
