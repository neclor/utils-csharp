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

Put the logic in an interface, use the class. No casts, no pass-through methods, no wider class API.

A default interface member is not a member of the implementing class: you can reach it only through the interface type,
so callers end up casting, or the class repeats every member by hand just to expose it.
`[GenerateForwarders]` makes the interface members callable on the class itself.

```csharp
using Neclor.Utils.Annotations;

[GenerateForwarders]
public interface IEntity<TId> {
    TId Id { get; }

    string Describe() => $"#{Id}";   // default implementation
    string Title => Describe();      // default property

    [NoForward]
    void Reset() { }                 // stays reachable only through the interface
}

public class User(int id) : IEntity<int> {
    public int Id { get; } = id;
}

public class Admin(int id) : IEntity<int> {
    public int Id { get; } = id;
    public string Describe() => $"admin #{Id}";   // the class member wins
}
```

```csharp
User user = new(1);

user.Describe();   // "#1"      before: error CS1061, needed ((IEntity<int>)user).Describe()
user.Title;        // "#1"
user.Reset();      // error CS1061, [NoForward]

new Admin(2).Describe();                  // "admin #2"
((IEntity<int>)new Admin(2)).Describe();  // "admin #2", the most specific implementation always runs
```

#### Interfaces you do not own

```csharp
[assembly: ForwardersFor(typeof(IThatInterface))]          // [assembly: ForwardersFor(typeof(IDictionary<,>))] for a generic one
```

Forwarders made this way are `internal`: they exist for your assembly and do not become part of its API.

Requires C# 15 (`<LangVersion>preview</LangVersion>`).

#### Known limits

- A generic method of a generic interface cannot be called with explicit type arguments on a class (`CS1061`); call it through the interface or let the type arguments be inferred.
- Forwarders are extensions of the interface, so calling one on a struct boxes it.
