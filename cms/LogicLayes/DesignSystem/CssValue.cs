using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace LogicLayes.DesignSystem
{
    // Guards the one place untrusted text becomes CSS.
    //
    // Style values reach the compiler from a JSON document that an administrator can
    // hand-edit and that the builder posts wholesale. A value is written verbatim into a
    // declaration, so anything able to close that declaration could add rules of its own.
    // Rather than escaping, the compiler refuses a value it cannot vouch for: an
    // unrecognised value renders as no declaration at all.
    internal static class CssValue
    {
        private const int MaxLength = 200;

        // Characters that end a declaration, open a block, start a comment, or begin
        // markup. None of them appear in a legitimate length, colour or keyword.
        private static readonly char[] Terminators = { ';', '{', '}', '<', '>', '\\', '@', '"' };

        private static readonly Regex FunctionCall = new Regex(@"([a-zA-Z-]+)\s*\(", RegexOptions.Compiled);

        // Functions a design value legitimately needs. url() is deliberately absent:
        // images go through IsSafeUrl and their own declaration.
        private static readonly HashSet<string> AllowedFunctions =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "var", "calc", "clamp", "min", "max", "minmax", "repeat", "fit-content",
                "rgb", "rgba", "hsl", "hsla", "color-mix", "translate", "translateX",
                "translateY", "scale", "rotate", "linear-gradient", "radial-gradient",
            };

        private static readonly Regex HexColor =
            new Regex(@"^#(?:[0-9a-fA-F]{3,4}|[0-9a-fA-F]{6}|[0-9a-fA-F]{8})$", RegexOptions.Compiled);

        private static readonly HashSet<string> NamedColors =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "transparent", "currentColor", "inherit", "black", "white", "red", "green",
                "blue", "yellow", "orange", "purple", "gray", "grey", "silver", "navy",
                "teal", "olive", "maroon", "lime", "aqua", "fuchsia",
            };

        public static bool IsSafeValue(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length > MaxLength)
            {
                return false;
            }
            if (value.IndexOfAny(Terminators) >= 0 || value.Contains("/*") || value.Contains("//"))
            {
                return false;
            }
            if (BalancedParens(value) == false)
            {
                return false;
            }
            foreach (Match match in FunctionCall.Matches(value))
            {
                if (!AllowedFunctions.Contains(match.Groups[1].Value))
                {
                    return false;
                }
            }
            return true;
        }

        public static bool IsSafeColor(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length > MaxLength)
            {
                return false;
            }
            value = value.Trim();
            if (HexColor.IsMatch(value) || NamedColors.Contains(value))
            {
                return true;
            }
            // rgb/rgba/hsl/hsla and var() are the only functional colours accepted, and
            // only with numeric or token arguments.
            if (!IsSafeValue(value))
            {
                return false;
            }
            return Regex.IsMatch(value,
                @"^(?:rgba?|hsla?)\(\s*[-0-9.,%\s/]+\)$|^var\(--[a-zA-Z0-9-]+(?:\s*,\s*[^()]*)?\)$");
        }

        // A background image path. Relative site paths and absolute http(s) URLs only -
        // never a scheme that can execute.
        public static bool IsSafeUrl(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length > 2000)
            {
                return false;
            }
            value = value.Trim();
            if (value.IndexOfAny(new[] { '"', '\\', '(', ')', '<', '>', ';', '{', '}', '\n', '\r' }) >= 0)
            {
                return false;
            }
            if (value.StartsWith("/", StringComparison.Ordinal))
            {
                return true;
            }
            return Uri.TryCreate(value, UriKind.Absolute, out var uri)
                   && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }

        // A generated class name has to be a valid CSS identifier.
        public static bool IsSafeClassSuffix(string value)
            => !string.IsNullOrEmpty(value) && Regex.IsMatch(value, "^[a-z0-9-]{1,40}$");

        private static bool BalancedParens(string value)
        {
            var depth = 0;
            foreach (var ch in value)
            {
                if (ch == '(') { depth++; }
                else if (ch == ')') { depth--; }
                if (depth < 0) { return false; }
            }
            return depth == 0;
        }
    }
}
