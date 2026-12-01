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
using System;

namespace MCGalaxy.Modules.Warps
{
    sealed class CmdWaypoint : WarpCommand 
    {
        public override string name { get { return "Waypoint"; } }
        public override string shortcut { get { return "wp"; } }
        public override LevelPermission defaultRank { get { return LevelPermission.Builder; } }
                
        public override void Use(Player p, string message, CommandData data) {            
            if (!p.Extras.Contains("MCG_WAYPOINTS")) {
                p.Extras["MCG_WAYPOINTS"] = LoadList(Paths.WAYPOINTS_DIR + p.name + ".save");
            } 
            
            // TODO: Better thread safety
            WarpList waypoints = (WarpList)p.Extras["MCG_WAYPOINTS"];
            UseCore(p, message, data, waypoints, "Waypoint");
        }

        public override void Help(Player p) {
            p.Message(Locale.Get("waypoint.help1", p));
            p.Message(Locale.Get("waypoint.help2", p));
            p.Message(Locale.Get("waypoint.help3", p));
            p.Message(Locale.Get("waypoint.help4", p));
            p.Message(Locale.Get("waypoint.help5", p));
            p.Message(Locale.Get("waypoint.help6", p));
        }
    }
}
