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
using System;
using MCGalaxy.Games;
using MCGalaxy.Eco;

namespace MCGalaxy.Modules.Games.ZS
{
    sealed class CmdHuman : Command2 
    {
        public override string name { get { return "Human"; } }
        public override string type { get { return CommandTypes.Moderation; } }
        public override bool SuperUseable { get { return false; } }
        
        public override void Use(Player p, string message, CommandData data_) {
            ZSData data = ZSGame.Get(p);
            if (data.PledgeSurvive) {
                p.Message(Locale.Get("zs.human.cannot_unpledge", p)); return;
            }
            if (ZSGame.IsInfected(p)) {
                p.Message(Locale.Get("zs.human.infected", p)); return;
            }
            
            if (Economy.Enabled && p.money < 5) {
                p.Message(Locale.Get("zs.human.need_money", p), Server.Config.Currency); return;
            }
            if (!ZSGame.Instance.RoundInProgress) {
                p.Message(Locale.Get("zs.human.no_round", p)); return;
            }
            
            TimeSpan delta = ZSGame.Instance.RoundEnd - DateTime.UtcNow;
            if (delta < TimeSpan.FromMinutes(3)) {
                p.Message(Locale.Get("zs.human.too_late", p)); return;
            }

            data.PledgeSurvive = true;
            ZSGame.Instance.Map
                .Message(string.Format(Locale.Get("zs.human.pledged"), p.ColoredName, p.pronouns.Subject));
        }
        
        public override void Help(Player p) {
            p.Message(Locale.Get("zs.human.help1", p));
            p.Message(Locale.Get("zs.human.help2", p), Server.Config.Currency);
            p.Message(Locale.Get("zs.human.help3", p), Server.Config.Currency);
        }
    }
}
