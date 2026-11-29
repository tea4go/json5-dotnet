using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Json5.Tests.Stringifying
{
    [TestClass]
    public class OrderedObjectTests
    {
        [TestMethod]
        public void InsertionOrderIsPreservedTest()
        {
            var o = new Json5Object { { "b", 1 }, { "a", 2 }, { "c", 3 } };
            Assert.AreEqual("b,a,c", string.Join(",", o.Keys));
            Assert.AreEqual("{b:1,a:2,c:3}", Json5.Stringify(o));
        }

        [TestMethod]
        public void OverwriteKeepsFirstPositionTest()
        {
            var o = new Json5Object { { "a", 1 }, { "b", 2 }, { "c", 3 } };
            o["b"] = 20;
            Assert.AreEqual("a,b,c", string.Join(",", o.Keys));
            Assert.AreEqual(20D, (double)o["b"]);
        }

        [TestMethod]
        public void ParseKeepsInsertionOrderAndLastValueTest()
        {
            var o = (Json5Object)Json5.Parse("{b:1,a:2,b:3}");
            Assert.AreEqual("b,a", string.Join(",", o.Keys));
            Assert.AreEqual(3D, (double)o["b"]);
            Assert.AreEqual("{b:3,a:2}", Json5.Stringify(o));
        }

        [TestMethod]
        public void RemoveTest()
        {
            var o = new Json5Object { { "a", 1 }, { "b", 2 } };
            Assert.IsTrue(o.Remove("a"));
            Assert.IsFalse(o.Remove("a"));
            Assert.AreEqual("b", string.Join(",", o.Keys));
        }

        [TestMethod]
        public void IntegerIndexerTest()
        {
            var o = new Json5Object { { "0", 10 }, { "1", 20 } };
            Assert.AreEqual(20D, (double)o[1]);
            o[1] = 21;
            Assert.AreEqual(21D, (double)o["1"]);
        }

        [TestMethod]
        public void KeysAreReadOnlyTest()
        {
            var o = new Json5Object { { "a", 1 } };
            Assert.IsTrue(o.Keys.IsReadOnly);
        }

        [TestMethod]
        public void DuplicateAddThrowsTest()
        {
            var o = new Json5Object();
            o.Add("a", 1);
            Assert.ThrowsException<System.ArgumentException>(() => o.Add("a", 2));
        }
    }
}
