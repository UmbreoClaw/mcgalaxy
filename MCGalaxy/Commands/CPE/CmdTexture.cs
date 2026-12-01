/*
    Copyright 2015-2024 MCGalaxy
        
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
using MCGalaxy.Network;

namespace MCGalaxy.Commands.CPE 
{
    public sealed class CmdTexture : Command2 
    {
        public override string name { get { return "Texture"; } }
        public override string type { get { return CommandTypes.Other; } }
        public override LevelPermission defaultRank { get { return LevelPermission.Operator; } }

        public override void Use(Player p, string message, CommandData data) {
            if (message.Length == 0) { Help(p); return; }
            string[] args = message.SplitSpaces();
            string scope = args[0].ToLower();
            if (scope == "local")    scope = "level";
            if (scope == "localzip") scope = "levelzip";
            
            if (args.Length == 1) {
                if (scope == "level")
                    p.Message(Locale.Get("cmd.texture.level_terrain", p), GetPath(p, p.level.Config.Terrain));
                else if (scope == "levelzip")
                    p.Message(Locale.Get("cmd.texture.level_texpack", p), GetPath(p, p.level.Config.TexturePack));
                else if (scope == "global")
                    p.Message(Locale.Get("cmd.texture.global_terrain", p), GetPath(p, Server.Config.DefaultTerrain));
                else if (scope == "globalzip")
                    p.Message(Locale.Get("cmd.texture.global_texpack", p), GetPath(p, Server.Config.DefaultTexture));
                else
                    Help(p);
                return;
            }
            
            string url = args[1];
            if (url.CaselessEq("normal") || url.CaselessEq("reset")) {
                url = "";
            } else {
                HttpUtil.FilterURL(ref url);
                
                if (!(url.CaselessContains(".png") || url.CaselessContains(".zip"))) {
                    p.Message(Locale.Get("cmd.texture.msg1", p)); return;
                }
                if (url.Length > (NetUtils.StringSize * 2)) {
                    p.Message(Locale.Get("cmd.texture.url_too_long", p), NetUtils.StringSize * 2); return;
                }
            }

            if (scope == "global" || scope == "globalzip") {
                Server.Config.DefaultTerrain = "";
                Server.Config.DefaultTexture = "";
                
                if (url.Length == 0) {
                    p.Message(Locale.Get("cmd.texture.msg2", p));
                } else if (url.CaselessContains(".png")) {
                    Server.Config.DefaultTerrain = url;
                    p.Message(Locale.Get("cmd.texture.set_global_terrain", p), url);
                } else if (url.CaselessContains(".zip")) {
                    Server.Config.DefaultTexture = url;
                    p.Message(Locale.Get("cmd.texture.set_global_texpack", p), url);
                }
                UpdateGlobal(p);
            } else if (scope == "level" || scope == "levelzip") {
                if (!LevelInfo.Check(p, data.Rank, p.level, "set texture of this level")) return;
                p.level.Config.Terrain = "";
                p.level.Config.TexturePack = "";
                
                if (url.Length == 0) {
                    p.Message(Locale.Get("cmd.texture.msg3", p));
                } else if (url.CaselessContains(".png")) {
                    p.level.Config.Terrain = url;
                    p.Message(Locale.Get("cmd.texture.set_level_terrain", p), url);
                } else if (url.CaselessContains(".zip")) {
                    p.level.Config.TexturePack = url;
                    p.Message(Locale.Get("cmd.texture.set_level_texpack", p), url);
                }
                UpdateLevel(p);
            } else {
                Help(p);
            }
        }
        
        static string GetPath(Player p, string url) { return url.Length == 0 ? Locale.Get("cmd.texture.none", p) : url; }
        
        static void UpdateGlobal(Player p) {
            Player[] players = PlayerInfo.Online.Items;
            foreach (Player pl in players) {
                pl.SendCurrentTextures();
            }
            SrvProperties.Save();
        }
        
        static void UpdateLevel(Player p) {
            Player[] players = PlayerInfo.Online.Items;
            foreach (Player pl in players) {
                if (pl.level != p.level) continue;
                pl.SendCurrentTextures();
            }
            p.level.SaveSettings();
        }
        
        public override void Help(Player p) {
            p.Message(Locale.Get("cmd.texture.help1", p));
            p.Message(Locale.Get("cmd.texture.help2", p));
            p.Message(Locale.Get("cmd.texture.help3", p));
            p.Message(Locale.Get("cmd.texture.help4", p));
        }
    }
}
