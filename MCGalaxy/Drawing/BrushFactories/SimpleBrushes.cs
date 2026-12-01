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
using System.Collections.Generic;
using MCGalaxy.Commands;
using BlockID = System.UInt16;

namespace MCGalaxy.Drawing.Brushes 
{
    public sealed class SolidBrushFactory : BrushFactory 
    {
        public override string Name { get { return "Normal"; } }
        public override string[] Help { get { return HelpString; } }
        
        static string[] HelpString { get { return new string[] {
                Locale.Get("drawop.brush.normal.help1"),
                Locale.Get("drawop.brush.normal.help2"),
                Locale.Get("drawop.brush.normal.help3"),
            }; } }
        
        public override Brush Construct(BrushArgs args) {
            Player p = args.Player;
            if (args.Message.Length == 0) {
                if (!CommandParser.IsBlockAllowed(p, "draw with", args.Block)) return null;
                return new SolidBrush(args.Block);
            }
            
            BlockID block;
            if (!CommandParser.GetBlockIfAllowed(p, args.Message, "draw with", out block)) return null;
            return new SolidBrush(block);
        }
        
        // Usually this shouldn't be overriden, but since SolidBrush is the default brush, 
        //  it's worth overriding this to avoid an unnecessary object allocation
        public override bool Validate(BrushArgs args) {
            if (args.Message.Length == 0) return true;
            BlockID block;
            return CommandParser.GetBlockIfAllowed(args.Player, args.Message, "draw with", out block);
        }
    }
    
    public sealed class CheckeredBrushFactory : BrushFactory 
    {
        public override string Name { get { return "Checkered"; } }
        public override string[] Help { get { return HelpString; } }
        
        static string[] HelpString { get { return new string[] {
                Locale.Get("drawop.brush.checkered.help1"),
                Locale.Get("drawop.brush.checkered.help2"),
                Locale.Get("drawop.brush.checkered.help3"),
                Locale.Get("drawop.brush.checkered.help4"),
            }; } }
        
        public override Brush Construct(BrushArgs args) {
            Player p = args.Player;
            // avoid allocating the arrays for the most common case
            // TODO remove?
            if (args.Message.Length == 0) {
                if (!CommandParser.IsBlockAllowed(p, "draw with", args.Block)) return null;
                return new CheckeredBrush(args.Block, Block.Invalid);
            }

            List<BlockID> toAffect;
            List<int> freqs;
            
            bool ok = FrequencyBrush.GetBlocks(args, out toAffect, out freqs, 
                                               P => false, null);
            if (!ok) return null;

            BlockID[] blocks = FrequencyBrush.Combine(toAffect, freqs);
            if (blocks.Length == 2)
                return new CheckeredBrush(blocks[0], blocks[1]);
            return new CheckeredPaletteBrush(blocks);
        }
    }

    public sealed class GridBrushFactory : BrushFactory 
    {
        public override string Name { get { return "Grid"; } }
        public override string[] Help { get { return HelpString; } }
        
        static string[] HelpString { get { return new string[] {
                Locale.Get("drawop.brush.grid.help1"),
                Locale.Get("drawop.brush.grid.help2"),
                Locale.Get("drawop.brush.grid.help3"),
                Locale.Get("drawop.brush.grid.help4"),
            }; } }
        
        public override Brush Construct(BrushArgs args) {
            List<BlockID> toAffect;
            List<int> freqs;
            
            bool ok = FrequencyBrush.GetBlocks(args, out toAffect, out freqs, 
                                               P => false, null);
            if (!ok) return null;

            return new GridBrush(toAffect, freqs);
        }
    }
    
    public sealed class PasteBrushFactory : BrushFactory 
    {
        public override string Name { get { return "Paste"; } }
        public override string[] Help { get { return HelpString; } }
        
        static string[] HelpString { get { return new string[] {
                Locale.Get("drawop.brush.paste.help1"),
                Locale.Get("drawop.brush.paste.help2"),
                Locale.Get("drawop.brush.paste.help3"),
                Locale.Get("drawop.brush.paste.help4"),
                Locale.Get("drawop.brush.paste.help5"),
                Locale.Get("drawop.brush.paste.help6"),
            }; } }
        
        public override Brush Construct(BrushArgs args) {
            CopyState cState = args.Player.CurrentCopy;
            if (cState == null) {
                args.Player.Message(Locale.Get("copy.not_copied_yet", args.Player));
                return null;
            }
            
            if (args.Message.Length == 0)
                return new SimplePasteBrush(cState);
            string[] parts = args.Message.SplitSpaces();            
            
            if (parts[0].CaselessEq("not")) {
                PasteNotBrush brush = new PasteNotBrush(cState);
                brush.Exclude = ReplaceBrushFactory.GetBlocks(args.Player, 1, parts.Length, parts);
                return brush.Exclude == null ? null : brush;
            } else {
                PasteBrush brush = new PasteBrush(cState);
                brush.Include = ReplaceBrushFactory.GetBlocks(args.Player, 0, parts.Length, parts);
                return brush.Include == null ? null : brush;
            }
        }
    }
    
    public sealed class StripedBrushFactory : BrushFactory 
    {
        public override string Name { get { return "Striped"; } }
        public override string[] Help { get { return HelpString; } }
        
        static string[] HelpString { get { return new string[] {
                Locale.Get("drawop.brush.striped.help1"),
                Locale.Get("drawop.brush.striped.help2"),
                Locale.Get("drawop.brush.striped.help3"),
                Locale.Get("drawop.brush.striped.help4"),
            }; } }
        
        public override Brush Construct(BrushArgs args) {
            Player p = args.Player;
            if (args.Message.Length == 0) {
                if (!CommandParser.IsBlockAllowed(p, "draw with", args.Block)) return null;
                return new StripedBrush(args.Block, Block.Invalid);
            }
            string[] parts = args.Message.SplitSpaces();
            
            BlockID block1;
            if (!CommandParser.GetBlockIfAllowed(p, parts[0], "draw with", out block1, true)) return null;
            if (parts.Length == 1)
                return new StripedBrush(block1, Block.Invalid);
            
            BlockID block2;
            if (!CommandParser.GetBlockIfAllowed(p, parts[1], "draw with", out block2, true)) return null;
            return new StripedBrush(block1, block2);
        }
    }
    
    
    public sealed class RainbowBrushFactory : BrushFactory 
    {
        public override string Name { get { return "Rainbow"; } }
        public override string[] Help { get { return HelpString; } }
        
        static string[] HelpString { get { return new string[] {
                Locale.Get("drawop.brush.rainbow.help1"),
                Locale.Get("drawop.brush.rainbow.help2"),
                Locale.Get("drawop.brush.rainbow.help3"),
            }; } }
        
        public override Brush Construct(BrushArgs args) {
            if (args.Message.CaselessEq("random")) 
                return new RandomRainbowBrush(RainbowBrush.blocks);
            return new RainbowBrush();
        }
    }
    
    public sealed class BWRainbowBrushFactory : BrushFactory 
    {
        public override string Name { get { return "BWRainbow"; } }
        public override string[] Help { get { return HelpString; } }
        
        static string[] HelpString { get { return new string[] {
                Locale.Get("drawop.brush.bwrainbow.help1"),
                Locale.Get("drawop.brush.bwrainbow.help2"),
                Locale.Get("drawop.brush.bwrainbow.help3"),
            }; } }
        
        public override Brush Construct(BrushArgs args) { 
            if (args.Message.CaselessEq("random")) 
                return new RandomRainbowBrush(BWRainbowBrush.blocks);
            return new BWRainbowBrush();
        }
    }
}
