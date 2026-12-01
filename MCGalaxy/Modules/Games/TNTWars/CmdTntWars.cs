/*
    Copyright 2010 MCSharp team (Modified for use with MCZall/MCLawl/MCForge)
    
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
using System.Collections.Generic;
using MCGalaxy.Commands;
using MCGalaxy.Commands.Fun;
using MCGalaxy.Games;
using MCGalaxy.Maths;
using BlockID = System.UInt16;

namespace MCGalaxy.Modules.Games.TW
{
    sealed class CmdTntWars : RoundsGameCmd 
    {
        public override string name { get { return "TntWars"; } }
        public override string shortcut { get { return "tw"; } }
        protected override RoundsGame Game { get { return TWGame.Instance; } }
        public override CommandPerm[] ExtraPerms {
            get { return new[] { new CommandPerm(LevelPermission.Operator, "can manage TNT wars") }; }
        }

        public override void Use(Player p, string message, CommandData data) {
            if (message.CaselessEq("scores")) {
                HandleScores(p);
            } else {
                base.Use(p, message, data);
            }
        }
        
        void HandleScores(Player p) {
            TWGame game = (TWGame)Game;
            if (!game.RoundInProgress) {
                p.Message(Locale.Get("tw.round_not_in_progress", p)); return;
            }
            
            PlayerAndScore[] top = game.SortedByScore();
            int count = Math.Min(top.Length, 5);
            
            p.Message(Locale.Get("tw.top_scores", p), count);
            for (int i = 0; i < count; i++) {
                p.Message(game.FormatTopScore(top, i));
            }
        }
        
        protected override void HandleSet(Player p, RoundsGame game_, string[] args) {
            TWGame game = (TWGame)game_;
            TWMapConfig cfg  = new TWMapConfig();
            TWConfig gameCfg = game.Config;
            
            LoadMapConfig(p, cfg);
            if (args.Length == 1) { Help(p, "set"); return; }
            if (args.Length == 2) { OutputStatus(p, gameCfg, cfg); return; }

            string prop = args[1], value = args[2];
            if (prop.CaselessEq("spawn")) {
                if (gameCfg.Mode == TWGameMode.FFA) {
                    p.Message(Locale.Get("tw.no_spawns_ffa", p)); return;
                }
                
                if (value.CaselessEq("red")) {
                    cfg.RedSpawn = (Vec3U16)p.Pos.FeetBlockCoords;
                    p.Message(Locale.Get("tw.set_red_spawn", p));
                } else if (value.CaselessEq("blue")) {
                    cfg.BlueSpawn = (Vec3U16)p.Pos.FeetBlockCoords;
                    p.Message(Locale.Get("tw.set_blue_spawn", p));
                } else {
                    Help(p, "team"); return;
                }
            } else if (prop.CaselessEq("tnt")) {
                int amount = 1;
                if (!CommandParser.GetInt(p, value, "TNT at a time", ref amount, 0)) return;
                cfg.MaxActiveTnt = amount;
                
                p.Message(Locale.Get("tw.max_tnt_now", p),
                               amount == 0 ? Locale.Get("tw.unlimited", p) : value);
            } else if (prop.CaselessEq("graceperiod")) {
                SetBool(p, ref cfg.GracePeriod, value, Locale.Get("tw.grace_period", p));
            } else if (prop.CaselessEq("gracetime")) {
                TimeSpan time = default(TimeSpan);
                if (!CommandParser.GetTimespan(p, value, ref time, "set grace time to", "s")) return;
                cfg.GracePeriodTime = time;
                
                p.Message(Locale.Get("tw.grace_time_now", p), time.Shorten(true, true));
            } else if (prop.CaselessEq("gamemode")) {
                if (value.CaselessEq("tdm")) {
                    if (gameCfg.Mode == TWGameMode.FFA) {
                        if (p.level != game.Map) { p.Message(Locale.Get("tw.mode_changed_tdm", p)); }
                        game.ModeTDM();
                    } else {
                        p.Message(Locale.Get("tw.mode_already_tdm", p)); return;
                    }
                } else if (value.CaselessEq("ffa")) {
                    if (gameCfg.Mode == TWGameMode.TDM) {
                        if (p.level != game.Map) { p.Message(Locale.Get("tw.mode_changed_ffa", p)); }
                        game.ModeFFA();
                    } else {
                        p.Message(Locale.Get("tw.mode_already_ffa", p)); return;
                    }
                } else {
                    Help(p, "other"); return;
                }
            } else if (prop.CaselessEq("difficulty")) {
                TWDifficulty diff = TWDifficulty.Easy;
                if (!CommandParser.GetEnum(p, value, "Difficulty", ref diff)) return;
                SetDifficulty(game, diff, p);
            } else if (prop.CaselessEq("score")) {
                if (args.Length < 4) { Help(p, "score"); return; }
                if (!HandleSetScore(p, cfg, args)) return;
            } else if (prop.CaselessEq("balanceteams")) {
                SetBool(p, ref cfg.BalanceTeams, value, Locale.Get("tw.team_balancing", p));
            } else if (prop.CaselessEq("teamkill")) {
                SetBool(p, ref cfg.TeamKills, value, Locale.Get("tw.team_killing", p));
            } else if (prop.CaselessEq("zone")) {
                if (args.Length < 4) { Help(p, "zone"); return; }
                
                if (value.CaselessEq("notnt")) {
                    if (!HandleZone(p, game, true, args)) return;
                } else if (value.CaselessEq("nodestroy")) {
                    if (!HandleZone(p, game, false, args)) return;
                } else {
                    Help(p, "zone"); return;
                }
            } else {
                OutputStatus(p, gameCfg, cfg); return;
            }
            SaveMapConfig(p, cfg);
        }
        
        static void OutputStatus(Player p, TWConfig gameCfg, TWMapConfig cfg) {
            p.Message(Locale.Get("tw.status_mode", p),
                           gameCfg.Mode, gameCfg.Difficulty);
            p.Message(Locale.Get("tw.status_tnt", p),
                           cfg.MaxActiveTnt == 0 ? Locale.Get("tw.unlimited", p) : cfg.MaxActiveTnt.ToString());
            p.Message(Locale.Get("tw.status_grace", p),
                           GetBool(p, cfg.GracePeriod), cfg.GracePeriodTime);
            p.Message(Locale.Get("tw.status_teams", p),
                           GetBool(p, cfg.BalanceTeams), GetBool(p, cfg.TeamKills));
            p.Message(Locale.Get("tw.status_score", p),
                           cfg.ScoreRequired, cfg.ScorePerKill);
            p.Message(Locale.Get("tw.status_streaks", p),
                           GetBool(p, cfg.Streaks), GetBool(p, cfg.MultiKillBonus != 0));
            p.Message(Locale.Get("tw.status_assists", p),
                           GetBool(p, cfg.AssistScore > 0), cfg.AssistScore);
        }
        
        static string GetBool(Player p, bool value) { return value ? Locale.Get("mapinfo.blockdb_enabled", p) : Locale.Get("mapinfo.blockdb_disabled", p); }
        
        bool HandleSetScore(Player p, TWMapConfig cfg, string[] args) {
            string opt = args[2], value = args[3];            
            if (opt.CaselessEq("required")) {
                int score = 1;
                if (!CommandParser.GetInt(p, value, "Points", ref score, 0)) return false;
                cfg.ScoreRequired = score;
                
                p.Message(Locale.Get("tw.score_required_now", p), score);
            } else if (opt.CaselessEq("streaks")) {
                SetBool(p, ref cfg.Streaks, value, Locale.Get("tw.streaks", p));
            } else if (opt.CaselessEq("multi")) {
                int multi = 1;
                if (!CommandParser.GetInt(p, value, "Points", ref multi, 0)) return false;
                cfg.MultiKillBonus = multi;
                
                if (multi == 0) {
                    p.Message(Locale.Get("tw.multikill_disabled", p));
                } else {
                    p.Message(Locale.Get("tw.multikill_now", p), multi);
                }
            } else if (opt.CaselessEq("kill")) {
                int kill = 1;
                if (!CommandParser.GetInt(p, value, "Points", ref kill, 0)) return false;
                cfg.ScorePerKill = kill;
                
                p.Message(Locale.Get("tw.kill_score_now", p), kill);
            } else if (opt.CaselessEq("assist")) {
                int assist = 1;
                if (!CommandParser.GetInt(p, value, "Points", ref assist, 0)) return false;
                cfg.AssistScore = assist;
                
                if (assist == 0) {
                    p.Message(Locale.Get("tw.assist_disabled", p));
                } else {
                    p.Message(Locale.Get("tw.assist_score_now", p), assist);
                }
            } else {
                return false;
            }
            return true;
        }
        
        bool HandleZone(Player p, TWGame game, bool noTntZone, string[] args) {
            string type = noTntZone ? Locale.Get("tw.zone_type_notnt", p) : Locale.Get("tw.zone_type_nodestroy", p);
            List<TWGame.TWZone> zones = noTntZone ? game.tntFreeZones : game.tntImmuneZones;
            string opt = args[3];
            
            if (IsCreateAction(opt)) {
                p.Message(Locale.Get("tw.zone_place_create", p), type);
                p.MakeSelection(2, zones, AddZoneCallback);
            } else if (IsDeleteAction(opt)) {
                if (args.Length > 4 && args[4].CaselessEq("all")) {
                    zones.Clear();
                    p.Message(Locale.Get("tw.zone_deleted_all", p), type);
                } else {
                    p.Message(Locale.Get("tw.zone_place_delete", p), type);
                    p.MakeSelection(1, zones, DeleteZoneCallback);
                }
            } else if (opt.CaselessEq("check")) {
                p.Message(Locale.Get("tw.zone_place_check", p), type);
                p.MakeSelection(1, zones, CheckZoneCallback);
            } else {
                return false;
            }
            return true;
        }
        
        static bool AddZoneCallback(Player p, Vec3S32[] marks, object state, BlockID block) {
            Vec3U16 p1 = (Vec3U16)marks[0], p2 = (Vec3U16)marks[1];
            TWGame.TWZone zn = new TWGame.TWZone(p1, p2);

            List<TWGame.TWZone> zones = (List<TWGame.TWZone>)state;
            zones.Add(zn);
            p.Message(Locale.Get("tw.zone_added", p));
            return false;
        }
        
        static bool DeleteZoneCallback(Player p, Vec3S32[] marks, object state, BlockID block) {
            ushort x = (ushort)marks[0].X, y = (ushort)marks[0].Y, z = (ushort)marks[0].Z;
            List<TWGame.TWZone> zones = (List<TWGame.TWZone>)state;
            bool any = false;
            
            for (int i = zones.Count - 1; i >= 0; i--) {
                TWGame.TWZone zn = zones[i];
                if (x >= zn.MinX && x <= zn.MaxX && y >= zn.MinY && y <= zn.MaxY && z >= zn.MinZ && z <= zn.MaxZ) {
                    zones.RemoveAt(i);
                    p.Message(Locale.Get("tw.zone_deleted", p));
                    any = true;
                }
            }
            
            if (!any) p.Message(Locale.Get("tw.zone_none", p));
            return false;
        }
        
        static bool CheckZoneCallback(Player p, Vec3S32[] marks, object state, BlockID block) {
            ushort x = (ushort)marks[0].X, y = (ushort)marks[0].Y, z = (ushort)marks[0].Z;
            
            List<TWGame.TWZone> zones = (List<TWGame.TWZone>)state;
            TWGame game = TWGame.Instance;
            if (zones == game.tntFreeZones) {
                if (game.InZone(x, y, z, zones)) {
                    p.Message(Locale.Get("tw.zone_in_notnt", p));
                } else {
                    p.Message(Locale.Get("tw.zone_not_in_notnt", p));
                }
            } else if (zones == game.tntImmuneZones) {
                if (game.InZone(x, y, z, zones)) {
                    p.Message(Locale.Get("tw.zone_in_nodestroy", p));
                } else {
                    p.Message(Locale.Get("tw.zone_not_in_nodestroy", p));
                }
            }
            return false;
        }
        
        static void SetDifficulty(TWGame game, TWDifficulty diff, Player p) {
            if (p.level != game.Map)
                p.Message(Locale.Get("tw.difficulty_changed", p), diff);
            game.SetDifficulty(diff);
        }
        
        static void SetBool(Player p, ref bool target, string opt, string name) {
            if (!CommandParser.GetBool(p, opt, ref target)) return;
            p.Message(Locale.Get("tw.setting_now", p), name, GetBool(p, target));
        }
        
        
        public override void Help(Player p, string message) {
            if (message.CaselessEq("set")) {
                p.Message(Locale.Get("tw.help_set1", p));
                p.Message(Locale.Get("tw.help_set2", p));
                p.Message(Locale.Get("tw.help_set3", p));
                p.Message(Locale.Get("tw.help_set4", p));
                p.Message(Locale.Get("tw.help_set5", p));
            } else if (message.CaselessEq("team")) {
                p.Message(Locale.Get("tw.help_team1", p));
                p.Message(Locale.Get("tw.help_team2", p));
                p.Message(Locale.Get("tw.help_team3", p));
            } else if (message.CaselessEq("score")) {
                p.Message(Locale.Get("tw.help_score1", p));
                p.Message(Locale.Get("tw.help_score2", p));
                p.Message(Locale.Get("tw.help_score3", p));
                p.Message(Locale.Get("tw.help_score4", p));
                p.Message(Locale.Get("tw.help_score5", p));
            } else if (message.CaselessEq("zone")) {
                // TODO: improve this massively
                p.Message(Locale.Get("tw.help_zone1", p));
                p.Message(Locale.Get("tw.help_zone2", p));
                p.Message(Locale.Get("tw.help_zone3", p));
                p.Message(Locale.Get("tw.help_zone4", p));
                p.Message(Locale.Get("tw.help_zone5", p));
            } else if (message.CaselessEq("other")) {
                p.Message(Locale.Get("tw.help_other1", p));
                p.Message(Locale.Get("tw.help_other2", p));
                p.Message(Locale.Get("tw.help_other3", p));
                p.Message(Locale.Get("tw.help_other4", p));
                p.Message(Locale.Get("tw.help_other5", p));
            } else {
                base.Help(p, message);
            }
        }
        
        public override void Help(Player p) {
            p.Message(Locale.Get("tw.help1", p));
            p.Message(Locale.Get("tw.help2", p));
            p.Message(Locale.Get("tw.help3", p));
            p.Message(Locale.Get("tw.help4", p));
            p.Message(Locale.Get("tw.help5", p));
            p.Message(Locale.Get("tw.help6", p));
            p.Message(Locale.Get("tw.help7", p));
            p.Message(Locale.Get("tw.help8", p));
        }
    }
}
