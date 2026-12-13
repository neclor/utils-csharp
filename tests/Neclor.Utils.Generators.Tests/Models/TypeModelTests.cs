using Microsoft.CodeAnalysis;
using Neclor.Utils.Generators.Models;
using Xunit;

namespace Neclor.Utils.Generators.Tests.Models;

public class TypeModelTests {
	[Fact]
	public void WritesNewAndUnsafeTogetherWithTheModifierOfTheKind() {
		string header = Header(new(new ClassKindModel(ClassModifier.Abstract), new("Nested"), Accessibility.Public, TypeModifiers.New | TypeModifiers.Unsafe, true));

		Assert.Equal("public new abstract unsafe partial class Nested", header);
	}

	[Fact]
	public void FileTakesThePlaceOfTheAccessibility() {
		string header = Header(new(new ClassKindModel(ClassModifier.Static), new("Local"), Accessibility.Public, Modifiers: TypeModifiers.File));

		Assert.Equal("file static class Local", header);
	}

	[Fact]
	public void WritesUnsafeForEveryKind() {
		Assert.Equal("internal readonly ref unsafe struct S", Header(new(new StructKindModel(true, true), new("S"), Accessibility.Internal, Modifiers: TypeModifiers.Unsafe)));
		Assert.Equal("public sealed unsafe record R", Header(new(new RecordClassKindModel(RecordModifier.Sealed), new("R"), Modifiers: TypeModifiers.Unsafe)));
		Assert.Equal("public unsafe interface I", Header(new(new InterfaceKindModel(), new("I"), Modifiers: TypeModifiers.Unsafe)));
	}

	[Fact]
	public void WritesNothingExtraWithoutModifiers() {
		Assert.Equal("public class Plain", Header(new(new ClassKindModel(), new("Plain"))));
	}

	private static string Header(TypeModel model) {
		using CodeWriter writer = new();
		model.Write(writer);

		return writer.ToString().Split('\n')[0].Replace("{", "").Trim();
	}
}