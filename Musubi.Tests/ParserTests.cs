using Musubi.Compiler;
using Musubi.Compiler.Expanding;
using Musubi.Compiler.Parsing;
using Musubi.Compiler.Scanning;

namespace Musubi.Tests
{
    [TestFixture]
    public class ParserTests
    {
        private ErrorLogger _errors;

        [SetUp]
        public void SetUp()
        {
            _errors = new(SystemFileLookup.DefaultFileResolver);
        }

        private ParserOut getResult(string source, string filename)
        {
            MusubiSource s = new(source, new FileInfo(filename));
            CompilationContext c = new(s, _errors);
            return c.ScanTokens().Expand().Parse();
        }

        [Test]
        public void TestRoundtrip()
        {
            ParserOut result = getResult(
                SharedValues.DifferentNodesAndIncludesSource,
                "roundtrip.mbi"
            );

            Assert.That(
                result.CST.ReconstructSource(),
                Is.EqualTo(SharedValues.DifferentNodesAndIncludesSource)
            );
        }
    }
}
