using System;
using System.Windows;
using System.Windows.Media;
namespace AntigravityBootAnimation {
    public sealed partial class WarmKittyView {
        // One native pixel coverage mask per viewport. Upper band carries the
        // original logo colors, middle carries title coverage, lower stores
        // per-glyph onset and local ink gradient in unassociated R and G.
        internal static void TransferPaths(DrawingContext d,int cue){
            d.PushTransform(new TranslateTransform(434,314));
            PaintEmblem(d,8.6,0);
            var word=SilverText("Antigravity","Georgia",86);
            Rect bounds=word.Bounds;
            d.PushTransform(new TranslateTransform(-bounds.X-bounds.Width*.5,-bounds.Y-bounds.Height*.5));
            d.DrawGeometry(Brushes.White,null,word);
            d.Pop();
            d.PushTransform(new TranslateTransform(0,88));
            Verse(cue).Draw(d);
            d.Pop();d.Pop();
        }
    }
}