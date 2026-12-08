using WeddingPlanner.IntegrationTests.Fixtures;

// One API + SQL Server container for the whole test assembly. Test classes receive it via their constructor.
[assembly: AssemblyFixture(typeof(WeddingPlannerApiFactory))]
