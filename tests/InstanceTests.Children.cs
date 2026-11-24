using ColonThreePet.Core;
using ColonThreePet.Core.Exceptions;
using ColonThreePet.Core.Instances;

namespace ColonThreePet.Tests;

public partial class InstanceTests(EngineFixture engineFixture) : EngineTestBase(engineFixture) {
	[Fact]
	public void GetChildren_ReturnsEmptyList_WhenNoChildren() => invoke(() => {
		var instance = new WorldInstance {
			Parent = Engine.Workspace
		};

		var children = instance.GetChildren();

		Assert.Empty(children);
	});

	[Fact]
	public void GetChildren_ReturnsListWithChildren() => invoke(() => {
		var workspace = Engine.Workspace;
		var i1 = new WorldInstance {
			Parent = workspace
		};
		var i2 = new PhysicsComponent {
			Parent = workspace
		};
		var i3 = new ImageRenderComponent {
			Parent = i2
		};

		var children = workspace.GetChildren();

		Assert.Equal(2, children.Count);
		Assert.Contains(i1, children);
		Assert.Contains(i2, children);
		Assert.DoesNotContain(i3, children);
	});

	[Fact]
	public void GetChildrenOfType_ReturnsEmptyList_WhenNoMatchingType() => invoke(() => {
		var workspace = Engine.Workspace;
		var i1 = new WorldInstance {
			Parent = workspace
		};
		var i2 = new PhysicsComponent {
			Parent = workspace
		};

		var children = workspace.GetChildrenOfType<RenderComponent>();

		Assert.Empty(children);
	});

	[Fact]
	public void GetChildrenOfType_ReturnsMatchingChildren() => invoke(() => {
		var workspace = Engine.Workspace;
		var i1 = new WorldInstance {
			Parent = workspace
		};
		var i2 = new PhysicsComponent {
			Parent = workspace
		};
		var i3 = new ImageRenderComponent {
			Parent = workspace
		};
		var i4 = new RectangleRenderComponent {
			Parent = workspace
		};

		var children = workspace.GetChildrenOfType<RenderComponent>();

		Assert.Equal(2, children.Count);
		Assert.Contains(i3, children);
		Assert.Contains(i4, children);
	});

	[Fact]
	public void GetChildren_Throws_WhenWrongCallingThread() {
		invoke(() => {
			new WorldInstance {
				Parent = Engine.Workspace
			};
		});

		Assert.Throws<InvalidThreadException>(() => {
			Engine.Workspace.GetChildren();
		});
	}

	[Fact]
	public void Indexer_Throws_WhenNoMatchingName() => invoke(() => {
		Assert.Throws<KeyNotFoundException>(() => {
			var a = Engine.Workspace["Blank"];
		});
	});

	[Fact]
	public void Indexer_ReturnsInstance_WhenMatchingName() => invoke(() => {
		var instance = new WorldInstance {
			Parent = Engine.Workspace,
			Name = "TestChild"
		};

		var found = Engine.Workspace["TestChild"];

		Assert.Equal(instance, found);
		Assert.IsType<WorldInstance>(found);
	});

	[Fact]
	public void FindFirstChild_ReturnsNull_WhenNoMatchingName() => invoke(() => {
		var instance = Engine.Workspace.FindFirstChild("Blank");

		Assert.Null(instance);
	});

	[Fact]
	public void FindFirstChild_ReturnsInstance_WhenMatchingName() => invoke(() => {
		var instance = new WorldInstance {
			Name = "TestChild",
			Parent = Engine.Workspace,
		};

		var found = Engine.Workspace.FindFirstChild("TestChild");

		Assert.NotNull(found);
		Assert.IsType<WorldInstance>(found);
		Assert.Equal(instance, found);
	});
}