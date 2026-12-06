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
    
    string CalculateFoo() => "default implementation";
}
```

```csharp
public class MyFoo(int foo) : IFoo<int> {
    public int Foo { get; set; } = foo;
    
    public string CalculateFoo() => "custom implementation";
}
```

Before:

```csharp
MyFoo foo = new(42);

int _ = foo.Bar;                 // Error CS1061 : 'MyFoo' does not contain a definition for 'Bar'
foo[0] = 7;                      // Error CS0021 : Cannot apply indexing with [] to an expression of type 'MyFoo'
foo.GetFoo();                    // Error CS1061 : 'MyFoo' does not contain a definition for 'GetFoo'
((IFoo<int>)foo).GetFoo();       // 42, only through a cast to the interface

foo.CalculateFoo();              // "custom implementation"
((IFoo<int>)foo).CalculateFoo(); // "custom implementation"
```

After:

```csharp
MyFoo foo = new(42);

int _ = foo.Bar;                 // 42
foo[0] = 7;                      // Foo = 7
foo.GetFoo();                    // 7
((IFoo<int>)foo).GetFoo();       // 7

foo.CalculateFoo();              // "custom implementation"
((IFoo<int>)foo).CalculateFoo(); // "custom implementation"
```

A class can still provide its own, more optimized implementation of a member that the interface implements by default.
A real instance member always wins over the generated extension member, so the class version is picked when the
call is made on the class, and the interface dispatches to it as well:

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
        
        public string CalculateFoo() => instance_.CalculateFoo();
    }
}
```

---
