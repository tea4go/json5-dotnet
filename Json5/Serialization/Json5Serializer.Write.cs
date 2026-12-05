using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;

namespace Json5
{
    public static partial class Json5Serializer
    {
        /// <summary>
        /// Serializes an object graph to JSON5 text.
        /// </summary>
        /// <typeparam name="T">The declared type of the value. The runtime type is used for dispatch.</typeparam>
        /// <param name="value">The value to serialize.</param>
        /// <param name="options">Formatting options; when <c>null</c>, compact output is produced.</param>
        /// <returns>The JSON5 representation of <paramref name="value"/>.</returns>
        public static string Serialize<T>(T value, Json5SerializeOptions options = null)
        {
            Json5EncodingWriter writer = new Json5EncodingWriter(options ?? new Json5SerializeOptions());
            writer.WriteValue(value, "$", 0);
            return writer.ToString();
        }

        private sealed class Json5EncodingWriter
        {
            private static readonly ConcurrentDictionary<Type, EncodingMember[]> MemberCache =
                new ConcurrentDictionary<Type, EncodingMember[]>();

            private readonly StringBuilder output = new StringBuilder();
            private readonly Json5SerializeOptions options;
            private readonly string indentUnit;
            private readonly bool pretty;
            private readonly HashSet<object> ancestors = new HashSet<object>(ReferenceComparer.Instance);

            internal Json5EncodingWriter(Json5SerializeOptions options)
            {
                this.options = options;

                int width = options.IndentWidth;
                if (width < 0)
                    width = 0;
                if (width > 10)
                    width = 10;

                char indentChar = options.IndentChar == '\0' ? ' ' : options.IndentChar;
                this.indentUnit = new string(indentChar, width);
                this.pretty = width > 0;
            }

            public override string ToString()
            {
                return this.output.ToString();
            }

            internal void WriteValue(object value, string path, int depth)
            {
                if (value == null)
                {
                    this.output.Append("null");
                    return;
                }

                Json5Value json5Value = value as Json5Value;
                if (json5Value != null)
                {
                    this.WriteJson5Value(json5Value, path, depth);
                    return;
                }

                if (value is string)
                {
                    this.WriteString((string)value);
                    return;
                }

                if (value is char)
                {
                    this.WriteString(value.ToString());
                    return;
                }

                if (value is bool)
                {
                    this.output.Append((bool)value ? "true" : "false");
                    return;
                }

                Type type = value.GetType();

                if (type.IsEnum)
                {
                    Type underlying = Enum.GetUnderlyingType(type);
                    object numeric = Convert.ChangeType(value, underlying, CultureInfo.InvariantCulture);
                    this.WriteNumber(numeric, Type.GetTypeCode(underlying));
                    return;
                }

                if (IsNumeric(type))
                {
                    this.WriteNumber(value, Type.GetTypeCode(type));
                    return;
                }

                if (value is DateTime)
                {
                    this.WriteString(FormatDateTime((DateTime)value));
                    return;
                }

                if (value is DateTimeOffset)
                {
                    this.WriteString(FormatDateTimeOffset((DateTimeOffset)value));
                    return;
                }

                if (value is Guid)
                {
                    this.WriteString(((Guid)value).ToString("D"));
                    return;
                }

                byte[] bytes = value as byte[];
                if (bytes != null)
                {
                    this.WriteString(Convert.ToBase64String(bytes));
                    return;
                }

                Type dictionaryKeyType;
                if (TryGetDictionaryKeyType(type, out dictionaryKeyType))
                {
                    if (dictionaryKeyType != typeof(string))
                    {
                        throw new Json5SerializationException(string.Format(
                            "Only dictionaries with string keys can be serialized; found {0} at {1}.",
                            dictionaryKeyType.FullName, path));
                    }

                    this.WriteDictionary(value, path, depth);
                    return;
                }

                if (value is IDictionary)
                {
                    this.WriteDictionary(value, path, depth);
                    return;
                }

                if (value is Delegate || value is Type)
                {
                    throw new Json5SerializationException(string.Format(
                        "Values of type {0} cannot be serialized at {1}.", type.FullName, path));
                }

                Array array = value as Array;
                if (array != null)
                {
                    if (array.Rank != 1)
                    {
                        throw new Json5SerializationException(string.Format(
                            "Multi-dimensional arrays are not supported at {0}.", path));
                    }

                    this.WriteSequence(array, path, depth);
                    return;
                }

                IEnumerable enumerable = value as IEnumerable;
                if (enumerable != null)
                {
                    this.WriteSequence(enumerable, path, depth);
                    return;
                }

                this.WriteObject(value, type, path, depth);
            }

            private void WriteJson5Value(Json5Value value, string path, int depth)
            {
                if (value == null || value is Json5Null)
                {
                    this.output.Append("null");
                    return;
                }

                Json5String stringValue = value as Json5String;
                if (stringValue != null)
                {
                    this.WriteString((string)stringValue);
                    return;
                }

                Json5Number numberValue = value as Json5Number;
                if (numberValue != null)
                {
                    string raw = numberValue.Raw;
                    if (!string.IsNullOrEmpty(raw))
                        this.output.Append(raw);
                    else
                        this.WriteNumber((double)numberValue, TypeCode.Double);
                    return;
                }

                Json5Boolean booleanValue = value as Json5Boolean;
                if (booleanValue != null)
                {
                    this.output.Append((bool)booleanValue ? "true" : "false");
                    return;
                }

                Json5Date dateValue = value as Json5Date;
                if (dateValue != null)
                {
                    this.WriteString(FormatDateTimeOffset((DateTimeOffset)dateValue));
                    return;
                }

                Json5Array arrayValue = value as Json5Array;
                if (arrayValue != null)
                {
                    this.WriteSequence(arrayValue, path, depth);
                    return;
                }

                Json5Object objectValue = value as Json5Object;
                if (objectValue != null)
                {
                    this.WriteJson5Object(objectValue, path, depth);
                    return;
                }

                throw new Json5SerializationException(string.Format(
                    "Unsupported JSON5 value type {0} at {1}.", value.GetType().FullName, path));
            }

            private void WriteJson5Object(Json5Object value, string path, int depth)
            {
                List<KeyValuePair<string, object>> entries =
                    new List<KeyValuePair<string, object>>(value.Count);

                foreach (KeyValuePair<string, Json5Value> pair in value)
                    entries.Add(new KeyValuePair<string, object>(pair.Key, pair.Value));

                this.WriteEntries(entries, value, path, depth);
            }

            private void WriteObject(object value, Type type, string path, int depth)
            {
                EncodingMember[] members = MemberCache.GetOrAdd(type, BuildEncodingMembers);
                List<KeyValuePair<string, object>> entries =
                    new List<KeyValuePair<string, object>>(members.Length);

                for (int i = 0; i < members.Length; i++)
                {
                    EncodingMember member = members[i];
                    object memberValue = member.GetValue(value, path);
                    if (member.OmitIfDefault && IsDefaultValue(memberValue, member.MemberType))
                        continue;

                    entries.Add(new KeyValuePair<string, object>(member.Name, memberValue));
                }

                this.WriteEntries(entries, value, path, depth);
            }

            private void WriteDictionary(object dictionary, string path, int depth)
            {
                List<KeyValuePair<string, object>> entries =
                    new List<KeyValuePair<string, object>>();

                IDictionary nonGeneric = dictionary as IDictionary;
                if (nonGeneric != null)
                {
                    foreach (DictionaryEntry entry in nonGeneric)
                    {
                        string key = entry.Key as string;
                        if (key == null)
                        {
                            throw new Json5SerializationException(string.Format(
                                "Only dictionaries with string keys can be serialized; found {0} at {1}.",
                                entry.Key == null ? "null" : entry.Key.GetType().FullName, path));
                        }

                        entries.Add(new KeyValuePair<string, object>(key, entry.Value));
                    }
                }
                else
                {
                    foreach (object item in (IEnumerable)dictionary)
                    {
                        Type itemType = item.GetType();
                        PropertyInfo keyProperty = itemType.GetProperty("Key");
                        PropertyInfo valueProperty = itemType.GetProperty("Value");
                        string key = (string)keyProperty.GetValue(item, null);
                        entries.Add(new KeyValuePair<string, object>(
                            key, valueProperty.GetValue(item, null)));
                    }
                }

                entries.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
                this.WriteEntries(entries, dictionary, path, depth);
            }

            private void WriteSequence(IEnumerable sequence, string path, int depth)
            {
                this.Enter(sequence, path);
                try
                {
                    this.output.Append('[');
                    bool any = false;
                    int index = 0;

                    foreach (object item in sequence)
                    {
                        if (any)
                            this.output.Append(',');

                        if (this.pretty)
                        {
                            this.output.Append('\n');
                            this.AppendIndent(depth + 1);
                        }

                        this.WriteValue(item, path + "[" + index.ToString(CultureInfo.InvariantCulture) + "]", depth + 1);
                        any = true;
                        index++;
                    }

                    if (!any)
                    {
                        this.output.Append(']');
                        return;
                    }

                    if (this.pretty)
                    {
                        this.output.Append(',');
                        this.output.Append('\n');
                        this.AppendIndent(depth);
                    }

                    this.output.Append(']');
                }
                finally
                {
                    this.ancestors.Remove(sequence);
                }
            }

            private void WriteEntries(IEnumerable<KeyValuePair<string, object>> entries, object owner, string path, int depth)
            {
                this.Enter(owner, path);
                try
                {
                    this.output.Append('{');
                    bool any = false;

                    foreach (KeyValuePair<string, object> entry in entries)
                    {
                        if (any)
                            this.output.Append(',');

                        if (this.pretty)
                        {
                            this.output.Append('\n');
                            this.AppendIndent(depth + 1);
                        }

                        this.WriteKey(entry.Key);
                        this.output.Append(':');
                        if (this.pretty)
                            this.output.Append(' ');

                        this.WriteValue(entry.Value, path + "." + entry.Key, depth + 1);
                        any = true;
                    }

                    if (!any)
                    {
                        this.output.Append('}');
                        return;
                    }

                    if (this.pretty)
                    {
                        this.output.Append(',');
                        this.output.Append('\n');
                        this.AppendIndent(depth);
                    }

                    this.output.Append('}');
                }
                finally
                {
                    this.ancestors.Remove(owner);
                }
            }

            private void WriteKey(string key)
            {
                if (Json5Object.IsValidIdentifierName(key))
                    this.output.Append(key);
                else
                    this.output.Append(Json5.QuoteString(key));
            }

            private void WriteString(string value)
            {
                if (this.options.Backticks && value.IndexOf('`') < 0 && !ContainsLoneSurrogate(value))
                {
                    this.output.Append('`');
                    this.output.Append(value);
                    this.output.Append('`');
                    return;
                }

                this.output.Append(Json5.QuoteString(value));
            }

            private static bool ContainsLoneSurrogate(string value)
            {
                for (int i = 0; i < value.Length; i++)
                {
                    if (char.IsHighSurrogate(value[i]) &&
                        i + 1 < value.Length && char.IsLowSurrogate(value[i + 1]))
                    {
                        i++;
                        continue;
                    }

                    if (char.IsSurrogate(value[i]))
                        return true;
                }

                return false;
            }

            private void WriteNumber(object value, TypeCode typeCode)
            {
                switch (typeCode)
                {
                    case TypeCode.Single:
                        this.output.Append(FormatSingle((float)value));
                        return;

                    case TypeCode.Double:
                        this.output.Append(FormatDouble((double)value));
                        return;

                    case TypeCode.Decimal:
                        this.output.Append(((decimal)value).ToString(CultureInfo.InvariantCulture));
                        return;

                    default:
                        this.output.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
                        return;
                }
            }

            private static string FormatSingle(float value)
            {
                if (float.IsNaN(value))
                    return "NaN";
                if (float.IsPositiveInfinity(value))
                    return "Infinity";
                if (float.IsNegativeInfinity(value))
                    return "-Infinity";

                return RenderFloat(ShortestRoundTrip(value), ShouldUseExponent(value));
            }

            private static string FormatDouble(double value)
            {
                if (double.IsNaN(value))
                    return "NaN";
                if (double.IsPositiveInfinity(value))
                    return "Infinity";
                if (double.IsNegativeInfinity(value))
                    return "-Infinity";

                return RenderFloat(ShortestRoundTrip(value), ShouldUseExponent(value));
            }

            private static bool ShouldUseExponent(double value)
            {
                double magnitude = Math.Abs(value);
                return value != 0 && (magnitude < 1e-6 || magnitude >= 1e21);
            }

            private static string ShortestRoundTrip(double value)
            {
                for (int precision = 1; precision <= 17; precision++)
                {
                    string text = value.ToString(
                        "G" + precision.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
                    double parsed;
                    if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed) &&
                        parsed == value)
                    {
                        return text;
                    }
                }

                return value.ToString("G17", CultureInfo.InvariantCulture);
            }

            private static string ShortestRoundTrip(float value)
            {
                for (int precision = 1; precision <= 9; precision++)
                {
                    string text = value.ToString(
                        "G" + precision.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
                    float parsed;
                    if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed) &&
                        parsed == value)
                    {
                        return text;
                    }
                }

                return value.ToString("G9", CultureInfo.InvariantCulture);
            }

            private static string RenderFloat(string text, bool useExponent)
            {
                int start = 0;
                string sign = "";
                if (text.Length > 0 && (text[0] == '-' || text[0] == '+'))
                {
                    if (text[0] == '-')
                        sign = "-";
                    start = 1;
                }

                int exponentIndex = -1;
                for (int i = start; i < text.Length; i++)
                {
                    if (text[i] == 'E' || text[i] == 'e')
                    {
                        exponentIndex = i;
                        break;
                    }
                }

                string mantissa = exponentIndex >= 0
                    ? text.Substring(start, exponentIndex - start)
                    : text.Substring(start);

                int exponent = 0;
                if (exponentIndex >= 0)
                {
                    int.TryParse(text.Substring(exponentIndex + 1), NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out exponent);
                }

                int dot = mantissa.IndexOf('.');
                string rawDigits = dot >= 0 ? mantissa.Remove(dot, 1) : mantissa;
                int decimalPosition = dot >= 0 ? dot : mantissa.Length;

                int firstNonZero = 0;
                while (firstNonZero < rawDigits.Length && rawDigits[firstNonZero] == '0')
                    firstNonZero++;

                if (firstNonZero == rawDigits.Length)
                    return sign + "0";

                string digits = rawDigits.Substring(firstNonZero);
                decimalPosition = decimalPosition - firstNonZero + exponent;

                if (!useExponent)
                {
                    if (decimalPosition <= 0)
                        return sign + "0." + new string('0', -decimalPosition) + digits;

                    if (decimalPosition >= digits.Length)
                        return sign + digits + new string('0', decimalPosition - digits.Length);

                    return sign + digits.Substring(0, decimalPosition) + "." +
                        digits.Substring(decimalPosition);
                }

                int decimalExponent = decimalPosition - 1;
                string fraction = digits.Length > 1 ? digits.Substring(1).TrimEnd('0') : "";
                string mantissaText = fraction.Length > 0
                    ? digits[0] + "." + fraction
                    : digits[0].ToString();
                string exponentText = Math.Abs(decimalExponent).ToString(CultureInfo.InvariantCulture);

                return sign + mantissaText + "e" + (decimalExponent >= 0 ? "+" : "-") + exponentText;
            }

            private static string FormatDateTime(DateTime value)
            {
                string text = value.ToString(
                    "yyyy'-'MM'-'dd'T'HH':'mm':'ss", CultureInfo.InvariantCulture);
                long fraction = value.Ticks % TimeSpan.TicksPerSecond;
                if (fraction != 0)
                    text += "." + fraction.ToString("D7", CultureInfo.InvariantCulture).TrimEnd('0');

                if (value.Kind == DateTimeKind.Utc)
                    return text + "Z";

                if (value.Kind == DateTimeKind.Local)
                    return text + FormatOffset(TimeZoneInfo.Local.GetUtcOffset(value));

                return text;
            }

            private static string FormatDateTimeOffset(DateTimeOffset value)
            {
                string text = value.ToString(
                    "yyyy'-'MM'-'dd'T'HH':'mm':'ss", CultureInfo.InvariantCulture);
                long fraction = value.Ticks % TimeSpan.TicksPerSecond;
                if (fraction != 0)
                    text += "." + fraction.ToString("D7", CultureInfo.InvariantCulture).TrimEnd('0');

                return text + FormatOffset(value.Offset);
            }

            private static string FormatOffset(TimeSpan offset)
            {
                if (offset == TimeSpan.Zero)
                    return "Z";

                string sign = offset < TimeSpan.Zero ? "-" : "+";
                offset = offset.Duration();
                return sign + offset.Hours.ToString("D2", CultureInfo.InvariantCulture) + ":" +
                    offset.Minutes.ToString("D2", CultureInfo.InvariantCulture);
            }

            private static bool IsDefaultValue(object value, Type memberType)
            {
                if (value == null)
                    return true;

                Type type = Nullable.GetUnderlyingType(memberType) ?? memberType;

                if (type == typeof(string))
                    return ((string)value).Length == 0;

                if (type == typeof(bool))
                    return !(bool)value;

                if (type == typeof(char))
                    return (char)value == '\0';

                if (type.IsEnum)
                {
                    Type underlying = Enum.GetUnderlyingType(type);
                    object numeric = Convert.ChangeType(value, underlying, CultureInfo.InvariantCulture);
                    return IsZeroNumber(numeric, Type.GetTypeCode(underlying));
                }

                switch (Type.GetTypeCode(type))
                {
                    case TypeCode.SByte:
                    case TypeCode.Byte:
                    case TypeCode.Int16:
                    case TypeCode.UInt16:
                    case TypeCode.Int32:
                    case TypeCode.UInt32:
                    case TypeCode.Int64:
                    case TypeCode.UInt64:
                    case TypeCode.Single:
                    case TypeCode.Double:
                    case TypeCode.Decimal:
                        return IsZeroNumber(value, Type.GetTypeCode(type));
                }

                Array array = value as Array;
                if (array != null)
                    return array.Length == 0;

                ICollection collection = value as ICollection;
                if (collection != null)
                    return collection.Count == 0;

                return false;
            }

            private static bool IsZeroNumber(object value, TypeCode typeCode)
            {
                switch (typeCode)
                {
                    case TypeCode.SByte:
                        return (sbyte)value == 0;
                    case TypeCode.Byte:
                        return (byte)value == 0;
                    case TypeCode.Int16:
                        return (short)value == 0;
                    case TypeCode.UInt16:
                        return (ushort)value == 0;
                    case TypeCode.Int32:
                        return (int)value == 0;
                    case TypeCode.UInt32:
                        return (uint)value == 0;
                    case TypeCode.Int64:
                        return (long)value == 0;
                    case TypeCode.UInt64:
                        return (ulong)value == 0;
                    case TypeCode.Single:
                        return (float)value == 0f;
                    case TypeCode.Double:
                        return (double)value == 0d;
                    case TypeCode.Decimal:
                        return (decimal)value == 0m;
                }

                return false;
            }

            private static EncodingMember[] BuildEncodingMembers(Type type)
            {
                List<EncodingMember> members = new List<EncodingMember>();
                HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);

                List<FieldInfo> fields = new List<FieldInfo>(type.GetFields(
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic));
                fields.Sort((a, b) => GetMetadataToken(a).CompareTo(GetMetadataToken(b)));

                foreach (FieldInfo field in fields)
                {
                    if (field.IsStatic || field.IsLiteral)
                        continue;

                    Json5PropertyAttribute attribute = GetAttribute(field);
                    if (attribute != null && attribute.Ignore)
                        continue;

                    if (!field.IsPublic && attribute == null)
                        continue;

                    string name = attribute != null && attribute.Name != null ? attribute.Name : field.Name;
                    if (!names.Add(name))
                    {
                        throw new Json5SerializationException(string.Format(
                            "More than one member maps to the name '{0}' on {1}.", name, type.FullName));
                    }

                    members.Add(new EncodingMember
                    {
                        Name = name,
                        MemberType = field.FieldType,
                        Field = field,
                        OmitIfDefault = attribute != null && attribute.OmitIfDefault,
                    });
                }

                List<PropertyInfo> properties = new List<PropertyInfo>(type.GetProperties(
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic));
                properties.Sort((a, b) => GetMetadataToken(a).CompareTo(GetMetadataToken(b)));

                foreach (PropertyInfo property in properties)
                {
                    if (property.GetIndexParameters().Length != 0)
                        continue;

                    MethodInfo getter = property.GetGetMethod(true);
                    if (getter == null || getter.IsStatic)
                        continue;

                    Json5PropertyAttribute attribute = GetAttribute(property);
                    if (attribute != null && attribute.Ignore)
                        continue;

                    MethodInfo setter = property.GetSetMethod(true);
                    bool isPublic = getter.IsPublic || (setter != null && setter.IsPublic);
                    if (!isPublic && attribute == null)
                        continue;

                    string name = attribute != null && attribute.Name != null ? attribute.Name : property.Name;
                    if (!names.Add(name))
                    {
                        throw new Json5SerializationException(string.Format(
                            "More than one member maps to the name '{0}' on {1}.", name, type.FullName));
                    }

                    members.Add(new EncodingMember
                    {
                        Name = name,
                        MemberType = property.PropertyType,
                        Property = property,
                        OmitIfDefault = attribute != null && attribute.OmitIfDefault,
                    });
                }

                return members.ToArray();
            }

            private static int GetMetadataToken(MemberInfo member)
            {
                try
                {
                    return member.MetadataToken;
                }
                catch (InvalidOperationException)
                {
                    return 0;
                }
            }

            private static bool TryGetDictionaryKeyType(Type type, out Type keyType)
            {
                keyType = null;

                Type[] interfaces = type.GetInterfaces();
                for (int i = 0; i < interfaces.Length; i++)
                {
                    Type candidate = interfaces[i];
                    if (!candidate.IsGenericType)
                        continue;

                    Type definition = candidate.GetGenericTypeDefinition();
                    if (definition == typeof(IDictionary<,>) ||
                        definition == typeof(IReadOnlyDictionary<,>))
                    {
                        keyType = candidate.GetGenericArguments()[0];
                        return true;
                    }
                }

                return false;
            }

            private void Enter(object value, string path)
            {
                if (!this.ancestors.Add(value))
                {
                    throw new Json5SerializationException(string.Format(
                        "A circular reference was detected at {0}.", path));
                }
            }

            private void AppendIndent(int depth)
            {
                for (int i = 0; i < depth; i++)
                    this.output.Append(this.indentUnit);
            }

            private sealed class EncodingMember
            {
                public string Name;
                public Type MemberType;
                public FieldInfo Field;
                public PropertyInfo Property;
                public bool OmitIfDefault;

                internal object GetValue(object target, string path)
                {
                    try
                    {
                        if (this.Field != null)
                            return this.Field.GetValue(target);

                        return this.Property.GetValue(target, null);
                    }
                    catch (TargetInvocationException ex)
                    {
                        throw new Json5SerializationException(string.Format(
                            "Failed to read '{0}' at {1}.", this.Name, path), ex.InnerException ?? ex);
                    }
                }
            }

            private sealed class ReferenceComparer : IEqualityComparer<object>
            {
                internal static readonly ReferenceComparer Instance = new ReferenceComparer();

                bool IEqualityComparer<object>.Equals(object x, object y)
                {
                    return ReferenceEquals(x, y);
                }

                int IEqualityComparer<object>.GetHashCode(object obj)
                {
                    return RuntimeHelpers.GetHashCode(obj);
                }
            }
        }
    }
}
