using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Json5.Tests.Serialization
{
    [TestClass]
    public class Json5SerializerTests
    {
        public enum Color
        {
            Red,
            Green,
            Blue,
        }

        public class Person
        {
            public string Name { get; set; }
            public int Age { get; set; }
            public bool Active;
            public double Score { get; set; }
        }

        public class Address
        {
            public string City { get; set; }
        }

        public class Customer
        {
            public string Name { get; set; }
            public Address Address { get; set; }
            public List<int> Scores { get; set; }
            public int[] Tags { get; set; }
            public Dictionary<string, int> Counts { get; set; }
            public Color Favorite { get; set; }
            public int? Optional { get; set; }
        }

        public class AttributeModel
        {
            [Json5Property("full_name")]
            public string Name { get; set; }

            [Json5Property(Ignore = true)]
            public int Ignored { get; set; }
        }

        public class LongModel
        {
            public long Value { get; set; }
        }

        public class DecimalModel
        {
            public decimal Value { get; set; }
        }

        public class IntModel
        {
            public int Value { get; set; }
        }

        public class EnumModel
        {
            public Color Value { get; set; }
        }

        public class GuidDateModel
        {
            public Guid Id { get; set; }
            public DateTime When { get; set; }
        }

        [TestMethod]
        public void DeserializesPrimitiveMembersTest()
        {
            var p = Json5Serializer.Deserialize<Person>("{Name:'Ada',Age:36,Active:true,Score:9.5}");
            Assert.AreEqual("Ada", p.Name);
            Assert.AreEqual(36, p.Age);
            Assert.IsTrue(p.Active);
            Assert.AreEqual(9.5, p.Score);
        }

        [TestMethod]
        public void DeserializesNestedAndCollectionsTest()
        {
            var c = Json5Serializer.Deserialize<Customer>(
                "{Name:'Bob',Address:{City:'Paris'},Scores:[1,2,3],Tags:[]," +
                "Counts:{a:1,b:2},Favorite:'Green',Optional:null}");

            Assert.AreEqual("Paris", c.Address.City);
            CollectionAssert.AreEqual(new List<int> { 1, 2, 3 }, c.Scores);
            Assert.AreEqual(0, c.Tags.Length);
            Assert.AreEqual(2, c.Counts["b"]);
            Assert.AreEqual(Color.Green, c.Favorite);
            Assert.IsNull(c.Optional);
        }

        [TestMethod]
        public void UnknownKeysAreIgnoredTest()
        {
            var p = Json5Serializer.Deserialize<Person>("{Name:'x',Unknown:123}");
            Assert.AreEqual("x", p.Name);
        }

        [TestMethod]
        public void CaseInsensitiveFallbackTest()
        {
            var p = Json5Serializer.Deserialize<Person>("{name:'lower'}");
            Assert.AreEqual("lower", p.Name);
        }

        [TestMethod]
        public void AttributeNameAndIgnoreTest()
        {
            var m = Json5Serializer.Deserialize<AttributeModel>("{full_name:'Ada',Ignored:5}");
            Assert.AreEqual("Ada", m.Name);
            Assert.AreEqual(0, m.Ignored);
        }

        [TestMethod]
        public void LargeIntegerKeepsPrecisionTest()
        {
            var m = Json5Serializer.Deserialize<LongModel>("{Value:9007199254740993}");
            Assert.AreEqual(9007199254740993L, m.Value);
        }

        [TestMethod]
        public void DecimalKeepsPrecisionTest()
        {
            var m = Json5Serializer.Deserialize<DecimalModel>("{Value:0.1}");
            Assert.AreEqual(0.1m, m.Value);
        }

        [TestMethod]
        public void HexadecimalNumberConvertsTest()
        {
            var m = Json5Serializer.Deserialize<IntModel>("{Value:0x10}");
            Assert.AreEqual(16, m.Value);
        }

        [TestMethod]
        public void EnumFromStringAndNumberTest()
        {
            Assert.AreEqual(Color.Green, Json5Serializer.Deserialize<EnumModel>("{Value:'Green'}").Value);
            Assert.AreEqual(Color.Blue, Json5Serializer.Deserialize<EnumModel>("{Value:2}").Value);
        }

        [TestMethod]
        public void GuidAndDateTest()
        {
            var m = Json5Serializer.Deserialize<GuidDateModel>(
                "{Id:'d3b07384-d9a1-4f6b-8a1f-2b3c4d5e6f70',When:'2020-01-02T03:04:05.000Z'}");

            Assert.AreEqual(Guid.Parse("d3b07384-d9a1-4f6b-8a1f-2b3c4d5e6f70"), m.Id);
            Assert.AreEqual(new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc), m.When.ToUniversalTime());
        }

        [TestMethod]
        public void NullIntoNonNullableThrowsTest()
        {
            Assert.ThrowsException<Json5SerializationException>(
                () => Json5Serializer.Deserialize<IntModel>("{Value:null}"));
        }

        [TestMethod]
        public void WrongTypeThrowsTest()
        {
            Assert.ThrowsException<Json5SerializationException>(
                () => Json5Serializer.Deserialize<IntModel>("{Value:'nope'}"));
        }

        [TestMethod]
        public void PopulateKeepsUnspecifiedMembersTest()
        {
            var p = new Person { Name = "old" };
            Json5Serializer.Populate(Json5.Parse("{Age:50}"), p);
            Assert.AreEqual("old", p.Name);
            Assert.AreEqual(50, p.Age);
        }
    }
}
