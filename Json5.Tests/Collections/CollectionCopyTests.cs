using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Json5.Tests.Collections
{
    [TestClass]
    public class CollectionCopyTests
    {
        // 回归：Json5Container 实现了 ICollection<KeyValuePair>，LINQ 物化会走其 CopyTo。
        // 旧实现 CopyTo 内部又调用 ToArray()，造成 CopyTo ↔ ToArray 无限递归 → StackOverflow。
        // 这些调用在修复前会直接把测试进程打崩。

        [TestMethod]
        public void ObjectToListDoesNotRecurseTest()
        {
            var o = (Json5Object)Json5.Parse("{a:1,b:2,c:3}");
            var list = o.ToList();
            Assert.AreEqual(3, list.Count);
            Assert.AreEqual("a", list[0].Key);
        }

        [TestMethod]
        public void ObjectToArrayAndCountDoNotRecurseTest()
        {
            var o = (Json5Object)Json5.Parse("{a:1,b:2,c:3}");
            Assert.AreEqual(3, o.ToArray().Length);
            Assert.AreEqual(3, o.Count());
        }

        [TestMethod]
        public void ObjectOrderByDoesNotRecurseTest()
        {
            var o = (Json5Object)Json5.Parse("{c:3,a:1,b:2}");
            var ordered = o.OrderBy(pair => pair.Key, StringComparer.Ordinal).ToList();
            CollectionAssert.AreEqual(new[] { "a", "b", "c" }, ordered.Select(pair => pair.Key).ToArray());
        }

        [TestMethod]
        public void ObjectCopyToCopiesPairsTest()
        {
            var o = (Json5Object)Json5.Parse("{a:1,b:2}");
            var target = new KeyValuePair<string, Json5Value>[2];
            ((ICollection<KeyValuePair<string, Json5Value>>)o).CopyTo(target, 0);
            Assert.AreEqual("a", target[0].Key);
            Assert.AreEqual(1D, (double)target[0].Value);
            Assert.AreEqual("b", target[1].Key);
        }

        [TestMethod]
        public void ArrayCopyToCopiesPairsTest()
        {
            var a = (Json5Array)Json5.Parse("[10,20,30]");
            var target = new KeyValuePair<string, Json5Value>[3];
            ((ICollection<KeyValuePair<string, Json5Value>>)a).CopyTo(target, 0);
            Assert.AreEqual("0", target[0].Key);
            Assert.AreEqual(10D, (double)target[0].Value);
            Assert.AreEqual("2", target[2].Key);
        }

        [TestMethod]
        public void CopyToRespectsArrayIndexTest()
        {
            var o = (Json5Object)Json5.Parse("{a:1}");
            var target = new KeyValuePair<string, Json5Value>[3];
            ((ICollection<KeyValuePair<string, Json5Value>>)o).CopyTo(target, 2);
            Assert.AreEqual("a", target[2].Key);
        }

        [TestMethod]
        public void CopyToValidatesArgumentsTest()
        {
            var o = (Json5Object)Json5.Parse("{a:1,b:2}");
            var collection = (ICollection<KeyValuePair<string, Json5Value>>)o;
            Assert.ThrowsException<ArgumentNullException>(() => collection.CopyTo(null, 0));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => collection.CopyTo(new KeyValuePair<string, Json5Value>[2], -1));
            Assert.ThrowsException<ArgumentException>(() => collection.CopyTo(new KeyValuePair<string, Json5Value>[1], 0));
        }
    }
}
