namespace RailRush.Core
{
    /// <summary>
    /// Single source of truth for the build stamp. It is logged on startup and
    /// shown in the corner of the main menu, so you can always tell which copy of
    /// the code a running APK was built from - useful when a build machine is
    /// compiling an older commit.
    /// </summary>
    public static class BuildInfo
    {
        public const string Version = "1.2.0";

        public const string Stamp = "RailRush " + Version + " - geometry collision build";

        public const string LogLine = "[RailRush] BUILD " + Version + " | no Physics queries | Unity 6.7 safe";
    }
}
