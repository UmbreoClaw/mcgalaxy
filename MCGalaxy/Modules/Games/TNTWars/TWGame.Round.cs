/*
    Copyright 2011 MCForge
        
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
///////--|----------------------------------|--\\\\\\\
//////---|  TNT WARS - Coded by edh649      |---\\\\\\
/////----|                                  |----\\\\\
////-----|  Note: Double click on // to see |-----\\\\
///------|        them in the sidebar!!     |------\\\
//-------|__________________________________|-------\\
using System;
using System.Collections.Generic;
using System.Threading;
using MCGalaxy.Commands.World;
using MCGalaxy.Events;
using MCGalaxy.Events.LevelEvents;
using MCGalaxy.Events.PlayerEvents;
using MCGalaxy.Games;
using MCGalaxy.Network;
using BlockID = System.UInt16;

namespace MCGalaxy.Modules.Games.TW
{
    public partial class TWGame : RoundsGame 
    {    
        protected override void DoRound() {
            Player[] all = allPlayers.Items;
            foreach (Player p in all) 
            {
                Get(p).Reset(Config.Difficulty);
                PlayerActions.Respawn(p);
            }
            
            Red.Score = 0; Blue.Score = 0;
            UpdateAllStatus1();
            UpdateAllStatus2();
            
            //Announcing Etc.
            // TODO: tidy up
            string Gamemode = Locale.Get("tw.mode_ffa");
            if (Config.Mode == TWGameMode.TDM) Gamemode = Locale.Get("tw.mode_tdm");
            string difficulty = Locale.Get("tw.diff_normal");
            string HitsToDie = "2";
            string explosiontime = Locale.Get("tw.fuse_medium");
            string explosionsize = Locale.Get("tw.size_normal");
            switch (Config.Difficulty)
            {
                case TWDifficulty.Easy:
                    difficulty = Locale.Get("tw.diff_easy");
                    explosiontime = Locale.Get("tw.fuse_long");
                    break;

                case TWDifficulty.Normal:
                    difficulty = Locale.Get("tw.diff_normal");
                    break;

                case TWDifficulty.Hard:
                    HitsToDie = "1";
                    difficulty = Locale.Get("tw.diff_hard");
                    break;

                case TWDifficulty.Extreme:
                    HitsToDie = "1";
                    explosiontime = Locale.Get("tw.fuse_short");
                    explosionsize = Locale.Get("tw.size_big");
                    difficulty = Locale.Get("tw.diff_extreme");
                    break;
            }
            
            string teamkillling = Locale.Get("tw.disabled");
            if (cfg.TeamKills) teamkillling = Locale.Get("tw.enabled");
            Chat.MessageGlobal(string.Format(Locale.Get("tw.round_started"), Map.ColoredName, Gamemode,
                               difficulty, HitsToDie, explosiontime, explosionsize, teamkillling,
                               cfg.MaxActiveTnt, cfg.ScoreRequired));
            
            if (Config.Mode == TWGameMode.TDM) {
                Map.Message(Locale.Get("tw.team_chat_hint"));
            }
            
            UpdateBlockHandlers(); // TODO: Move to after GracePeriod?
            
            GracePeriod();
            RoundInProgress = true;
            MessageMap(CpeMessageType.Announcement, Locale.Get("tw.started_announce"));
            
            while (Running && RoundInProgress && !HasSomeoneWon()) {
                Thread.Sleep(250);
            }
        }
        
        bool HasSomeoneWon() {
            if (Config.Mode == TWGameMode.TDM) {
                return Red.Score >= cfg.ScoreRequired || Blue.Score >= cfg.ScoreRequired;
            }
            
            Player[] all = allPlayers.Items;
            foreach (Player p in all) {
                if (Get(p).Score >= cfg.ScoreRequired) return true;
            }
            return false;
        }
        
        void GracePeriod() {
            if (!cfg.GracePeriod) return;
            int duration = (int)cfg.GracePeriodTime.TotalSeconds;
            
            Map.Message(string.Format(Locale.Get("tw.grace_start"), duration));
            Map.Message(Locale.Get("tw.grace_no_build"));
            if (!Running) return;
            
            Map.Config.Buildable = false;
            Map.Config.Deletable = false;
            Map.UpdateBlockPermissions();
            DoCountdown(Locale.Get("games.seconds_left"), duration, 15);
            
            if (!Running) return;
            Map.Message(Locale.Get("tw.grace_over"));
            Map.Message(Locale.Get("tw.grace_place_tnt"));
            RestoreBuildPerms();
        }
        
        protected override bool SetMap(string map) {
            if (!base.SetMap(map)) return false;
            
            // TODO: Move to DoRound
            Map.Props[Block.TNT_Explosion].KillerBlock = false;            
            buildable = Map.Config.Buildable;
            deletable = Map.Config.Deletable;
            Map.SetPhysics(3);
            return true;
        }
        
        public override void EndRound() {
            if (!RoundInProgress) return;
            RoundInProgress = false;
            RestoreBuildPerms();
            
            Player[] all = allPlayers.Items;
            foreach (Player p in all) {
                PlayerActions.Respawn(p);
            }
            
            if (Config.Mode == TWGameMode.TDM) {
                if (Red.Score > Blue.Score) {
                    int amount = Red.Score - Blue.Score;
                    Map.Message(string.Format(Locale.Get("tw.team_won"), Red.ColoredName, amount));
                } else if (Blue.Score > Red.Score) {
                    int amount = Blue.Score - Red.Score;
                    Map.Message(string.Format(Locale.Get("tw.team_won"), Blue.ColoredName, amount));
                } else {
                    Map.Message(Locale.Get("games.round_tie"));
                }
            }
            
            Map.Message(Locale.Get("tw.top_player_scores"));
            PlayerAndScore[] top = SortedByScore();
            int count = Math.Min(top.Length, 3);
            
            for (int i = 0; i < count; i++) {
                Map.Message(FormatTopScore(top, i));
            }
            
            foreach (Player p in all) {
                p.Message(Locale.Get("tw.you_scored", p), Get(p).Score);
            }
        }
        
        bool buildable = true, deletable = true;
        void RestoreBuildPerms() {
            if (Map.Config.Buildable == buildable &&
                Map.Config.Deletable == deletable) return;
            
            Map.Config.Buildable = buildable;
            Map.Config.Deletable = deletable;
            Map.UpdateBlockPermissions();
        }
    }
}
