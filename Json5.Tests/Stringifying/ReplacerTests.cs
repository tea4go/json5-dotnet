using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Json5.Tests.Stringifying
{
    [TestClass]
    public class ReplacerTests
    {
        [TestMethod]
        public void KeysTest()
        {
            var s = Json5.Stringify(new Json5Object { { "a", 1 }, { "b", 2 }, { "3", 3 } }, new[] { "a", "3" });
            Assert.AreEqual("{a:1,'3':3}", s);
        }

        [TestMethod]
        public void FunctionTest()
        {
            var s = Json5.Stringify(new Json5Object { { "a", 1 }, { "b", 2 } }, (k, v) => (k == "a") ? 2 : v);
            Assert.AreEqual("{a:2,b:2}", s);
        }

        [TestMethod]
        public void ExposesParentValueTest()
        {
            var s = Json5.Stringify(new Json5Object { { "a", 1 }, { "b", 2 } }, (p, k, v) => (k == "b" && (double?)p["b"] != null) ? 2 : v);
            Assert.AreEqual("{a:1,b:2}", s);
        }

        [TestMethod]
        public void DoesNotMutateInputTest()
        {
            var o = new Json5Object { { "a", 1 }, { "b", 2 } };
            var s = Json5.Stringify(o, (k, v) => (k == "a") ? null : v);

            Assert.AreEqual("{b:2}", s);
            Assert.AreEqual(2, o.Count);
            Assert.AreEqual(1D, (double)o["a"]);
        }

        [TestMethod]
        public void KeysWhitelistKeepsArrayElementsTest()
        {
            var value = new Json5Array
            {
                new Json5Object { { "a", 1 }, { "b", 2 } },
                5,
            };

            var s = Json5.Stringify(value, new[] { "a" });
            Assert.AreEqual("[{a:1},5]", s);
        }
    }
}
