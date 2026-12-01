/*
    Copyright 2010 MCSharp team (Modified for use with MCZall/MCLawl/MCForge)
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
using System;
using MCGalaxy.Commands;
using MCGalaxy.Commands.Moderation;
using MCGalaxy.DB;
using MCGalaxy.Events;
using MCGalaxy.Tasks;

namespace MCGalaxy.Core {
    internal static class ModActionHandler {
        
        internal static void HandleModAction(ModAction action) {
            switch (action.Type) {
                    case ModActionType.Frozen: DoFreeze(action); break;
                    case ModActionType.Unfrozen: DoUnfreeze(action); break;
                    case ModActionType.Muted: DoMute(action); break;
                    case ModActionType.Unmuted: DoUnmute(action); break;
                    case ModActionType.Ban: DoBan(action); break;
                    case ModActionType.Unban: DoUnban(action); break;
                    case ModActionType.BanIP: DoBanIP(action); break;
                    case ModActionType.UnbanIP: DoUnbanIP(action); break;
                    case ModActionType.Warned: DoWarn(action); break;
                    case ModActionType.Rank: DoRank(action); break;
                    case ModActionType.Noted: DoNote(action); break;
                    case ModActionType.OpNoted: DoNote(action); break;
            }
        }
        
        static void LogAction(ModAction e, Player target, string action) {
            LogAction(e, target, action, action);
        }

        static void LogAction(ModAction e, Player target, string chatAction, string logAction) {
            // TODO should use per-player nick settings
            string targetNick = e.Actor.FormatNick(e.Target);

            if (e.Announce) {
                // TODO: Chat.MessageFrom if target is online?
                Player who = PlayerInfo.FindExact(e.Target);
                // TODO: who.SharesChatWith
                Chat.Message(ChatScope.Global, e.FormatMessage(targetNick, chatAction),
                             null, null, true);
            } else {
                Chat.Message(ChatScope.Perms, Locale.Get("core.modaction.to_ops") + e.FormatMessage(targetNick, chatAction),
            	             Chat.OpchatPerms, null, true);
            }

            logAction = Colors.StripUsed(logAction);
            string suffix = "";
            if (e.Duration.Ticks != 0) suffix = " &Sfor " + e.Duration.Shorten();

            Logger.Log(LogType.UserActivity, "{0} was {1} by {2}",
                       e.Target, logAction, e.Actor.name + suffix);
        }

        
        static void DoFreeze(ModAction e) {
            Player who = PlayerInfo.FindExact(e.Target);
            if (who != null) who.frozen = true;
            LogAction(e, who, Locale.Get("core.modaction.frozen"), "&bfrozen");

            Server.frozen.Update(e.Target, FormatModTaskData(e));
            ModerationTasks.FreezeCalcNextRun();
            Server.frozen.Save();
        }
        
        static void DoUnfreeze(ModAction e) {
            Player who = PlayerInfo.FindExact(e.Target);
            if (who != null) who.frozen = false;
            LogAction(e, who, Locale.Get("core.modaction.defrosted"), "&adefrosted");
            
            Server.frozen.Remove(e.Target);
            ModerationTasks.FreezeCalcNextRun();
            Server.frozen.Save();
        }
        
        
        static void DoMute(ModAction e) {
            Player who = PlayerInfo.FindExact(e.Target);
            if (who != null) who.muted = true;
            LogAction(e, who, Locale.Get("core.modaction.muted"), "&8muted");
            
            Server.muted.Update(e.Target, FormatModTaskData(e));
            ModerationTasks.MuteCalcNextRun();
            Server.muted.Save();
        }
        
        static void DoUnmute(ModAction e) {
            Player who = PlayerInfo.FindExact(e.Target);
            if (who != null) who.muted = false;
            LogAction(e, who, Locale.Get("core.modaction.unmuted"), "&aun-muted");
            
            Server.muted.Remove(e.Target);
            ModerationTasks.MuteCalcNextRun();
            Server.muted.Save();
        }
        
        
        static void DoBan(ModAction e) {
            Player who = PlayerInfo.FindExact(e.Target);
            LogAction(e, who, Locale.Get("core.modaction.banned"), "&8banned");
            
            if (e.Duration.Ticks != 0) {
                DateTime end = DateTime.UtcNow.Add(e.Duration);
                string data  = Ban.PackTempBanData(e.Reason, e.Actor.name, end);
                
                Server.tempBans.Update(e.Target, data);
                Server.tempBans.Save();

                if (who != null) who.Kick(string.Format(Locale.Get("core.tempban_kick", who), e.Duration.Shorten(true), e.ReasonSuffixed));
            } else {
                Ban.DeleteBan(e.Target);
                Ban.BanPlayer(e.Actor, e.Target, e.Reason, !e.Announce, e.TargetGroup.Name);
                ModActionCmd.ChangeRank(e.Target, e.targetGroup, Group.BannedRank, who);
                
                if (who != null) {
                    string msg = e.Reason.Length == 0 ? Server.Config.DefaultBanMessage : e.Reason;
                    who.Kick(string.Format(Locale.Get("core.ban_kick_chat"), e.Actor.ColoredName, msg),
                             string.Format(Locale.Get("core.ban_kick", who), e.Actor.ColoredName, msg));
                }
            }
        }
        
        static void DoUnban(ModAction e) {
            Player who = PlayerInfo.FindExact(e.Target);
            LogAction(e, who, Locale.Get("core.modaction.unbanned"), "&8unbanned");
            
            if (Server.tempBans.Remove(e.Target)) {
                Server.tempBans.Save();
            }
            if (!Group.BannedRank.Players.Contains(e.Target)) return;
            
            Ban.DeleteUnban(e.Target);
            Ban.UnbanPlayer(e.Actor, e.Target, e.Reason);
            ModActionCmd.ChangeRank(e.Target, Group.BannedRank, Group.DefaultRank, who, false);
            
            string ip = PlayerDB.FindIP(e.Target);
            if (ip != null && Server.bannedIP.Contains(ip)) {
                e.Actor.Message(Locale.Get("core.ip_still_banned", e.Actor), Pronouns.GetFor(e.Target)[0].Object);
            }
        }
        
        
        static void LogIPAction(ModAction e, string type) {
            ItemPerms perms = CommandExtraPerms.Find("WhoIs", 1);
            Chat.Message(ChatScope.Global, e.FormatMessage(Locale.Get("core.modaction.an_ip"), type), perms,
                         FilterNotItemPerms, true);
            Chat.Message(ChatScope.Global, e.FormatMessage(e.Target, type), perms,
                         Chat.FilterPerms, true);
        }
        
        static bool FilterNotItemPerms(Player pl, object arg) {
            return !Chat.FilterPerms(pl, arg);
        }
        
        static void DoBanIP(ModAction e) {
            LogIPAction(e, Locale.Get("core.modaction.ip_banned"));
            Logger.Log(LogType.UserActivity, "IP-BANNED: {0} by {1}.{2}", 
                       e.Target, e.Actor.name, e.ReasonSuffixed);
            Server.bannedIP.Update(e.Target, e.Reason);
            Server.bannedIP.Save();
        }
        
        static void DoUnbanIP(ModAction e) {
            LogIPAction(e, Locale.Get("core.modaction.ip_unbanned"));
            Logger.Log(LogType.UserActivity, "IP-UNBANNED: {0} by {1}.", 
                       e.Target, e.Actor.name);
            Server.bannedIP.Remove(e.Target);
            Server.bannedIP.Save();
        }

        
        static void DoWarn(ModAction e) {
            Player who = PlayerInfo.FindExact(e.Target);
            if (who != null) {
                LogAction(e, who, Locale.Get("core.modaction.warned"), "&ewarned");
                if (who.warn == 0) {
                    who.Message(Locale.Get("core.warn_two_left", who));
                } else if (who.warn == 1) {
                    who.Message(Locale.Get("core.warn_one_left", who));
                } else if (who.warn == 2) {
                    Chat.MessageGlobal(Locale.Get("core.warn_kicked"), who.ColoredName, e.Actor.ColoredName);
                    string chatMsg = string.Format(Locale.Get("core.warn_kick_chat"), e.Actor.ColoredName, e.Reason);
                    string kickMsg = string.Format(Locale.Get("core.warn_kick", who), e.Actor.ColoredName, e.Reason);
                    who.Kick(chatMsg, kickMsg);
                }
                who.warn++;
            } else {
                if (!Server.Config.LogNotes) {
                    e.Actor.Message(Locale.Get("core.notes_needed_warn", e.Actor)); return;
                }
                LogAction(e, who, Locale.Get("core.modaction.warned"), "&ewarned");
            }
        }
        
        
        static void DoRank(ModAction e) {
            Player who = PlayerInfo.FindExact(e.Target);
            Group newRank = (Group)e.Metadata;
            bool promoting = newRank.Permission >= e.TargetGroup.Permission;
            string chatAction = Locale.Get(promoting ? "modaction.promoted_to" : "modaction.demoted_to") + " " + newRank.ColoredName;
            string logAction  = (promoting ? "promoted to" : "demoted to") + " " + Colors.StripUsed(newRank.ColoredName);
            LogAction(e, who, chatAction, logAction);
            
            if (who != null && e.Announce) {
                who.Message(Locale.Get("rank.now_ranked", who), newRank.ColoredName);
            }
            if (Server.tempRanks.Remove(e.Target)) {
                ModerationTasks.TemprankCalcNextRun();
                Server.tempRanks.Save();
            }
            
            WriteRankInfo(e, newRank);
            if (e.Duration != TimeSpan.Zero) AddTempRank(e, newRank);
            ModActionCmd.ChangeRank(e.Target, e.TargetGroup, newRank, who);
        }
        
        static void WriteRankInfo(ModAction e, Group newRank) {
            string assigner = e.Actor.name;
            long time = DateTime.UtcNow.ToUnixTime();

            string line = e.Target + " " + assigner + " " + time + " " + newRank.Name
                + " " + e.TargetGroup.Name + " " + e.Reason.Replace(" ", "%20");
            Server.RankInfo.Append(line);
        }
        
        static void AddTempRank(ModAction e, Group newRank) {
            string data = FormatModTaskData(e) + " " + e.TargetGroup.Name + " " + newRank.Name;
            Server.tempRanks.Update(e.Target, data);
            ModerationTasks.TemprankCalcNextRun();
            Server.tempRanks.Save();
        }
        
        static string FormatModTaskData(ModAction e) {
            long assign  = DateTime.UtcNow.ToUnixTime();
            DateTime end = DateTime.MaxValue.AddYears(-1);
            
            if (e.Duration != TimeSpan.Zero) {
                try {
                    end = DateTime.UtcNow.Add(e.Duration);
                } catch (ArgumentOutOfRangeException) {
                    // user provided extreme expiry time, ignore it
                }
            }
            
            long expiry = end.ToUnixTime();
            string assigner = e.Actor.name;
            return assigner + " " + assign + " " + expiry;
        }

        static void DoNote(ModAction e) {
            if (!Server.Config.LogNotes) {
                e.Actor.Message(Locale.Get("notes.logging_required", e.Actor)); return;
            }

            // No null checking because LogAction who parameter isn't used
            Player who = PlayerInfo.FindExact(e.Target);
            LogAction(e, who, Locale.Get("core.modaction.noted"), "&egiven a note");
        }
    }
}
