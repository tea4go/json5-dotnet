# json5-dotnet

[English](README.md) | **简体中文**

[![Build Status](https://travis-ci.org/json5/json5-dotnet.svg?branch=master)](https://travis-ci.org/json5/json5-dotnet)

[JSON5](https://json5.github.io/json5-spec/) 的官方 .NET 实现。它可以解析、生成和格式化
JSON5，也能把 JSON5 文本映射为强类型的 CLR 对象。

本库面向 `netstandard2.0`，因此可用于 .NET Framework、.NET Core 和 .NET 5+。

## 支持的 JSON5 特性

- 不带引号的对象键（含 ECMAScript 5 标识符名）
- 单引号和双引号字符串及其转义
- 通过反斜杠续行的多行字符串
- 十六进制数字（`0xFF`）、前导/尾随小数点以及 `+` 号
- `Infinity`、`-Infinity` 和 `NaN`
- 注释（单行 `//` 与多行 `/* */`）
- 对象和数组中的尾随逗号
- 多种空白字符

## 安装

从 NuGet 安装：

```
dotnet add package Json5
```

或添加对 `Json5/Json5.csproj` 的项目引用，并使用 `Json5` 命名空间。

## 快速上手

```csharp
using Json5;

// 解析 JSON5（支持注释、无引号键和尾随逗号）。
Json5Value value = Json5.Parse(@"
{
    // 注释
    unquoted: 'and you can quote me on that',
    hex: 0xDEADBEEF,
    trailing: [1, 2, 3,],
}");

Console.WriteLine(value["unquoted"]);   // 'and you can quote me on that'
Console.WriteLine(value["hex"]);        // 3735928559

// 生成 JSON5。
Json5Object obj = new Json5Object
{
    { "name", "json5" },
    { "count", 3 },
};

string text = Json5.Stringify(obj, space: 2);
```

## 解析与生成

### 解析

```csharp
Json5Value Parse(string text, Func<...> reviver = null)
```

`Json5.Parse` 读取单个 JSON5 值。传入 `reviver` 可在遍历时转换值（类似 JavaScript 的
`JSON.parse`）；reviver 返回 `null` 会移除对应的对象属性。

```csharp
Json5Value v = Json5.Parse("{ a: 1, b: 2 }", (key, value) =>
    key == "a" ? new Json5Number((double)value * 10) : value);
```

### 生成

`Json5.Stringify` 的多个重载可接受：

- `replacer` 委托（`Func<string, Json5Value, Json5Value>`，或可感知容器的
  `Func<Json5Container, string, Json5Value, Json5Value>`）
- `space` 参数，类型为 `int`（0–10）或 `string`
- 需要保留的属性名数组（白名单）

```csharp
string compact = Json5.Stringify(obj);
string pretty  = Json5.Stringify(obj, 4);
string only   = Json5.Stringify(obj, new[] { "name" }, space: 2);
```

## 使用值对象

每个解析结果都是 `Json5Value`。具体类型有 `Json5Object`、`Json5Array`、`Json5String`、
`Json5Number`、`Json5Boolean`、`Json5Null` 和 `Json5Date`，由枚举 `Json5Type` 表示。

`Json5Object` 保留插入顺序。两个容器都支持索引器，且隐式转换让构造更简洁：

```csharp
Json5Object person = new Json5Object();
person["name"] = "Ada";          // string -> Json5String
person["age"]  = 36;             // double -> Json5Number
person["admin"] = true;          // bool   -> Json5Boolean

Json5Array list = new Json5Array { 1, 2, 3 };

string name  = (string)person["name"];   // 显式转换回原生类型
double age   = (double)person["age"];
```

## 序列化为强类型对象

`Json5Serializer` 通过反射把 JSON5 映射为 CLR 类型。使用 `Json5PropertyAttribute` 可以
重命名、忽略或有条件地省略成员。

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

支持的目标类型包括基元类型、`string`、`char`、枚举、`Guid`、
`DateTime`/`DateTimeOffset`、`byte[]`（base64）、数组、`List<T>` 及其他常见集合接口，
以及 `Dictionary<string, TValue>`。当用 `Json5PropertyAttribute` 标注时，内部成员也会被映射。
`Json5Serializer.Populate` 可把对象值复制到已有实例上。

## 流式读取多个值

`Json5Reader` 逐个读取以空白或注释分隔的顶层值，适用于按行分隔的 JSON5：

```csharp
var reader = new Json5Reader("{ a: 1 }\n{ b: 2 }");
foreach (Json5Value item in reader.ReadAll())
    Console.WriteLine(item);
```

## 格式化

- `Json5Formatter` 重排 JSON5 文本的布局，同时保留注释和值的原始写法（引号、无引号键、
  十六进制数字）。
- `JsonFormatter` 把 JSON5 输入规范化为严格的 JSON 输出（键和字符串为双引号、无注释、
  无尾随逗号、无 `NaN`/`Infinity`）。

两者都提供 `Format`、`FormatFile`（返回格式化后的文本）和 `FormatFileInPlace`
（以不带 BOM 的 UTF-8 重写文件），并接受 `Json5FormatOptions`：

```csharp
string json5 = Json5Formatter.Format("{a:1,b:[2,3]}", new Json5FormatOptions
{
    IndentWidth = 2,
    IndentChar = ' ',
});

string json = JsonFormatter.Format("{a:1}"); // -> 严格 JSON
```

## 异常

- `Json5ParsingException` — 解析错误的基类，携带 `Line` 和 `Column`。
- `Json5UnexpectedInputException` / `Json5UnexpectedEndOfInputException` —
  具体的解析失败。
- `Json5SerializationException` — 类型映射与序列化失败。

## 构建与测试

```bash
dotnet build Json5.sln
dotnet test Json5.Tests/Json5.Tests.csproj
```

## 许可证

[MIT](LICENSE)
