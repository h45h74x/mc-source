using McSource.Models.Vmf;

namespace McSource.Tests;

public sealed class MapTests
{
  [Fact]
  public void WorldExistsWithoutAssignmentAndTakesNoIdUntilRead()
  {
    var map = new Map();
    Assert.Equal(1, map.NewId);
    Assert.Empty(map.Solids);
    Assert.Same(map.World, map.World);
    Assert.Equal(2, map.World.Id);
  }
}
