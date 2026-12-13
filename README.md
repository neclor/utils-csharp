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
Forwarders made with `ForwardersFor` are `internal`: they are for your own assembly and do not become part of its API.

The XML documentation of a member is inherited by its forwarder (`<inheritdoc/>`). Attributes that change how a call is
analyzed are copied too: nullable annotations (`[NotNullWhen]`, `[MaybeNull]`, ...), caller info (`[CallerMemberName]`, ...),
`[DoesNotReturn]`, `[Obsolete]`, `[Experimental]` and a few more. An attribute with an argument that cannot be written
back (an array, for example) is skipped.

Name an interface once: naming it twice makes the compiler report that the generator failed (`CS8785`, the file name is not unique).
Warnings: `NRFWDGEN001` the type is not an interface, `NRFWDGEN002` the interface has nothing to forward,
`NRFWDGEN003` the interface already has `[GenerateForwarders]`, so `ForwardersFor` is ignored.
Error `NRGEN001`: the project uses a C# version older than 15.

**Known limits**
- A generic method of a generic interface cannot be called with explicit type arguments on a class (`obj.Method<int>()`,
  error `CS1061`); call it through the interface or let the type arguments be inferred. This is how the compiler resolves
  extension members, not something the generator can change.
- Forwarders are extensions of the interface, so calling one on a struct boxes it.
- If a class implements two interfaces that both have a forwarder with the same signature, calling it on the class is ambiguous (error `CS0121`); call it through one of the interfaces.
