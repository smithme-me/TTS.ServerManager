namespace TTS.ServerManager.Platform.Tests;

public sealed class MemorySecretStoreTests
{
    [Fact]
    public void The_memory_store_keeps_secrets_until_they_are_deleted()
    {
        var store = new MemorySecretStore();
        store.Write("token", [1, 2]);

        Assert.Equal([1, 2], store.Read("token"));
        store.Delete("token");

        Assert.Null(store.Read("token"));
        Assert.Throws<ArgumentException>(() => store.Read("../other"));
    }
}
