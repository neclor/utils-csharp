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

Requires C# 15 or later, since the generated code relies on `extension` blocks.

Generates a static extension class that forwards each interface member with a default implementation.
Normally a default implementation is only visible through the interface type; this makes it visible on any
implementing class directly, while a class can still override it.

Mark an interface with `[GenerateForwarders]`:

```csharp
using Neclor.Utils.Annotations;

[GenerateForwarders]
public interface IFoo<T> {
    T Number { get; set; }
    
    T Num => Number;

    T this[int index] {
        get => Number;
        set => Number = value;
    }

    T GetNumber() => Number + Number;
}
```

This generates a static extension class with an `extension` block:

```csharp
public static partial class FooForwardersExtensions {
    extension<T>(IFoo<T> self) {
        public T Num { get => self.Num; }

        public T this[int index] { get => self[index]; set => self[index] = value; }

        public T GetNumber() => self.GetNumber();
    }
}
```

---
