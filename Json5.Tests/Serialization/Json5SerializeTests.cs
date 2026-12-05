using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Json5.Tests.Serialization
{
    [TestClass]
    public class Json5SerializeTests
    {
        public enum Color
        {
            Red,
            Green,
            Blue,
        }

        public class CompactModel
        {
            public string Name;
            public int Age;
            public bool Active;
        }

        public class EmptyModel
        {
        }

        public class AttributeModel
        {
            [Json5Property("full_name")]
            public string Name;

            [Json5Property(Ignore = true)]
            public int Ignored;

            [Json5Property(OmitIfDefault = true)]
            public int Count;

            [Json5Property(OmitIfDefault = true)]
            public string Note;

            [Json5Property(OmitIfDefault = true)]
            public List<int> Items;

            [Json5Property(OmitIfDefault = true)]
            public bool Flag;

            [Json5Property(OmitIfDefault = true)]
            public int? Optional;
        }

        public class HyphenModel
        {
            [Json5Property("a-b")]
            public int Value;
        }

        public class PrivateModel
        {
            [Json5Property("secret")]
            private int hidden = 5;

            public int ReadHidden()
            {
                return this.hidden;
            }
        }

        public class Node
        {
            public string Name;
            public Node Next;
        }

        public class SharedHolder
        {
            public Node Left;
            public Node Right;
        }

        public interface IShape
        {
        }

        public class Circle : IShape
        {
            public int Radius;
        }

        public class ShapeHolder
        {
            public IShape Shape;
        }

        public class Child
        {
            public string Label;
        }

        public class RoundTripModel
        {
            public string Name;
            public int Count;
            public bool Active;
            public double Ratio;
            public Color Color;
            public DateTimeOffset When;
            public Guid Id;
            public byte[] Data;
            public List<int> Numbers;
            public Dictionary<string, int> Map;
            public Child Child;
        }

        [TestMethod]
        public void SerializesCompactObjectTest()
        {
            var model = new CompactModel { Name = "Ada", Age = 36, Active = true };

            Assert.AreEqual("{Name:'Ada',Age:36,Active:true}", Json5Serializer.Serialize(model));
        }

        [TestMethod]
        public void SerializesStringQuotingTest()
        {
            Assert.AreEqual("'plain'", Json5Serializer.Serialize("plain"));
            Assert.AreEqual("\"a'b\"", Json5Serializer.Serialize("a'b"));
            Assert.AreEqual("'a\"b'", Json5Serializer.Serialize("a\"b"));
            Assert.AreEqual("'a\\nb'", Json5Serializer.Serialize("a\nb"));
            Assert.AreEqual("'x'", Json5Serializer.Serialize('x'));
            Assert.AreEqual("'\\0'", Json5Serializer.Serialize('\0'));
        }

        [TestMethod]
        public void SerializesNumbersTest()
        {
            Assert.AreEqual("9007199254740993", Json5Serializer.Serialize(9007199254740993L));
            Assert.AreEqual("0.1", Json5Serializer.Serialize(0.1m));
            Assert.AreEqual("1.5", Json5Serializer.Serialize(1.5f));
            Assert.AreEqual("0.000001", Json5Serializer.Serialize(1e-6));
            Assert.AreEqual("1e-7", Json5Serializer.Serialize(1e-7));
            Assert.AreEqual("1e+21", Json5Serializer.Serialize(1e21));
            Assert.AreEqual("1.5e+21", Json5Serializer.Serialize(1.5e21));
            Assert.AreEqual("100000000000000000000", Json5Serializer.Serialize(1e20));
            Assert.AreEqual("-0", Json5Serializer.Serialize(-0.0));
            Assert.AreEqual("NaN", Json5Serializer.Serialize(double.NaN));
            Assert.AreEqual("Infinity", Json5Serializer.Serialize(double.PositiveInfinity));
            Assert.AreEqual("-Infinity", Json5Serializer.Serialize(float.NegativeInfinity));
            Assert.AreEqual("2", Json5Serializer.Serialize(Color.Blue));
        }

        [TestMethod]
        public void SerializesDatesTest()
        {
            Assert.AreEqual("'2020-01-02T03:04:05Z'",
                Json5Serializer.Serialize(new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc)));
            Assert.AreEqual("'2020-01-02T03:04:05.123Z'",
                Json5Serializer.Serialize(new DateTime(2020, 1, 2, 3, 4, 5, 123, DateTimeKind.Utc)));
            Assert.AreEqual("'2020-01-02T03:04:05'",
                Json5Serializer.Serialize(new DateTime(2020, 1, 2, 3, 4, 5)));
            Assert.AreEqual("'2020-01-02T03:04:05+08:00'",
                Json5Serializer.Serialize(new DateTimeOffset(2020, 1, 2, 3, 4, 5, TimeSpan.FromHours(8))));
            Assert.AreEqual("'2020-01-02T03:04:05Z'",
                Json5Serializer.Serialize(new DateTimeOffset(2020, 1, 2, 3, 4, 5, TimeSpan.Zero)));
        }

        [TestMethod]
        public void SerializesDateRoundTripTest()
        {
            var utc = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            DateTime utcBack = Json5Serializer.Deserialize<DateTime>(Json5Serializer.Serialize(utc));

            Assert.AreEqual(DateTimeKind.Utc, utcBack.Kind);
            Assert.AreEqual(utc, utcBack);

            var offset = new DateTimeOffset(2020, 1, 2, 3, 4, 5, TimeSpan.FromHours(8));
            Assert.AreEqual(offset,
                Json5Serializer.Deserialize<DateTimeOffset>(Json5Serializer.Serialize(offset)));
        }

        [TestMethod]
        public void SerializesGuidAndBytesTest()
        {
            var guid = Guid.Parse("d3b07384-d9a1-4f6b-8a1f-2b3c4d5e6f70");
            Assert.AreEqual("'d3b07384-d9a1-4f6b-8a1f-2b3c4d5e6f70'", Json5Serializer.Serialize(guid));

            byte[] bytes = new byte[] { 1, 2, 3 };
            string text = Json5Serializer.Serialize(bytes);

            Assert.AreEqual("'AQID'", text);
            CollectionAssert.AreEqual(bytes, Json5Serializer.Deserialize<byte[]>(text));
            CollectionAssert.AreEqual(bytes, Json5Serializer.Deserialize<byte[]>("[1,2,3]"));
        }

        [TestMethod]
        public void SerializesAttributeNameAndOmitTest()
        {
            var model = new AttributeModel { Name = "Ada", Ignored = 5 };
            Assert.AreEqual("{full_name:'Ada'}", Json5Serializer.Serialize(model));

            model = new AttributeModel
            {
                Name = "Ada",
                Ignored = 5,
                Count = 3,
                Note = "x",
                Items = new List<int> { 1 },
                Flag = true,
                Optional = 7,
            };
            Assert.AreEqual(
                "{full_name:'Ada',Count:3,Note:'x',Items:[1],Flag:true,Optional:7}",
                Json5Serializer.Serialize(model));

            model = new AttributeModel { Name = "Ada", Items = new List<int>() };
            Assert.AreEqual("{full_name:'Ada'}", Json5Serializer.Serialize(model));
        }

        [TestMethod]
        public void SerializesPrivateAttributedMemberTest()
        {
            Assert.AreEqual("{secret:5}", Json5Serializer.Serialize(new PrivateModel()));
        }

        [TestMethod]
        public void SerializesCollectionsTest()
        {
            Assert.AreEqual("[1,2,3]", Json5Serializer.Serialize(new List<int> { 1, 2, 3 }));
            Assert.AreEqual("[]", Json5Serializer.Serialize(new List<int>()));
            Assert.AreEqual("[1,2]", Json5Serializer.Serialize(new[] { 1, 2 }));
        }

        [TestMethod]
        public void SerializesDictionariesTest()
        {
            var map = new Dictionary<string, int> { { "b", 2 }, { "a", 1 }, { "10", 10 } };
            Assert.AreEqual("{'10':10,a:1,b:2}", Json5Serializer.Serialize(map));

            var table = new Hashtable { { "b", 2 }, { "a", 1 } };
            Assert.AreEqual("{a:1,b:2}", Json5Serializer.Serialize(table));

            Assert.ThrowsException<Json5SerializationException>(
                () => Json5Serializer.Serialize(new Dictionary<int, int> { { 1, 2 } }));
            Assert.ThrowsException<Json5SerializationException>(
                () => Json5Serializer.Serialize(new Hashtable { { 1, 2 } }));
        }

        [TestMethod]
        public void SerializesPrettyTest()
        {
            var model = new CompactModel { Name = "Ada", Age = 36, Active = true };
            var options = new Json5SerializeOptions { IndentWidth = 2 };

            Assert.AreEqual(
                "{\n  Name: 'Ada',\n  Age: 36,\n  Active: true,\n}",
                Json5Serializer.Serialize(model, options));
            Assert.AreEqual("{}", Json5Serializer.Serialize(new EmptyModel(), options));
            Assert.AreEqual("[]", Json5Serializer.Serialize(new List<int>(), options));
        }

        [TestMethod]
        public void SerializesTabIndentTest()
        {
            var options = new Json5SerializeOptions { IndentWidth = 1, IndentChar = '\t' };
            string text = Json5Serializer.Serialize(new CompactModel { Name = "Ada" }, options);

            Assert.IsTrue(text.Contains("\n\tName: 'Ada'"));
        }

        [TestMethod]
        public void SerializesBackticksTest()
        {
            var options = new Json5SerializeOptions { Backticks = true };

            Assert.AreEqual("`C:\\temp\\file`", Json5Serializer.Serialize("C:\\temp\\file", options));
            Assert.AreEqual("'a`b'", Json5Serializer.Serialize("a`b", options));
            Assert.AreEqual("{'a-b':1}", Json5Serializer.Serialize(new HyphenModel { Value = 1 }, options));
        }

        [TestMethod]
        public void SerializesCircularReferenceThrowsTest()
        {
            var node = new Node { Name = "a" };
            node.Next = node;

            Assert.ThrowsException<Json5SerializationException>(() => Json5Serializer.Serialize(node));
        }

        [TestMethod]
        public void SerializesSharedReferenceTest()
        {
            var shared = new Node { Name = "s" };
            var holder = new SharedHolder { Left = shared, Right = shared };

            Assert.AreEqual(
                "{Left:{Name:'s',Next:null},Right:{Name:'s',Next:null}}",
                Json5Serializer.Serialize(holder));
        }

        [TestMethod]
        public void SerializesRuntimeTypeTest()
        {
            var holder = new ShapeHolder { Shape = new Circle { Radius = 2 } };

            Assert.AreEqual("{Shape:{Radius:2}}", Json5Serializer.Serialize(holder));
            Assert.AreEqual("{Radius:2}", Json5Serializer.Serialize<object>(new Circle { Radius = 2 }));
        }

        [TestMethod]
        public void SerializesJson5ValueTest()
        {
            Json5Value value = Json5.Parse("{a:0x10,b:[1,2]}");

            Assert.AreEqual("{a:0x10,b:[1,2]}", Json5Serializer.Serialize(value));
            Assert.AreEqual(
                "{\n  a: 0x10,\n  b: [\n    1,\n    2,\n  ],\n}",
                Json5Serializer.Serialize(value, new Json5SerializeOptions { IndentWidth = 2 }));
        }

        [TestMethod]
        public void SerializesNullAndUnsupportedTest()
        {
            Assert.AreEqual("null", Json5Serializer.Serialize<string>(null));
            Assert.AreEqual("null", Json5Serializer.Serialize<object>(null));

            Assert.ThrowsException<Json5SerializationException>(
                () => Json5Serializer.Serialize<Action>(() => { }));
            Assert.ThrowsException<Json5SerializationException>(
                () => Json5Serializer.Serialize(new int[2, 2]));
        }

        [TestMethod]
        public void SerializesInvariantCultureTest()
        {
            CultureInfo previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("de-DE");

                Assert.AreEqual("1.5", Json5Serializer.Serialize(1.5));
                Assert.AreEqual("1.25", Json5Serializer.Serialize(1.25m));
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }

        [TestMethod]
        public void SerializeDeserializeRoundTripTest()
        {
            var model = new RoundTripModel
            {
                Name = "Ada",
                Count = 3,
                Active = true,
                Ratio = 0.25,
                Color = Color.Green,
                When = new DateTimeOffset(2020, 1, 2, 3, 4, 5, TimeSpan.FromHours(8)),
                Id = Guid.Parse("d3b07384-d9a1-4f6b-8a1f-2b3c4d5e6f70"),
                Data = new byte[] { 1, 2, 3 },
                Numbers = new List<int> { 1, 2, 3 },
                Map = new Dictionary<string, int> { { "a", 1 }, { "b", 2 } },
                Child = new Child { Label = "c" },
            };

            RoundTripModel copy = Json5Serializer.Deserialize<RoundTripModel>(
                Json5Serializer.Serialize(model));

            Assert.AreEqual(model.Name, copy.Name);
            Assert.AreEqual(model.Count, copy.Count);
            Assert.AreEqual(model.Active, copy.Active);
            Assert.AreEqual(model.Ratio, copy.Ratio);
            Assert.AreEqual(model.Color, copy.Color);
            Assert.AreEqual(model.When, copy.When);
            Assert.AreEqual(model.Id, copy.Id);
            CollectionAssert.AreEqual(model.Data, copy.Data);
            CollectionAssert.AreEqual(model.Numbers, copy.Numbers);
            Assert.AreEqual(1, copy.Map["a"]);
            Assert.AreEqual(2, copy.Map["b"]);
            Assert.AreEqual(model.Child.Label, copy.Child.Label);
        }
    }
}
