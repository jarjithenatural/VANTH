using UnityEngine;

namespace Vanth.Flow
{
    /// <summary>
    /// Font slots for VANTH. Assign your own .ttf/.otf fonts here (they must contain Georgian for the
    /// Georgian slots). While a slot is empty, an installed OS font is borrowed at runtime as a stand-in:
    /// that font is not shipped with the game, so assign real fonts before release.
    /// Display = title and menu (wide, architectural). Text = intro paragraph and inscriptions.
    /// </summary>
    [DefaultExecutionOrder(-400)]
    public class VanthType : MonoBehaviour
    {
        [Header("Latin (English)")]
        public Font latinDisplay;
        public Font latinText;
        [Header("Georgian (ქართული): must contain the Georgian block U+10D0–U+10FF")]
        public Font georgianDisplay;
        public Font georgianText;

        static VanthType instance;
        static Font osLatinDisplay, osLatinText, osGeorgian;

        void Awake() => instance = this;

        public enum Kind { Display, Text }

        /// <summary>The font for the current language. Null means "use the GUI default".</summary>
        public static Font Get(Kind kind) => Get(kind, Loc.IsGeorgian);

        /// <summary>The font for a given script (Georgian or Latin), whatever the current language.</summary>
        public static Font Get(Kind kind, bool ka)
        {

            if (instance != null)
            {
                var f = ka ? (kind == Kind.Display ? instance.georgianDisplay : instance.georgianText)
                           : (kind == Kind.Display ? instance.latinDisplay : instance.latinText);
                if (f != null) return f;
            }
            // Stand-ins (development only).
            if (ka) { if (osGeorgian == null) osGeorgian = Font.CreateDynamicFontFromOSFont(new[] { "Sylfaen", "Segoe UI", "DejaVu Sans" }, 32); return osGeorgian; }
            if (kind == Kind.Display) { if (osLatinDisplay == null) osLatinDisplay = Font.CreateDynamicFontFromOSFont(new[] { "Bahnschrift", "Segoe UI", "Helvetica Neue", "Arial" }, 32); return osLatinDisplay; }
            if (osLatinText == null) osLatinText = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Palatino Linotype", "Times New Roman" }, 32);
            return osLatinText;
        }

        /// <summary>True if every character of s has a glyph in the font (used by the Georgian rendering test).</summary>
        public static bool HasAllGlyphs(Font f, string s, out string missing)
        {
            missing = "";
            if (f == null) return false;
            f.RequestCharactersInTexture(s, 32, FontStyle.Normal);
            foreach (char c in s)
            {
                if (char.IsWhiteSpace(c)) continue;
                if (!f.GetCharacterInfo(c, out _, 32, FontStyle.Normal)) missing += c;
            }
            return missing.Length == 0;
        }
    }
}
