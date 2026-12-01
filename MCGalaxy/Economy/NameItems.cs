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
using System;

namespace MCGalaxy.Eco 
{    
    public sealed class TitleItem : SimpleItem 
    {    
        public TitleItem() {
            Aliases = new string[] { "titles", "title" };
        }
        
        public override string Name { get { return "Title"; } }
        
        public override void OnPurchase(Player p, string title) {
            if (title.Length == 0) {
                PlayerOperations.SetTitle(p, p.name, "");
                p.Message(Locale.Get("economy.title.removed", p)); return;
            }
            
            if (!CheckPrice(p)) return;
            if (title == p.title) {
                p.Message(Locale.Get("economy.title.already", p)); return;
            }

            if (!PlayerOperations.SetTitle(p, p.name, title)) return;
            Economy.MakePurchase(p, Price, "%3Title: %f" + title);
        }
    }
    
    public sealed class NickItem : SimpleItem 
    {    
        public NickItem() {
            Aliases = new string[] { "nickname", "nick", "name" };
        }
        
        public override string Name { get { return "Nickname"; } }
        
        public override void OnPurchase(Player p, string nick) {
            if (nick.Length == 0) {
                PlayerOperations.SetNick(p, p.name, "");
                p.Message(Locale.Get("economy.nick.removed", p)); return;
            }
            
            if (!CheckPrice(p)) return;
            if (nick == p.DisplayName) {
                p.Message(Locale.Get("economy.nick.already", p)); return;
            }
            if (nick.Length >= 30) {
                p.Message(Locale.Get("economy.nick.too_long", p)); return;
            }
            
            if (!PlayerOperations.SetNick(p, p.name, nick)) return;
            Economy.MakePurchase(p, Price, "%3Nickname: %f" + nick);
        }
    }
    
    public sealed class TitleColorItem : SimpleItem 
    {    
        public TitleColorItem() {
            Aliases = new string[] { "tcolor", "tcolour", "titlecolor", "titlecolour" };
        }
        
        public override string Name { get { return "TitleColor"; } }
        
        public override void OnPurchase(Player p, string args) {
            if (args.Length == 0) { OnStoreCommand(p); return; }
            string color = Matcher.FindColor(p, args);
            
            if (color == null) return;
            string name = Colors.Name(color);
            if (!CheckPrice(p)) return;
            
            if (color == p.titlecolor) {
                p.Message(Locale.Get("economy.titlecolor.already", p), color + name); return;
            }
            
            if (!PlayerOperations.SetTitleColor(p, p.name, name)) return;
            Economy.MakePurchase(p, Price, "%3Titlecolor: " + color + name);
        }
    }
    
    public sealed class ColorItem : SimpleItem 
    {    
        public ColorItem() {
            Aliases = new string[] { "color", "colour" };
        }
        
        public override string Name { get { return "Color"; } }

        public override void OnPurchase(Player p, string args) {
            if (args.Length == 0) { OnStoreCommand(p); return; }
            string color = Matcher.FindColor(p, args);
            
            if (color == null) return;
            string name = Colors.Name(color);
            if (!CheckPrice(p)) return;
            
            if (color == p.color) {
                p.Message(Locale.Get("economy.color.already", p), color + name); return;
            }
            
            if (!PlayerOperations.SetColor(p, p.name, name)) return;
            Economy.MakePurchase(p, Price, "%3Color: " + color + name);
        }
    }
}
