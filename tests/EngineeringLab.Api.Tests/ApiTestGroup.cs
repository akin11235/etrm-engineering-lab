namespace EngineeringLab.Api.Tests;

/// <summary>Tests in this group run one at a time and share one app and one database.</summary>
[CollectionDefinition("api")]
public sealed class ApiTestGroup : ICollectionFixture<EngineeringLab.TestSupport.ApiFixture>;
