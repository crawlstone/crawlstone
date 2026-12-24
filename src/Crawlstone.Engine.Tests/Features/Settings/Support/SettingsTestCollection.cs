namespace Crawlstone.Engine.Tests.Features.Settings.Support;

// The settings are one stream, so their tests run one after the other and each starts by resetting them
[CollectionDefinition(nameof(SettingsTestCollection))]
public sealed class SettingsTestCollection : ICollectionFixture<SettingsFixture>;
