using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Json5.Tests.Parsing
{
    [TestClass]
    public class NumberRawTests
    {
        [TestMethod]
        public void HexadecimalRoundTripsTest()
        {
            Assert.AreEqual("[0x10]", Json5.Stringify(Json5.Parse("[0x10]")));
        }

        [TestMethod]
        public void SignedAndLeadingDecimalPointRoundTripTest()
        {
            Assert.AreEqual("[+2,-0,.5,1e1]", Json5.Stringify(Json5.Parse("[+2,-0,.5,1e1]")));
        }

        [TestMethod]
        public void NonFiniteValuesRoundTripTest()
        {
            Assert.AreEqual("[Infinity,-Infinity,NaN]", Json5.Stringify(Json5.Parse("[Infinity,-Infinity,NaN]")));
        }

        [TestMethod]
        public void ConstructedNumberFallsBackToDoubleTest()
        {
            Assert.AreEqual("1.5", Json5.Stringify(new Json5Number(1.5)));
        }
    }
}
