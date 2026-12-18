using System;
using System.Collections.Generic;
using PeterHan.PLib.Options;

namespace Ovoni.Options
{
    [ConfigFile(FileName: "config.json", IndentOutput: true, SharedConfigLocation: true)]
    public abstract class OvoniOptions<T> : SingletonOptions<T>, IOptions where T : OvoniOptions<T>, new()
    {
        // PLib discovers [Option] properties separately from dynamic entries.
        public virtual IEnumerable<IOptionsEntry> CreateOptions() => Array.Empty<IOptionsEntry>();

        public void OnOptionsChanged() => Instance = (T)this;

        protected static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(max, value));
    }
}
