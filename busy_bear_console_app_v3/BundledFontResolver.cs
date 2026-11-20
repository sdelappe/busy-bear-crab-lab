using System;
using System.IO;
using PdfSharp.Fonts;

namespace busy_bear_console_app_v3
{
    // Serves the bundled Liberation Sans fonts for every font the PDFs request,
    // so reports render the same on machines without Windows fonts (e.g. Linux containers).
    internal class BundledFontResolver : IFontResolver
    {
        private static readonly string FontDir =
            Path.Combine(AppContext.BaseDirectory, "Assets", "Fonts");

        public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic)
        {
            string face = (isBold, isItalic) switch
            {
                (true, true) => "LiberationSans-BoldItalic",
                (true, false) => "LiberationSans-Bold",
                (false, true) => "LiberationSans-Italic",
                _ => "LiberationSans-Regular"
            };
            return new FontResolverInfo(face);
        }

        public byte[] GetFont(string faceName) =>
            File.ReadAllBytes(Path.Combine(FontDir, faceName + ".ttf"));
    }
}