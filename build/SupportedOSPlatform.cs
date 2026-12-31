// Compiled into the executable by Platform.targets. A source file, not a generated AssemblyAttribute, so the IDE
// sees it even when obj\ has no generated AssemblyInfo yet (otherwise it reports CA1416 on PlatformProvider.Create).
#if APP_WINDOWS
[assembly: System.Runtime.Versioning.SupportedOSPlatform("windows")]
#elif APP_MAC
[assembly: System.Runtime.Versioning.SupportedOSPlatform("macos")]
#elif APP_LINUX
[assembly: System.Runtime.Versioning.SupportedOSPlatform("linux")]
#endif
