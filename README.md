# json5-dotnet

**English** | [简体中文](README.zh-CN.md)

[![Build Status](https://travis-ci.org/json5/json5-dotnet.svg?branch=master)](https://travis-ci.org/json5/json5-dotnet)

The official implementation of [JSON5](https://json5.github.io/json5-spec/) for
the .NET Framework. It parses, generates and formats JSON5, and can also map
JSON5 text onto strongly typed CLR objects.

The library targets `netstandard2.0`, so it works on .NET Framework, .NET Core
and .NET 5+.

## Supported JSON5 features

- Object keys without quotes (including ECMAScript 5 identifier names)
- Single- and double-quoted strings with escapes
- Multi-line strings via backslash continuation
- Hexadecimal numbers (`0xFF`), leading/trailing decimal points and `+` signs
- `Infinity`, `-Infinity` and `NaN`
- Comments (single-line `//` and multi-line `/* */`)
- Trailing commas in objects and arrays
- Whitespace variations

## Installation

Install the package from NuGet:

```
dotnet add package Json5
```

Or add a project reference to `Json5/Json5.csproj` and use the `Json5`
namespace.

## Quick start

```csharp
using Json5;

// Parse JSON5 (including comments, unquoted keys and trailing commas).
Json5Value value = Json5.Parse(@"
{
    // a comment
    unquoted: 'and you can quote me on that',
    hex: 0xDEADBEEF,
    trailing: [1, 2, 3,],
}");

Console.WriteLine(value["unquoted"]);   // 'and you can quote me on that'
Console.WriteLine(value["hex"]);        // 3735928559

// Generate JSON5.
Json5Object obj = new Json5Object
{
    { "name", "json5" },
    { "count", 3 },
};

string text = Json5.Stringify(obj, space: 2);
```

## Parsing and generating

### Parsing

```csharp
Json5Value Parse(string text, Func<...> reviver = null)
```

`Json5.Parse` reads a single JSON5 value. Pass a `reviver` to transform values
as the tree is walked (like `JSON.parse` in JavaScript). Returning `null` from
the reviver removes the corresponding object property.

```csharp
Json5Value v = Json5.Parse("{ a: 1, b: 2 }", (key, value) =>
    key == "a" ? new Json5Number((double)value * 10) : value);
```

### Generating

`Json5.Stringify` has overloads that accept:

- a `replacer` delegate (`Func<string, Json5Value, Json5Value>` or the
  container-aware `Func<Json5Container, string, Json5Value, Json5Value>`),
- a `space` argument as an `int` (0–10) or a `string`,
- an array of property names to keep (a whitelist).

```csharp
string compact = Json5.Stringify(obj);
string pretty  = Json5.Stringify(obj, 4);
string only   = Json5.Stringify(obj, new[] { "name" }, space: 2);
```

## Working with values

Every parsed value is a `Json5Value`. The concrete types are `Json5Object`,
`Json5Array`, `Json5String`, `Json5Number`, `Json5Boolean`, `Json5Null` and
`Json5Date`; `Json5Type` enumerates them.

`Json5Object` preserves insertion order. Both containers support indexers and
implicit conversions make construction terse:

```csharp
Json5Object person = new Json5Object();
person["name"] = "Ada";          // string -> Json5String
person["age"]  = 36;             // double -> Json5Number
person["admin"] = true;          // bool   -> Json5Boolean

Json5Array list = new Json5Array { 1, 2, 3 };

string name  = (string)person["name"];   // explicit conversion back
double age   = (double)person["age"];
```

## Serialization to strongly typed objects

`Json5Serializer` maps JSON5 onto CLR types by reflection. Use
`Json5PropertyAttribute` to rename, ignore or conditionally omit members.

```csharp
public class Person
{
    [Json5Property("full_name")]
    public string FullName { get; set; }

    [Json5Property(OmitIfDefault = true)]
    public int Age { get; set; }
}

Person p = Json5Serializer.Deserialize<Person>("{ full_name: 'Ada', age: 36 }");

string json5 = Json5Serializer.Serialize(p, new Json5SerializeOptions
{
    IndentWidth = 2,
});
```

Supported target types include primitives, `string`, `char`, enums, `Guid`,
`DateTime`/`DateTimeOffset`, `byte[]` (base64), arrays, `List<T>` and other
common collection interfaces, and `Dictionary<string, TValue>`. Internal
members are also mapped when decorated with `Json5PropertyAttribute`.
`Json5Serializer.Populate` copies an object value onto an existing instance.

## Streaming multiple values

`Json5Reader` reads whitespace- or comment-separated top-level values one at a
time, which is useful for newline-delimited JSON5:

```csharp
var reader = new Json5Reader("{ a: 1 }\n{ b: 2 }");
foreach (Json5Value item in reader.ReadAll())
    Console.WriteLine(item);
```

## Formatting

- `Json5Formatter` re-lays out JSON5 text while preserving comments and the
  original spelling of values (quotes, unquoted keys, hex numbers).
- `JsonFormatter` normalizes JSON5 input into strict JSON output (double-quoted
  keys and strings, no comments, no trailing commas, no `NaN`/`Infinity`).

Both expose `Format`, `FormatFile` (returns the formatted text) and
`FormatFileInPlace` (rewrites the file as UTF-8 without a BOM), and accept
`Json5FormatOptions`:

```csharp
string json5 = Json5Formatter.Format("{a:1,b:[2,3]}", new Json5FormatOptions
{
    IndentWidth = 2,
    IndentChar = ' ',
});

string json = JsonFormatter.Format("{a:1}"); // -> "{ ... }" strict JSON
```

## Exceptions

- `Json5ParsingException` — base class for parsing errors; carries `Line` and
  `Column`.
- `Json5UnexpectedInputException` / `Json5UnexpectedEndOfInputException` —
  specific parsing failures.
- `Json5SerializationException` — type-mapping and serialization failures.

## Building and testing

```bash
dotnet build Json5.sln
dotnet test Json5.Tests/Json5.Tests.csproj
```

## License

[MIT](LICENSE)
