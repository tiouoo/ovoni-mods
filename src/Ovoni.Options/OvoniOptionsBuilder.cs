using System;
using KMod;
using PeterHan.PLib.Core;
using PeterHan.PLib.Options;

namespace Ovoni.Options
{
    public sealed class OvoniOptionsBuilder<T> where T : OvoniOptions<T>, new()
    {
        // PLib resolves parameterless [Option] attributes by namespace and property name.
        public OvoniOptionsBuilder<T> Add(string property, string title, string tooltip, string category = null)
        {
            var member = typeof(T).GetProperty(property);
            if (member == null || !member.CanRead || !member.CanWrite ||
                !Attribute.IsDefined(member, typeof(OptionAttribute)))
                throw new ArgumentException("Expected a writable [Option] property", nameof(property));

            string key = $"STRINGS.{member.DeclaringType.Namespace}.OPTIONS.{property}.".ToUpperInvariant();
            Strings.Add(key + "NAME", title);
            Strings.Add(key + "TOOLTIP", tooltip);
            if (!string.IsNullOrEmpty(category))
                Strings.Add(key + "CATEGORY", category);
            return this;
        }

        public void Register(UserMod2 mod)
        {
            PUtil.InitLibrary();
            new POptions().RegisterOptions(mod, typeof(T));
        }
    }
}
