using Shouldly;
using UTech.Domain.Common;

namespace UTech.Domain.Tests.Common;

public sealed class EntityTests
{
    [Fact]
    public void Id_WhenSetByDerivedEntity_IsExposedReadOnly()
    {
        var entity = new TestEntity(42);

        entity.Id.ShouldBe(42);
    }

    private sealed class TestEntity : Entity
    {
        public TestEntity(long id)
        {
            Id = id;
        }
    }
}
