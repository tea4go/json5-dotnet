using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Json5.Tests.Parsing
{
    [TestClass]
    public class RawStringTests
    {
        [TestMethod]
        public void ParsesBacktickValueTest()
        {
            var v = Json5.Parse("`abc`");
            Assert.AreEqual("abc", (string)v);
        }

        [TestMethod]
        public void KeepsBackslashesVerbatimTest()
        {
            var v = Json5.Parse("[`a\\nb`]");
            Assert.AreEqual("a\\nb", (string)v[0]);
        }

        [TestMethod]
        public void AllowsLiteralNewlinesTest()
        {
            var v = Json5.Parse("`line1\nline2`");
            Assert.AreEqual("line1\nline2", (string)v);
        }

        [TestMethod]
        public void BacktickIsNotSpecialInsideOtherStringsTest()
        {
            var v = Json5.Parse("'a`b'");
            Assert.AreEqual("a`b", (string)v);
        }

        [TestMethod]
        public void RawStringAsObjectKeyIsRejectedTest()
        {
            Assert.ThrowsException<Json5UnexpectedInputException>(() => Json5.Parse("{`k`:1}"));
        }

        [TestMethod]
        public void UnterminatedRawStringThrowsTest()
        {
            Assert.ThrowsException<Json5UnexpectedEndOfInputException>(() => Json5.Parse("`abc"));
        }
    }
}
