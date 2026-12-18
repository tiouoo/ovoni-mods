using System;

namespace Ovoni.Common
{
    public sealed class OvoniLanguage
    {
        public static OvoniLanguage Current { get; } = new OvoniLanguage(Localization.GetCurrentLanguageCode());

        private readonly string code;

        public OvoniLanguage(string code)
        {
            this.code = Normalize(code);
        }

        public string Text(string english, params (string Code, string Value)[] translations)
        {
            if (string.IsNullOrWhiteSpace(english))
                throw new ArgumentException("English fallback text is required", nameof(english));

            // Try the most specific locale first, then its parents (e.g. zh-Hans-CN, zh-Hans, zh).
            string candidate = code;
            while (!string.IsNullOrEmpty(candidate))
            {
                foreach (var translation in translations)
                {
                    if (string.Equals(candidate, Normalize(translation.Code), StringComparison.OrdinalIgnoreCase)
                        && !string.IsNullOrWhiteSpace(translation.Value))
                        return translation.Value;
                }

                int separator = candidate.LastIndexOf('-');
                if (separator < 0)
                    break;
                candidate = candidate.Substring(0, separator);
            }

            return english;
        }

        private static string Normalize(string code) => code?.Trim().Replace('_', '-');
    }
}
