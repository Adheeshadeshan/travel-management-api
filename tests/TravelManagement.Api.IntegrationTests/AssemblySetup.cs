using TravelManagement.Api.IntegrationTests;
using Xunit.Sdk;
using Xunit.v3;

// One ApiFactory, and so one PostgreSQL container, for the whole test run.
[assembly: AssemblyFixture(typeof(ApiFactory))]

// All tests share one database, so they must not run at the same time.
[assembly: Parallelization(Mode = ParallelMode.None)]
