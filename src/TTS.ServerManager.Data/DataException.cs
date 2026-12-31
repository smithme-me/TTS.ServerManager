namespace TTS.ServerManager.Data;

/// <summary>A source refused or failed a request. The message goes to the user, so it holds no secret.</summary>
public sealed class DataException(string message, Exception? innerException) : Exception(message, innerException);
