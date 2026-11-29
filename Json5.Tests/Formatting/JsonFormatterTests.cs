using System.IO;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Json5.Tests.Formatting
{
    [TestClass]
    public class JsonFormatterTests
    {
        [TestMethod]
        public void CompactObjectTest()
        {
            var options = new Json5FormatOptions { IndentWidth = 0 };

            Assert.AreEqual("{\"a\":1,\"b\":[2,3]}", JsonFormatter.Format("{a: 1, b: [2, 3]}", options));
        }

        [TestMethod]
        public void PrettyObjectTest()
        {
            string expected =
                "{\n" +
                "  \"a\": 1,\n" +
                "  \"b\": [\n" +
                "    2,\n" +
                "    3\n" +
                "  ]\n" +
                "}";

            Assert.AreEqual(expected, JsonFormatter.Format("{a:1,b:[2,3]}"));
        }

        [TestMethod]
        public void QuotesKeysAndStringsTest()
        {
            var options = new Json5FormatOptions { IndentWidth = 0 };

            Assert.AreEqual("{\"unquoted\":\"single\"}", JsonFormatter.Format("{unquoted: 'single'}", options));
        }

        [TestMethod]
        public void NormalizesNonStandardNumbersTest()
        {
            var options = new Json5FormatOptions { IndentWidth = 0 };

            string result = JsonFormatter.Format("{a: 0x10, b: +2, c: .5, d: 1., e: 1e3}", options);

            Assert.AreEqual("{\"a\":16,\"b\":2,\"c\":0.5,\"d\":1,\"e\":1e3}", result);
        }

        [TestMethod]
        public void ThrowsForNaNTest()
        {
            Assert.ThrowsException<Json5SerializationException>(() => JsonFormatter.Format("[NaN]"));
        }

        [TestMethod]
        public void ThrowsForInfinityTest()
        {
            Assert.ThrowsException<Json5SerializationException>(() => JsonFormatter.Format("[-Infinity]"));
        }

        [TestMethod]
        public void RemovesTrailingCommasTest()
        {
            var options = new Json5FormatOptions { IndentWidth = 0 };

            Assert.AreEqual("[1,2]", JsonFormatter.Format("[1, 2, ]", options));
        }

        [TestMethod]
        public void KeepsEmptyContainersInlineTest()
        {
            string expected =
                "{\n" +
                "  \"a\": {},\n" +
                "  \"b\": []\n" +
                "}";

            Assert.AreEqual(expected, JsonFormatter.Format("{a: {}, b: []}"));
        }

        [TestMethod]
        public void EscapesStringsTest()
        {
            var options = new Json5FormatOptions { IndentWidth = 0 };

            Assert.AreEqual("{\"s\":\"a\\\"b\\\\c\\n\"}", JsonFormatter.Format("{s: 'a\\\"b\\\\c\\n'}", options));
        }

        [TestMethod]
        public void HonorsCustomIndentTest()
        {
            var options = new Json5FormatOptions { IndentWidth = 4 };

            string expected =
                "{\n" +
                "    \"a\": 1\n" +
                "}";

            Assert.AreEqual(expected, JsonFormatter.Format("{a:1}", options));
        }

        [TestMethod]
        public void SupportsTabIndentTest()
        {
            var options = new Json5FormatOptions { IndentWidth = 1, IndentChar = '\t' };

            string expected =
                "{\n" +
                "\t\"a\": 1\n" +
                "}";

            Assert.AreEqual(expected, JsonFormatter.Format("{a:1}", options));
        }

        [TestMethod]
        public void DropsCommentsTest()
        {
            var options = new Json5FormatOptions { IndentWidth = 0 };

            Assert.AreEqual("{\"a\":1}", JsonFormatter.Format("{ // note\n a: 1 /* more */ }", options));
        }

        [TestMethod]
        public void FileRoundTripTest()
        {
            string path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, "{a:1}", new UTF8Encoding(false));

                Assert.AreEqual("{\"a\":1}", JsonFormatter.FormatFile(path, new Json5FormatOptions { IndentWidth = 0 }));

                JsonFormatter.FormatFileInPlace(path, new Json5FormatOptions { IndentWidth = 0 });
                Assert.AreEqual("{\"a\":1}", File.ReadAllText(path));

                byte[] bytes = File.ReadAllBytes(path);
                Assert.IsFalse(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF,
                    "The file must not be written with a UTF-8 BOM.");
            }
            finally
            {
                File.Delete(path);
            }
        }

        [TestMethod]
        public void InvalidInputThrowsTest()
        {
            Assert.ThrowsException<Json5UnexpectedInputException>(() => JsonFormatter.Format("{a:}"));
        }
    }
}
