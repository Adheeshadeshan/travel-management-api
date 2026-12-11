using System.Buffers.Binary;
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
    public void Id_embeds_the_creation_time()
    {
        // UUID v7 stores a Unix timestamp in milliseconds in its first 48 bits.
        // That's what makes IDs index-friendly: they sort by creation time (to the millisecond;
        // IDs created within the same millisecond are not ordered relative to each other).
        var before = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var entity = new TestEntity();
        var after = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        var timestamp = UnixTimeMilliseconds(entity.Id);

        timestamp.ShouldBeInRange(before, after);
    }

    [Fact]
    public void Ids_are_unique()
    {
        var ids = Enumerable.Range(0, 1_000).Select(_ => new TestEntity().Id).ToList();

        ids.Distinct().Count().ShouldBe(ids.Count);
    }

    [Fact]
    public void Empty_id_is_rejected()
    {
        Should.Throw<ArgumentException>(() => new TestEntity(Guid.Empty));
    }

    private static long UnixTimeMilliseconds(Guid id)
    {
        Span<byte> bytes = stackalloc byte[16];
        id.TryWriteBytes(bytes, bigEndian: true, out _);

        Span<byte> timestamp = stackalloc byte[8];
        bytes[..6].CopyTo(timestamp[2..]);
        return BinaryPrimitives.ReadInt64BigEndian(timestamp);
    }
}
