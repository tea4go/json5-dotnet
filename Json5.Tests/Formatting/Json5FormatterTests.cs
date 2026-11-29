using System.IO;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Json5.Tests.Formatting
{
    [TestClass]
    public class Json5FormatterTests
    {
        [TestMethod]
        public void PrettyPreservesCommentsTest()
        {
            string input = "{// leading\n a: 1, /* mid */ b: [2, 3]}";

            string expected =
                "{\n" +
                "  // leading\n" +
                "  a: 1,\n" +
                "  /* mid */ b: [\n" +
                "    2,\n" +
                "    3\n" +
                "  ]\n" +
                "}";

            Assert.AreEqual(expected, Json5Formatter.Format(input));
        }

        [TestMethod]
        public void CompactPreservesCommentsTest()
        {
            var options = new Json5FormatOptions { IndentWidth = 0 };
            string input = "{// leading\n a: 1, /* mid */ b: [2, 3]}";

            Assert.AreEqual("{ // leading\na:1, /* mid */ b:[2,3]}", Json5Formatter.Format(input, options));
        }

        [TestMethod]
        public void PreservesOriginalSpellingTest()
        {
            var options = new Json5FormatOptions { IndentWidth = 0 };
            string input = "{key: 'value', \"quoted\": `raw`, hex: 0x10}";

            Assert.AreEqual("{key:'value',\"quoted\":`raw`,hex:0x10}", Json5Formatter.Format(input, options));
        }

        [TestMethod]
        public void DropsTrailingCommasTest()
        {
            string expected =
                "{\n" +
                "  a: 1\n" +
                "}";

            Assert.AreEqual(expected, Json5Formatter.Format("{a: 1,}"));
        }

        [TestMethod]
        public void KeepsEmptyContainersInlineTest()
        {
            string expected =
                "{\n" +
                "  a: {},\n" +
                "  b: []\n" +
                "}";

            Assert.AreEqual(expected, Json5Formatter.Format("{a: {}, b: []}"));
        }

        [TestMethod]
        public void LineCommentKeepsFollowingContentTest()
        {
            var options = new Json5FormatOptions { IndentWidth = 0 };

            Assert.AreEqual("[1, // note\n2]", Json5Formatter.Format("[1, // note\n2]", options));
        }

        [TestMethod]
        public void SupportsTabIndentTest()
        {
            var options = new Json5FormatOptions { IndentWidth = 1, IndentChar = '\t' };

            string expected =
                "{\n" +
                "\ta: 1\n" +
                "}";

            Assert.AreEqual(expected, Json5Formatter.Format("{a:1}", options));
        }

        [TestMethod]
        public void UnterminatedStringThrowsTest()
        {
            Assert.ThrowsException<Json5UnexpectedEndOfInputException>(() => Json5Formatter.Format("['abc]"));
        }

        [TestMethod]
        public void UnterminatedCommentThrowsTest()
        {
            Assert.ThrowsException<Json5UnexpectedEndOfInputException>(() => Json5Formatter.Format("{a: 1 /* open}"));
        }

        [TestMethod]
        public void FileRoundTripTest()
        {
            string path = Path.GetTempFileName();
            try
            {
                string input = "{// note\n a: 1}";
                File.WriteAllText(path, input, new UTF8Encoding(false));

                Assert.AreEqual("{\n  // note\n  a: 1\n}", Json5Formatter.FormatFile(path));

                Json5Formatter.FormatFileInPlace(path);
                Assert.AreEqual("{\n  // note\n  a: 1\n}", File.ReadAllText(path));

                byte[] bytes = File.ReadAllBytes(path);
                Assert.IsFalse(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF,
                    "The file must not be written with a UTF-8 BOM.");
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
