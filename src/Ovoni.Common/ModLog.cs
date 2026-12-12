namespace Ovoni.Mods.DirectionalTransferArm
{
    /// <summary>
    /// Consistent log prefixes make messages from several mods easy to filter.
    /// </summary>
    public static class ModLog
    {
        public static void Info(string modId, string message)
        {
            Debug.Log(Format(modId, message));
        }

        public static void Warning(string modId, string message)
        {
            Debug.LogWarning(Format(modId, message));
        }

        public static void Error(string modId, string message)
        {
            Debug.LogError(Format(modId, message));
        }

        private static string Format(string modId, string message)
        {
            return "[Ovoni][" + modId + "] " + message;
        }
    }
}

