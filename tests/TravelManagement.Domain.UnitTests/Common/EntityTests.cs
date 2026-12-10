using TravelManagement.Domain.Common;

namespace TravelManagement.Domain.UnitTests.Common;

public sealed class EntityTests
{
    private sealed class TestEntity : Entity
    {
        public TestEntity()
        {
        }

        public TestEntity(Guid id)
            : base(id)
        {
        }
    }

    [Fact]
    public void New_entity_gets_a_version_7_id()
    {
        var entity = new TestEntity();

        entity.Id.ShouldNotBe(Guid.Empty);
        entity.Id.Version.ShouldBe(7);
    }

    [Fact]
    public void Ids_are_unique_and_time_ordered()
    {
        var first = new TestEntity();
        var second = new TestEntity();

        second.Id.ShouldNotBe(first.Id);
        second.Id.CompareTo(first.Id).ShouldBePositive();
    }

    [Fact]
    public void Empty_id_is_rejected()
    {
        Should.Throw<ArgumentException>(() => new TestEntity(Guid.Empty));
    }
}
