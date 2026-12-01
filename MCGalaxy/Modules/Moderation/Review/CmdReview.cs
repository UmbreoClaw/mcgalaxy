/*
    Written by BeMacized
    Assisted by RedNoodle
    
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
using MCGalaxy.Events.PlayerEvents;

namespace MCGalaxy.Modules.Moderation.Review
{
    class CmdReview : Command2 
    {
        public override string name { get { return "Review"; } }
        public override string shortcut { get { return "rvw"; } }
        public override string type { get { return CommandTypes.Moderation; } }
        public override CommandPerm[] ExtraPerms {
            get { return new[] {
                    new CommandPerm(LevelPermission.Operator, "can see the review queue"),
                    new CommandPerm(LevelPermission.Operator, "can teleport to next in review queue"),
                    new CommandPerm(LevelPermission.Operator, "can clear the review queue"),
                }; }
        }

        public override void Use(Player p, string message, CommandData data) {
            if (message.Length == 0 || message.CaselessEq("enter")) {
                HandleEnter(p, data);
            } else if (IsListAction(message)) {
                HandleView(p, data);
            } else if (message.CaselessEq("leave")) {
                HandleLeave(p);
            } else if (message.CaselessEq("next")) {
                HandleNext(p, data);
            } else if (message.CaselessEq("clear")) {
                HandleClear(p, data); 
            } else {
                Help(p);
            }
        }
        
        void HandleEnter(Player p, CommandData data) {
            if (p.IsSuper) { p.Message(Locale.Get("review.super_cannot_enter", p), p.SuperName); return; }
            TimeSpan delta = p.NextReviewTime - DateTime.UtcNow;
            
            if (delta.TotalSeconds >= 0) {
                p.Message(Locale.Get("review.must_wait", p),
                          delta.Shorten(true, true));
                return;
            }
            
            if (Server.reviewlist.Contains(p.name)) {
                p.Message(Locale.Get("review.already_in_queue", p)); return;
            }
     
            ItemPerms nextPerms = CommandExtraPerms.Find("Review", 2);
            bool anyStaff       = false;
            
            foreach (Player pl in PlayerInfo.GetOnlineCanSee(p, data.Rank)) 
            {
                if (nextPerms.UsableBy(pl)) {
                    anyStaff = true; break;
                }
            }
            
            Server.reviewlist.Add(p.name);
            int pos = Server.reviewlist.IndexOf(p.name) + 1;
            p.Message(Locale.Get("review.entered", p), pos);
            
            string msg = anyStaff ? 
                Locale.Get("review.staff_notified", p) :
                Locale.Get("review.no_staff", p);
            p.Message(msg);
            
            Chat.MessageFrom(ChatScope.Perms, p, 
                             string.Format(Locale.Get("review.requested"), pos), nextPerms, null, true);
            
            p.NextReviewTime = DateTime.UtcNow.Add(Server.Config.ReviewCooldown);
        }

        void HandleView(Player p, CommandData data) {
            if (!CheckExtraPerm(p, data, 1)) return;

            List<string> inQueue = Server.reviewlist.All();
            if (inQueue.Count == 0) {
                p.Message(Locale.Get("review.queue_empty", p)); return;
            }
            
            p.Message(Locale.Get("review.queue_header", p));
            int pos = 1;
            foreach (string name in inQueue) 
            {
                Group grp = PlayerInfo.GetGroup(name);
                p.Message(Locale.Get("review.queue_entry", p), pos, name, grp.ColoredName);
                pos++;
            }
        }
        
        void HandleLeave(Player p) {
            if (Server.reviewlist.Remove(p.name)) {
                AnnounceQueueChanged();
                p.Message(Locale.Get("review.left", p));
            } else {
                p.Message(Locale.Get("review.not_in_queue", p));
            }
        }
        
        void HandleNext(Player p, CommandData data) {
            if (p.IsSuper) { p.Message(Locale.Get("review.super_cannot_answer", p), p.SuperName); return; }
            if (!CheckExtraPerm(p, data, 2)) return;

            string user = Server.reviewlist.GetAt(0);
            if (user == null) {
                p.Message(Locale.Get("review.queue_empty", p)); return;
            }
            
            Player target = PlayerInfo.FindExact(user);
            Server.reviewlist.Remove(user);
            
            if (target == null) {
                p.Message(Locale.Get("review.player_offline", p), user);
                return;
            }
            
            Command.Find("TP").Use(p, target.name, data);
            p.Message(Locale.Get("review.teleported", p), p.FormatNick(target));
            target.Message(Locale.Get("review.answered", target), target.FormatNick(p));
            AnnounceQueueChanged();
        }
        
        void HandleClear(Player p, CommandData data) {
            if (!CheckExtraPerm(p, data, 3)) return;
            Server.reviewlist.Clear();
            p.Message(Locale.Get("review.cleared", p));
        }
        
        static void AnnounceQueueChanged() {
            List<string> inQueue = Server.reviewlist.All();
            int pos = 1;
            
            foreach (string name in inQueue) 
            {
                Player who = PlayerInfo.FindExact(name);
                if (who == null) continue;
                
                who.Message(Locale.Get("review.queue_changed", who), pos);
                pos++;
            }
        }
        
        public override void Help(Player p) {
            p.Message(Locale.Get("review.help1", p));
            p.Message(Locale.Get("review.help2", p));
        }
    }
}
