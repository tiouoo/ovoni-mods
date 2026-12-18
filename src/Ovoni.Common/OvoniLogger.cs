using System;

namespace Ovoni.Common
{
    public sealed class OvoniLogger
    {
        private readonly string prefix;

        public OvoniLogger(string modId)
        {
            if (string.IsNullOrWhiteSpace(modId))
                throw new ArgumentException("A mod ID is required", nameof(modId));

            prefix = "[Ovoni][" + modId + "] ";
        }

        public void Info(string message) => Debug.Log(prefix + message);
        public void Warning(string message) => Debug.LogWarning(prefix + message);
        public void Error(string message) => Debug.LogError(prefix + message);
    }
}
