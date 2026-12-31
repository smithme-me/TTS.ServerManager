namespace TTS.ServerManager.CLI;

/// <param name="Running">The app runs now.</param>
/// <param name="Changed">False when the command changed nothing, so that the caller knows if it must stop the app later.</param>
internal sealed record TrayResult(bool Running, bool Changed);
