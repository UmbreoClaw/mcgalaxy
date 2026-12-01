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
using System;
using MCGalaxy.Blocks.Extended;
using BlockID = System.UInt16;

namespace MCGalaxy.DB 
{  
    /// <summary> Outputs information about a block and its changes to the user. </summary>
    public static class BlockDBChange 
    {
        public static void Output(Player p, string name, BlockDBEntry e) {
            BlockID oldBlock = e.OldBlock, newBlock = e.NewBlock;
            DateTime time = BlockDB.Epoch.AddSeconds(e.TimeDelta);
            TimeSpan delta = DateTime.UtcNow.Subtract(time);
            name = p.FormatNick(name);
            
            if (newBlock == Block.Air) {
                p.Message(Locale.Get("db.blockdb.deleted", p),
                               delta.Shorten(true, false), name,
                               Block.GetName(p, oldBlock),
                               FormatReason(p, e.Flags));
            } else {
                p.Message(Locale.Get("db.blockdb.placed", p),
                               delta.Shorten(true, false), name,
                               Block.GetName(p, newBlock),
                               FormatReason(p, e.Flags));
            }
        }
        
        public static void OutputMessageBlock(Player p, BlockID block, ushort x, ushort y, ushort z) {
            if (!p.level.Props[block].IsMessageBlock)      return;
            if (!MessageBlock.ExistsInDB(p.level.MapName)) return;
            string message = MessageBlock.Get(p.level.MapName, x, y, z);
            
            if (message == null) return;
            p.Message(Locale.Get("db.blockdb.mb_contents", p), message);
        }
        
        public static void OutputPortal(Player p, BlockID block, ushort x, ushort y, ushort z) {
            if (!p.level.Props[block].IsPortal)      return;
            if (!Portal.ExistsInDB(p.level.MapName)) return;
            PortalExit exit = Portal.Get(p.level.MapName, x, y, z);
            
            if (exit == null) return;
            p.Message(Locale.Get("db.blockdb.portal_dest", p),
                           exit.X, exit.Y, exit.Z, exit.Map);
        }
        
        static string FormatReason(Player p, ushort flags) {
            if ((flags & BlockDBFlags.Painted) != 0)   return " (" + Locale.Get("db.blockdb.reason_painted", p) + ")";
            if ((flags & BlockDBFlags.Drawn) != 0)     return " (" + Locale.Get("db.blockdb.reason_drawn", p) + ")";
            if ((flags & BlockDBFlags.Replaced) != 0)  return " (" + Locale.Get("db.blockdb.reason_replaced", p) + ")";
            if ((flags & BlockDBFlags.Pasted) != 0)    return " (" + Locale.Get("db.blockdb.reason_pasted", p) + ")";
            if ((flags & BlockDBFlags.Cut) != 0)       return " (" + Locale.Get("db.blockdb.reason_cut", p) + ")";
            if ((flags & BlockDBFlags.Filled) != 0)    return " (" + Locale.Get("db.blockdb.reason_filled", p) + ")";
            if ((flags & BlockDBFlags.Restored) != 0)  return " (" + Locale.Get("db.blockdb.reason_restored", p) + ")";
            if ((flags & BlockDBFlags.UndoOther) != 0) return " (" + Locale.Get("db.blockdb.reason_undoneother", p) + ")";
            if ((flags & BlockDBFlags.UndoSelf) != 0)  return " (" + Locale.Get("db.blockdb.reason_undoneself", p) + ")";
            if ((flags & BlockDBFlags.RedoSelf) != 0)  return " (" + Locale.Get("db.blockdb.reason_redoneself", p) + ")";
            if ((flags & BlockDBFlags.FixGrass) != 0)  return " (" + Locale.Get("db.blockdb.reason_fixgrass", p) + ")";
            return "";
        }
    }
}
