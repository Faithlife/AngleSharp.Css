namespace AngleSharp.Css.Tests.Parsing
{
    using AngleSharp.Css.Dom;
    using AngleSharp.Css.Parser;
    using AngleSharp.Html.Parser;
    using NUnit.Framework;
    using System.Linq;

    [TestFixture]
    public class PseudoElements
    {
        [Test]
        public void VendorPrefixedPseudoElementShouldBeAvailable_Issue98()
        {
            var html = @"<html><head><style>
    p::-webkit-scrollbar-thumb {
        background: #888
    }
    </style></head><body><p>test</p></body></html>";
            var parser = new HtmlParser(new HtmlParserOptions(), BrowsingContext.New(new Configuration().WithCss(new CssParserOptions
            {
                IsIncludingUnknownDeclarations = true,
                IsIncludingUnknownRules = true,
                IsToleratingInvalidSelectors = true,
            })));
            var document = parser.ParseDocument(html);
            var stylesheet = document.StyleSheets.OfType<ICssStyleSheet>().First();
            var rule = stylesheet.Rules.OfType<ICssStyleRule>().First();
            var selectorText = rule.SelectorText;
            Assert.AreEqual("p::-webkit-scrollbar-thumb", selectorText);
        }

        [Test]
        public void FirstLetterPseudoElementRetainedByDefault()
        {
            var source = ".dropcap::first-letter { float: left }";
            var parser = new CssParser();
            var sheet = parser.ParseStyleSheet(source);
            Assert.AreEqual(1, sheet.Rules.Length);
            var rule = sheet.Rules.OfType<ICssStyleRule>().Single();
            Assert.AreEqual(".dropcap::first-letter", rule.SelectorText);
        }

        [Test]
        public void FirstLetterPseudoElementRemovedFromSelectorListWhenSuppressed()
        {
            var source = "p, h1::first-letter, .title { color: red }";
            var parser = new CssParser(new CssParserOptions
            {
                IsSuppressingFirstLetterPseudoElementRules = true,
            });
            var sheet = parser.ParseStyleSheet(source);
            Assert.AreEqual(1, sheet.Rules.Length);
            var rule = sheet.Rules.OfType<ICssStyleRule>().Single();
            Assert.AreEqual("p, .title", rule.SelectorText);
        }

        [Test]
        public void FirstLetterPseudoElementOnlyRuleIsDroppedWhenSuppressed()
        {
            var source = ".dropcap::first-letter { float: left }";
            var parser = new CssParser(new CssParserOptions
            {
                IsSuppressingFirstLetterPseudoElementRules = true,
            });
            var sheet = parser.ParseStyleSheet(source);
            Assert.AreEqual(0, sheet.Rules.Length);
        }
    }
}
