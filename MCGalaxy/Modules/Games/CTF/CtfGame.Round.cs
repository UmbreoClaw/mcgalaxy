/*
    Copyright 2011 MCForge
    
    Written by fenderrock87
    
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
using System.Threading;
using MCGalaxy.Games;
using MCGalaxy.Maths;
using MCGalaxy.SQL;
using BlockID = System.UInt16;

namespace MCGalaxy.Modules.Games.CTF
{    
    public partial class CTFGame : RoundsGame 
    {   
        protected override void DoRound() {
            if (!Running) return;
            
            RoundInProgress = true;
            while (Running && RoundInProgress && !HasSomeoneWon()) 
            {
                Tick();
                Thread.Sleep(Config.CollisionsCheckInterval);
            }
        }
              
        bool HasSomeoneWon() {
            return Blue.Captures >= cfg.RoundPoints || Red.Captures >= cfg.RoundPoints;
        }
        
        void Tick() {
            int dist = (int)(Config.TagDistance * 32);
            Player[] online = PlayerInfo.Online.Items;
            
            foreach (Player p in online) 
            {
                if (p.level != Map) continue;
                CtfTeam team = TeamOf(p);
                CtfData data = Get(p);
                
                // Draw flag above player head
                if (data.HasFlag) DrawPlayerFlag(p, data);
                
                if (team == null || data.TagCooldown)   continue;
                if (!OnOwnTeamSide(p.Pos.BlockZ, team)) continue;
                CtfTeam opposing = Opposing(team);
                
                Player[] opponents = opposing.Members.Items;
                foreach (Player other in opponents) 
                {
                    if (!InRange(p, other, dist)) continue;
                    CtfData otherData = Get(other);

                    otherData.TagCooldown = true;
                    other.Message(Locale.Get("ctf.tagged_you", other), p.ColoredName);
                    PlayerActions.Respawn(other);
                    
                    if (otherData.HasFlag) DropFlag(p, opposing);
                    data.Points += cfg.Tag_PointsGained;
                    otherData.Points -= cfg.Tag_PointsLost;
                    data.Tags++;
                    otherData.TagCooldown = false;
                }
            }
        }
        
        void ResetPlayerFlag(Player p, CtfData data) {
            Vec3S32 last = data.LastHeadPos;
            ushort x = (ushort)last.X, y = (ushort)last.Y, z = (ushort)last.Z;
            
            data.LastHeadPos = default(Vec3S32);            
            Map.BroadcastRevert(x, y, z);
        }
        
        void DrawPlayerFlag(Player p, CtfData data) {
            Vec3S32 coords = p.Pos.BlockCoords; coords.Y += 3;
            if (coords == data.LastHeadPos) return;         
            ResetPlayerFlag(p, data);
            
            data.LastHeadPos = coords;
            ushort x = (ushort)coords.X, y = (ushort)coords.Y, z = (ushort)coords.Z;
            CtfTeam opposing = Opposing(TeamOf(p));
            Map.BroadcastChange(x, y, z, opposing.FlagBlock);
        }
        
        public override void EndRound() {
            if (!RoundInProgress) return;
            RoundInProgress = false;
            
            if (Blue.Captures > Red.Captures) {
                Map.Message(string.Format(Locale.Get("ctf.team_won"), Blue.ColoredName));
            } else if (Red.Captures > Blue.Captures) {
                Map.Message(string.Format(Locale.Get("ctf.team_won"), Red.ColoredName));
            } else {
                Map.Message(Locale.Get("games.round_tie"));
            }
            
            Blue.Captures = 0;
            Red.Captures = 0;
            ResetFlagsState();

            Map.Message(Locale.Get("ctf.next_round"));
        }
        
        
        /// <summary> Called when the given player takes the opposing team's flag. </summary>
        void TakeFlag(Player p, CtfTeam team) {
            CtfTeam opposing = Opposing(team);
            Map.Message(string.Format(Locale.Get("ctf.took_flag"), team.Color + p.DisplayName, opposing.ColoredName));
            
            CtfData data = Get(p);
            data.HasFlag = true;
            DrawPlayerFlag(p, data);
        }
        
        /// <summary> Called when the given player, while holding opposing team's flag, clicks on their own flag. </summary>
        void ReturnFlag(Player p, CtfTeam team) {
            Vec3U16 flagPos = team.FlagPos;
            p.RevertBlock(flagPos.X, flagPos.Y, flagPos.Z);
            
            CtfData data = Get(p);
            if (data.HasFlag) {
                Map.Message(string.Format(Locale.Get("ctf.returned_flag"), team.Color + p.DisplayName));
                data.HasFlag = false;
                ResetPlayerFlag(p, data);
                
                data.Points += cfg.Capture_PointsGained;
                data.Captures++;
                team.Captures++;
                
                CtfTeam opposing = Opposing(team);
                opposing.RespawnFlag(Map);
            } else {
                p.Message(Locale.Get("ctf.own_flag", p));
            }
        }

        /// <summary> Called when the given player drops the opposing team's flag. </summary>
        void DropFlag(Player p, CtfTeam team) {
            CtfData data = Get(p);
            if (!data.HasFlag) return;
            
            data.HasFlag = false;
            ResetPlayerFlag(p, data);
            
            Map.Message(string.Format(Locale.Get("ctf.dropped_flag"), team.Color + p.DisplayName));
            data.Points -= cfg.Capture_PointsLost;
            
            CtfTeam opposing = Opposing(team);
            opposing.RespawnFlag(Map);
        }
    }
}
