using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Json5.Tests.Parsing
{
    [TestClass]
    public class StreamingTests
    {
        [TestMethod]
        public void ReadsMultipleScalarValuesTest()
        {
            var reader = new Json5Reader("1 2 3");
            Assert.AreEqual(1D, (double)reader.Read());
            Assert.AreEqual(2D, (double)reader.Read());
            Assert.AreEqual(3D, (double)reader.Read());

            Json5Value ignored;
            Assert.IsFalse(reader.TryRead(out ignored));
        }

        [TestMethod]
        public void ReadsContainersSeparatedByCommentsTest()
        {
            var reader = new Json5Reader("{a:1}\n// between values\n[2,3]");

            var first = reader.Read();
            Assert.AreEqual(1D, (double)first["a"]);

            var second = (Json5Array)reader.Read();
            Assert.AreEqual(2D, (double)second[0]);

            Json5Value ignored;
            Assert.IsFalse(reader.TryRead(out ignored));
        }

        [TestMethod]
        public void ReadAllTest()
        {
            var reader = new Json5Reader("1\n2\n3");
            var values = new List<Json5Value>(reader.ReadAll());
            Assert.AreEqual(3, values.Count);
            Assert.AreEqual(3D, (double)values[2]);
        }

        [TestMethod]
        public void ReadOnEmptyInputThrowsTest()
        {
            var reader = new Json5Reader("");
            Assert.ThrowsException<Json5UnexpectedEndOfInputException>(() => reader.Read());
        }

        [TestMethod]
        public void SingleValueParseStillRejectsTrailingValueTest()
        {
            Assert.ThrowsException<Json5UnexpectedInputException>(() => Json5.Parse("1 2"));
        }
    }
}
