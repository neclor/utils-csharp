# Neclor.Utils

Utils, extensions, generators.

---

## Table of Content

1. [Download](#download)
2. [Reference](#reference)
   1. [Generators](#generators)
      1. [GenerateForwarders](#generateforwarders)

---

## Download

- [NuGet Neclor.Utils](https://www.nuget.org/packages/Neclor.Utils)

---

## Reference

### Generators

#### GenerateForwarders

Generates a static extension class that forwards each interface member with a default implementation.
Normally a default implementation is only visible through the interface type; this makes it visible on any
implementing class directly, while a class can still override it.

Requires C# 15 or later, since the generated code relies on `extension` blocks.

Mark an interface with `[GenerateForwarders]`:

```csharp
using Neclor.Utils.Annotations;

[GenerateForwarders]
public interface IFoo<T> {
    T Foo { get; set; }

    T Bar => Foo;
    
    T this[int index] {
        get => Foo;
        set => Foo = value;
    }

    T GetFoo() => Foo;
}
```

Example, for the `IFoo<T>` interface declared below, and a class that implements only `Foo` property:

```csharp
public class MyFoo(int foo) : IFoo<int> {
    public int Foo { get; set; } = foo;
}
```

Before:

```csharp
MyFoo foo = new(42);

foo.GetFoo();              // error: Cannot resolve symbol 'GetFoo'
((IFoo<int>)foo).GetFoo(); // 42, only through a cast to the interface
```

After:

```csharp
MyFoo foo = new(42);

int _ = foo.Bar; // 42
foo.GetFoo();    // 42
foo[0] = 7;      // the indexer works too
```

This generates a static extension class with an `extension` block:

```csharp
public static partial class IFooForwardersExtensions {
    extension<T>(IFoo<T> instance_) {
        public T Bar {
			get => instance_.Bar;
		}

        public T this[int index] {
            get => instance_[index];
            set => instance_[index] = value;
        }

        public T GetFoo() => instance_.GetFoo();
    }
}
```

---
