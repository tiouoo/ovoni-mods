using System;

namespace Ovoni.Common
{
    public sealed class OvoniLanguage
    {
        public static OvoniLanguage Current { get; } = new OvoniLanguage(Localization.GetCurrentLanguageCode());

        private readonly bool chinese;

        public OvoniLanguage(string code)
        {
            string language = code?.Split('-', '_')[0];
            chinese = string.Equals(language, "zh", StringComparison.OrdinalIgnoreCase);
        }

        public string Text(string english, string simplifiedChinese) => chinese ? simplifiedChinese : english;
    }
}
