using System.Text.RegularExpressions;

namespace Arcweave.Interpreter
{
    ///<summary>The Unity text component that Arcweave rich text is converted for.</summary>
    public enum RichTextTarget
    {
        ///<summary>Legacy uGUI Text and IMGUI. Only bold and italic are kept. Underline and strikethrough show as plain text,
        /// since these components display the &lt;u&gt; and &lt;s&gt; tags literally.</summary>
        LegacyText = 0,
        ///<summary>TextMeshPro and UI Toolkit. Also keeps underline and strikethrough, and shows a '&lt;' typed by the writer
        /// as text instead of the start of a tag.</summary>
        TextMeshPro = 1,
    }

    public class Utils
    {
        public static readonly string CODE_HEX_COLOR = "#27b7f5";

        // Matches real HTML tags (including attributes with quoted values) without consuming literal '<' such as "I <3 you" or "HP < 10".
        private static readonly Regex TagRegex = new Regex(@"</?[a-zA-Z][a-zA-Z0-9]*(?:\s+(?:""[^""]*""|'[^']*'|[^'""<>])*)?\s*/?>");

        // Matches only the Unity rich text tags produced by CleanString.
        private static readonly Regex UnityRichTextTagRegex = new Regex(@"</?(?:b|i|u|s|noparse|color(?:=[^>]*)?)>");

        ///<summary>Converts Arcweave html to Unity rich text for legacy uGUI Text and IMGUI.</summary>
        public static string CleanString(string s) => CleanString(s, RichTextTarget.LegacyText);

        ///<summary>Converts Arcweave html to Unity rich text for the given text component.</summary>
        public static string CleanString(string s, RichTextTarget target)
        {
            if (string.IsNullOrEmpty(s))
            {
                return s;
            }

            // Tags are mapped in a single pass, so text can't be mistaken for a tag it produces.
            s = TagRegex.Replace(s, match => ConvertTag(match.Value, target));
            // In TextMeshPro an escaped '<' would start a tag, eg. a writer typing "<u>", so it is kept as text.
            s = s.Replace("&lt;", target == RichTextTarget.TextMeshPro ? "<noparse><</noparse>" : "<").Replace("&gt;", ">");
            s = s.Replace("&amp;", "&").Replace("&quot;", "\"").Replace("&nbsp;", " ").Replace("&apos;", "'");
            s = s.TrimEnd();
            return s;
        }

        internal static string StripUnityRichTextTags(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return s;
            }

            return UnityRichTextTagRegex.Replace(s, string.Empty);
        }

        private static string ConvertTag(string tag, RichTextTarget target)
        {
            var tagName = ExtractTagName(tag, out var isClosing);
            switch (tagName)
            {
                case "strong":
                case "b":
                    return isClosing ? "</b>" : "<b>";
                case "em":
                case "i":
                    return isClosing ? "</i>" : "<i>";
                case "p":
                    return isClosing ? "\n\n" : string.Empty;
                case "br":
                    return isClosing ? string.Empty : "\n";
                case "code":
                    return isClosing ? "</color>\n" : string.Format("<color={0}>", CODE_HEX_COLOR);
            }

            if (target == RichTextTarget.TextMeshPro)
            {
                switch (tagName)
                {
                    case "u":
                        return isClosing ? "</u>" : "<u>";
                    case "s":
                        return isClosing ? "</s>" : "<s>";
                }
            }

            return string.Empty;
        }

        private static string ExtractTagName(string tag, out bool isClosing)
        {
            isClosing = tag.Length > 1 && tag[1] == '/';
            var start = isClosing ? 2 : 1;
            var end = start;
            while (end < tag.Length && char.IsLetterOrDigit(tag[end]))
            {
                end++;
            }

            return tag.Substring(start, end - start).ToLowerInvariant();
        }
    }
}
