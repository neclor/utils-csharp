# Neclor.Utils

Utils, extensions, generators.

---

## Table of Content

1. [Download](#download)
2. [Generators](#generators)
   1. [GenerateForwarders](#generateforwarders)

---

## Download

- [NuGet Neclor.Utils](https://www.nuget.org/packages/Neclor.Utils)

---

## Generators

### GenerateForwarders

A default implementation in an interface is not a member of the implementing class, so it can only be called through
the interface type. `GenerateForwarders` generates extension members that make the interface members callable directly
on the class. The call still runs the most specific implementation.

Requires C# 15 or later (`<LangVersion>preview</LangVersion>`).

```csharp
using Neclor.Utils.Annotations;

[GenerateForwarders]
public interface IFoo<T> {
    T Foo { get; set; }

    T Bar => Foo;

    T GetFoo() => Foo;

    string CalculateFoo() => "default implementation";

    [NoForward]
    void Reset() { }
}

public class MyFoo(int foo) : IFoo<int> {
    public int Foo { get; set; } = foo;

    public string CalculateFoo() => "custom implementation";
}
```

```csharp
MyFoo foo = new(42);

foo.Bar;                         // 42, before: error CS1061
foo.GetFoo();                    // 42, before: error CS1061
foo.CalculateFoo();              // "custom implementation", the class member wins
((IFoo<int>)foo).CalculateFoo(); // "custom implementation"
foo.Reset();                     // error CS1061, [NoForward]
```

| Goal                                                   | What to write                                          |
|--------------------------------------------------------|--------------------------------------------------------|
| Forward the members of your interface                  | `[GenerateForwarders]` on the interface                |
| Forward the members of an interface you cannot edit    | `[assembly: ForwardersFor(typeof(IThat))]`             |
| Keep a member reachable only through the interface     | `[NoForward]` on the member                            |

For a generic interface write the open type, with a comma for each extra type parameter: `typeof(IDictionary<,>)`.

**What is forwarded:** the `public` and `internal` methods, properties and indexers declared in the marked interface itself,
abstract ones included. Inherited members, explicit interface implementations, static members and events are not.
A member of the class always wins over a forwarder.

Attributes that affect a call are copied to the forwarder: nullable annotations (`[NotNullWhen]`, `[MaybeNull]`, ...),
caller info (`[CallerMemberName]`, ...) and `[Obsolete]`.

Naming the same interface twice (for example on the interface and on the assembly) reports `GEN002`.
