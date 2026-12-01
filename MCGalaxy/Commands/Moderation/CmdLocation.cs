/*
    Copyright 2015-2024 MCGalaxy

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
using System.Net;
using MCGalaxy.Config;
using MCGalaxy.Network;
using MCGalaxy.Util;

namespace MCGalaxy.Commands.Moderation {
    public class CmdLocation : Command2 {
        public override string name { get { return "Location"; } }
        public override string shortcut { get { return "GeoIP"; } }
        public override string type { get { return CommandTypes.Moderation; } }
        public override LevelPermission defaultRank { get { return LevelPermission.Admin; } }
        public override CommandPerm[] ExtraPerms {
            get { return new[] { new CommandPerm(LevelPermission.Admin, "can see state/province") }; }
        }
        
        public override void Use(Player p, string message, CommandData data) {
            if (message.Length == 0) {
                if (p.IsSuper) { SuperRequiresArgs(p, "player name or IP"); return; }
                message = p.name;
            }
            
            string name, ip = ModActionCmd.FindIP(p, message, "Location", out name);
            if (ip == null) return;
            
            if (IPUtil.IsPrivate(IPAddress.Parse(ip))) {
                p.Message(Locale.Get("cmd.location.msg1", p)); return;
            }

            string json;
            try {
                WebRequest req  = HttpUtil.CreateRequest("http://ipinfo.io/" + ip + "/geo");
                WebResponse res = req.GetResponse();
                json = HttpUtil.GetResponseText(res);
            } catch (Exception ex) {
                HttpUtil.DisposeErrorResponse(ex);
                throw;
            }
            
            JsonReader reader = new JsonReader(json);
            JsonObject obj    = (JsonObject)reader.Parse();
            if (obj == null) { p.Message(Locale.Get("cmd.location.msg2", p)); return; }
            
            object region = null, country = null;
            obj.TryGetValue("region",   out region);
            obj.TryGetValue("country", out country);
            string fullName = CountryUtils.GetName(country.ToString());
            if (fullName != null) country = fullName;
            
            string format = HasExtraPerm(p, data.Rank, 1) ? "cmd.location.traces_full" : "cmd.location.traces";
            string nick   = name == null ? ip : string.Format(Locale.Get("cmd.location.ip_of", p), p.FormatNick(name));
            p.Message(Locale.Get(format, p), nick, region, country);
        }
        
        public override void Help(Player p) {
            p.Message(Locale.Get("cmd.location.help1", p));
            p.Message(Locale.Get("cmd.location.help2", p));
        }
    }
}